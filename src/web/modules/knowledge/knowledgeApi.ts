// BC-06 — Client de lecture/écriture Clôture & Archivage (US-070 capture décisions, US-071 enrichir report,
// US-072 publier/dépublier, US-073 archiver). Consommé par l'écran de clôture (F4).
//
// IMPORTANT (sécurité) : ce client ne fait qu'APPELER le serveur. AUCUNE décision d'autorisation n'est prise
// côté client. Le rôle (P03/P05/P07), le cloisonnement mission (R-ACC-06) et les gardes de machine à états du
// Mission Report sont appliqués CÔTÉ SERVEUR : une action hors droits renvoie 403 NEUTRE (non-divulgation), un
// état incompatible renvoie 409, une entrée invalide renvoie 422. Le front ne transmet ni identité ni portée
// (l'identité simulée vit dans le cookie x-sim-profile, lu par le host en NonProduction).
//
// Source de vérité runtime (URLs) : /livrables/00-contexte/infrastructure-locale.md — pas d'URL en dur.

import type { ConfidentialityCode } from './knowledgeLabels';

/** Type d'un Decision Record (US-070) — ensemble fermé côté serveur (valeur EN canonique). */
export type DecisionTypeCode = 'Commitment' | 'Decision' | 'FollowUpAction';

/** État éditorial du Mission Report (US-071). */
export type ReportLifecycleCode = 'Created' | 'Enriched';

/** Statut de publication du Mission Report (US-072). La visibilité org-wide n'existe qu'en `Published`. */
export type PublicationStatusCode = 'Unpublished' | 'Published';

/** Vue d'un Decision Record capturé (US-070). Affiche systématiquement auteur + date (R-DEC-01). */
export interface DecisionRecordView {
  decisionRecordId: string;
  missionId: string;
  type: DecisionTypeCode;
  description: string;
  owner?: string | null;
  dueDate?: string | null; // ISO 8601
  capturedBy: string;
  capturedAt: string; // ISO 8601
}

/** Vue d'un Mission Report (US-071/072) : métadonnées non nominatives + statut de publication. */
export interface MissionReportView {
  reportId: string;
  missionId: string;
  lifecycle: ReportLifecycleCode;
  publicationStatus: PublicationStatusCode;
  confidentiality: ConfidentialityCode;
  isEmpty: boolean;
  eventTitle?: string | null;
  country?: string | null;
  location?: string | null;
  peopleCount: number;
  publishedBy?: string | null;
  publishedAt?: string | null; // ISO 8601
}

/** Vue d'une Archived Mission (US-073). Source of record immuable, rétention 10 ans (DEC-0022). */
export interface ArchivedMissionView {
  archiveId: string;
  missionId: string;
  confidentiality: ConfidentialityCode;
  finalDocumentCount: number;
  archivedBy: string;
  archivedAt: string; // ISO 8601
  calendarLinkRedirected: boolean;
  retentionYears: number;
}

/** Statut d'archivage d'une mission (US-073) — sert l'affichage « Archivée » vs action « Archiver ». */
export interface ArchiveStatusView {
  archived: boolean;
}

/**
 * Résultat générique. `forbidden` = 403 neutre ; `notfound` = 404 neutre (non-divulgation) ;
 * `conflict` = 409 (transition/état incompatible) ; `invalid` = 422 (message de champ) ;
 * `unavailable`/`error` pilotent l'état Erreur avec reprise.
 */
export type ApiResult<T> =
  | { kind: 'ok'; value: T }
  | { kind: 'forbidden' }
  | { kind: 'notfound' }
  | { kind: 'invalid'; field?: string; message?: string }
  | { kind: 'conflict'; message?: string }
  | { kind: 'unavailable' }
  | { kind: 'error'; status?: number };

async function readResult<T>(response: Response): Promise<ApiResult<T>> {
  if (response.status === 403) return { kind: 'forbidden' };
  if (response.status === 404) return { kind: 'notfound' };
  if (response.status === 409) {
    const body = (await response.json().catch(() => ({}))) as { message?: string };
    return { kind: 'conflict', message: body.message };
  }
  if (response.status === 422) {
    const body = (await response.json().catch(() => ({}))) as { field?: string; message?: string };
    return { kind: 'invalid', field: body.field, message: body.message };
  }
  if (response.status === 503) return { kind: 'unavailable' };
  if (!response.ok) return { kind: 'error', status: response.status };
  const value = (await response.json()) as T;
  return { kind: 'ok', value };
}

