// BC-02 — Client HTTP de la lane Mission Orchestration.
//
// IMPORTANT (sécurité) : le client N'AUTORISE RIEN. La garde serveur décide (P03/P05 provisionnent ;
// P03 transite ; P06/P05 rattachent la logistique ; l'accès SG est revérifié serveur). Le client ne
// fournit NI auteur NI horodatage : ils sont résolus serveur (SEC-REQ-17). Un 403/404 est NEUTRE
// (non-divulgation : une mission cloisonnée est indistinguable d'une mission absente). Les 422 portent
// un champ pour un message ciblé (role="status"/aria) sans perte de saisie. Aucune donnée document ne
// transite hors plateforme : l'aperçu est un URI in-app (G0 q8, SEC-REQ-13).

import type { ConfidentialityCode, LogisticsDomainCode, LogisticsTypeCode, MissionStatusCode } from './missionLabels';

/** Résultat d'écriture/lecture normalisé. `field` cible un message d'erreur de champ (validation). */
export type ApiResult<T> =
  | { kind: 'ok'; value: T }
  | { kind: 'invalid'; field: string; message: string }
  | { kind: 'forbidden' }
  | { kind: 'notfound' }
  | { kind: 'conflict'; message: string }
  | { kind: 'ratelimited' }
  | { kind: 'unavailable' } // 503 : erreur SERVEUR (distincte de l'état Offline réseau, US-062)
  | { kind: 'offline' } // échec réseau côté client (fetch rejeté) — état dégradé (US-062)
  | { kind: 'error'; status?: number };

export interface ProvisionMissionInput {
  engagementId: string;
}
export interface AttachLogisticsInput {
  missionId: string;
  type: LogisticsTypeCode;
  domain: LogisticsDomainCode;
  label: string;
  requestedClassification?: ConfidentialityCode;
  fileName?: string;
  fileSizeBytes?: number;
}

export interface MissionWorkspaceView {
  missionId: string;
  engagementId: string;
  status: MissionStatusCode;
  confidentiality: ConfidentialityCode;
  meetingCount: number;
  inputRequestCount: number;
  hasPackage: boolean;
  reportState: 'Created' | 'Populated';
  isEmpty: boolean;
  logistics: LogisticsItemView[];
}
export interface LogisticsItemView {
  logisticsItemId: string;
  type: LogisticsTypeCode;
  domain: LogisticsDomainCode;
  label: string;
  classification: ConfidentialityCode;
  attachedFileName?: string;
}
export interface ReadyMissionView {
  missionId: string;
  confidentiality: ConfidentialityCode;
  status: MissionStatusCode;
  finalDocumentRefs: string[];
}
export interface FinalDocumentPreview {
  finalDocId: string;
  title: string;
  inAppPreviewUri: string;
  isCurrentSourceOfTruth: boolean;
}

async function readResult<T>(response: Response): Promise<ApiResult<T>> {
  if (response.status === 403) return { kind: 'forbidden' };
  if (response.status === 404) return { kind: 'notfound' };
  if (response.status === 409) {
    const b = (await response.json().catch(() => ({}))) as { message?: string };
    return { kind: 'conflict', message: b.message ?? 'Conflit.' };
  }
  if (response.status === 422) {
    const b = (await response.json().catch(() => ({}))) as { field?: string; message?: string };
    return { kind: 'invalid', field: b.field ?? '(global)', message: b.message ?? 'Saisie invalide.' };
  }
  if (response.status === 429) return { kind: 'ratelimited' };
  if (response.status === 503) return { kind: 'unavailable' };
  if (!response.ok) return { kind: 'error', status: response.status };
  return { kind: 'ok', value: (await response.json()) as T };
}

const jsonInit = (method: string, body?: unknown, signal?: AbortSignal): RequestInit => ({
  method,
  credentials: 'same-origin',
  headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
  body: body === undefined ? undefined : JSON.stringify(body),
  signal,
});

export interface MissionApi {
  provision(input: ProvisionMissionInput, signal?: AbortSignal): Promise<ApiResult<{ missionId: string; status: MissionStatusCode; reportRef: string }>>;
  transition(missionId: string, target: MissionStatusCode, signal?: AbortSignal): Promise<ApiResult<{ status: MissionStatusCode }>>;
  getWorkspace(missionId: string, signal?: AbortSignal): Promise<ApiResult<MissionWorkspaceView>>;
  attachLogistics(input: AttachLogisticsInput, signal?: AbortSignal): Promise<ApiResult<LogisticsItemView>>;
  listReadyMissions(signal?: AbortSignal): Promise<ApiResult<ReadyMissionView[]>>;
  openFinalDocument(missionId: string, finalDocId: string, signal?: AbortSignal): Promise<ApiResult<FinalDocumentPreview>>;
  /** US-062 : à la reprise, l'autorisation est revérifiée serveur AVANT tout réaffichage de contenu. */
  revalidateAccess(missionId: string, signal?: AbortSignal): Promise<ApiResult<Record<string, never>>>;
}

export function createHttpMissionApi(baseUrl = ''): MissionApi {
  const url = (path: string) => `${baseUrl.replace(/\/$/, '')}${path}`;
  const call = async <T>(path: string, init: RequestInit): Promise<ApiResult<T>> => {
    try {
      return await readResult<T>(await fetch(url(path), init));
    } catch {
      // fetch rejeté = perte réseau : état Offline dégradé (US-062), distinct d'une erreur serveur 503.
      return { kind: 'offline' };
    }
  };
  return {
    provision: (input, signal) => call('/api/v1/missions', jsonInit('POST', input, signal)),
    transition: (missionId, target, signal) =>
      call(`/api/v1/missions/${encodeURIComponent(missionId)}/status`, jsonInit('POST', { target }, signal)),
    getWorkspace: (missionId, signal) =>
      call(`/api/v1/missions/${encodeURIComponent(missionId)}`, jsonInit('GET', undefined, signal)),
    attachLogistics: (input, signal) =>
      call(`/api/v1/missions/${encodeURIComponent(input.missionId)}/logistics`, jsonInit('POST', input, signal)),
    listReadyMissions: (signal) => call('/api/v1/sg/missions', jsonInit('GET', undefined, signal)),
    openFinalDocument: (missionId, finalDocId, signal) =>
      call(
        `/api/v1/sg/missions/${encodeURIComponent(missionId)}/documents/${encodeURIComponent(finalDocId)}`,
        jsonInit('GET', undefined, signal),
      ),
    revalidateAccess: (missionId, signal) =>
      call(`/api/v1/sg/missions/${encodeURIComponent(missionId)}/revalidate`, jsonInit('POST', undefined, signal)),
  };
}