/** Descripteur non nominatif d'une personne du report (US-071) : catégorie / titre / organisation UNIQUEMENT. */
export interface PersonDescriptorInput {
  category: string;
  title: string;
  organisation: string;
}

/** Corps de capture d'une décision (US-070). Le MissionId est porté par l'URL. */
export interface CaptureDecisionPayload {
  type: DecisionTypeCode;
  description: string;
  owner?: string;
  dueDate?: string; // ISO 8601
}

/** Corps d'enrichissement du report (US-071). Aucun champ nominatif (minimisation RGPD, SEC-REQ-14). */
export interface EnrichReportPayload {
  eventTitle: string;
  startDate: string; // ISO 8601
  endDate: string; // ISO 8601
  location: string;
  country: string;
  people: PersonDescriptorInput[];
}

/** Contrat client BC-06. L'AppShell injecte une implémentation réelle (fetch). */
export interface KnowledgeApi {
  listDecisions(missionId: string, signal?: AbortSignal): Promise<ApiResult<DecisionRecordView[]>>;
  captureDecision(missionId: string, payload: CaptureDecisionPayload): Promise<ApiResult<DecisionRecordView>>;
  getReport(missionId: string, signal?: AbortSignal): Promise<ApiResult<MissionReportView>>;
  enrichReport(missionId: string, payload: EnrichReportPayload): Promise<ApiResult<MissionReportView>>;
  publishReport(reportId: string): Promise<ApiResult<MissionReportView>>;
  unpublishReport(reportId: string): Promise<ApiResult<MissionReportView>>;
  getArchiveStatus(missionId: string, signal?: AbortSignal): Promise<ApiResult<ArchiveStatusView>>;
  archiveMission(missionId: string): Promise<ApiResult<ArchivedMissionView>>;
}

export function createHttpKnowledgeApi(baseUrl = ''): KnowledgeApi {
  const url = (path: string) => `${baseUrl.replace(/\/$/, '')}${path}`;
  const jsonHeaders = { Accept: 'application/json', 'Content-Type': 'application/json' };
  const mission = (id: string) => `/api/v1/missions/${encodeURIComponent(id)}`;
  const report = (id: string) => `/api/v1/reports/${encodeURIComponent(id)}`;

  const get = async <T>(path: string, signal?: AbortSignal): Promise<ApiResult<T>> => {
    try {
      const res = await fetch(url(path), {
        method: 'GET',
        credentials: 'same-origin',
        headers: { Accept: 'application/json' },
        signal,
      });
      return await readResult<T>(res);
    } catch {
      return { kind: 'error' };
    }
  };

  const post = async <T>(path: string, body?: unknown): Promise<ApiResult<T>> => {
    try {
      const res = await fetch(url(path), {
        method: 'POST',
        credentials: 'same-origin',
        headers: jsonHeaders,
        body: JSON.stringify(body ?? {}),
      });
      return await readResult<T>(res);
    } catch {
      return { kind: 'error' };
    }
  };

  return {
    listDecisions: (missionId, signal) => get<DecisionRecordView[]>(`${mission(missionId)}/decisions`, signal),
    captureDecision: (missionId, payload) => post<DecisionRecordView>(`${mission(missionId)}/decisions`, payload),
    getReport: (missionId, signal) => get<MissionReportView>(`${mission(missionId)}/report`, signal),
    enrichReport: (missionId, payload) => post<MissionReportView>(`${mission(missionId)}/report/enrich`, payload),
    publishReport: (reportId) => post<MissionReportView>(`${report(reportId)}/publish`),
    unpublishReport: (reportId) => post<MissionReportView>(`${report(reportId)}/unpublish`),
    getArchiveStatus: (missionId, signal) => get<ArchiveStatusView>(`${mission(missionId)}/archive`, signal),
    archiveMission: (missionId) => post<ArchivedMissionView>(`${mission(missionId)}/archive`),
  };
}
