// BC-01 / US-095 — Client de la Request Calendar (surface ENTRANTE Department-facing).
//
// IMPORTANT (sécurité) : le client N'AUTORISE RIEN. La garde serveur décide (P04/P06 soumettent ; P02/P05
// décident) et applique le cloisonnement Direction (R-PRQ-04). Le client ne fournit NI auteur NI horodatage :
// ils sont résolus serveur (SEC-REQ-17). Un 403 est NEUTRE ; un 404 sur une demande hors périmètre est
// INDISTINCT d'un identifiant inconnu (non-divulgation). Les erreurs de validation portent un champ.

import type { ReadResult, WriteResult } from './engagementApi';

export type ParticipationStatusCode = 'Pending' | 'Approved' | 'Declined';
export type ParticipationAction = 'Approve' | 'Decline';

/** Résumé de décision projeté en liste. `null` tant que Pending (rien à divulguer). */
export interface ParticipationDecisionSummary {
  status: ParticipationStatusCode;
  decidedAtUtc: string; // ISO 8601
  comment: string | null;
}

/** Ligne de liste (« mes demandes » Face A / « à décider » Face B). */
export interface ParticipationRequestListItem {
  participationRequestId: string;
  subject: string; // déjà neutralisé (inerte) côté serveur
  targetReference: string;
  status: ParticipationStatusCode;
  submittedAtUtc: string; // ISO 8601
  /** Renseigné SEULEMENT sur la file entrante (décideur) — jamais divulgué à la Direction. */
  requestingDepartment: string | null;
  decision: ParticipationDecisionSummary | null;
}

/** Décision détaillée (valeurs nulles tant que Pending). */
export interface ParticipationDecisionDetail {
  status: ParticipationStatusCode;
  decidedByProfileId: string | null;
  decidedAtUtc: string | null; // ISO 8601
  comment: string | null;
}

/** Vue détaillée d'une demande de participation (récap + décision). */
export interface ParticipationRequestDetail {
  participationRequestId: string;
  requestingDepartment: string;
  subject: string;
  justification: string;
  targetReference: string;
  relatedEngagementId: string | null;
  status: ParticipationStatusCode;
  submittedAtUtc: string; // ISO 8601
  decision: ParticipationDecisionDetail;
}

/** Entrée de soumission (Face A). L'auteur/horodatage/Direction sont résolus/validés serveur. */
export interface SubmitParticipationInput {
  subject: string;
  targetReference: string;
  justification: string;
  /** Optionnel : requis seulement si la portée couvre plusieurs Directions (sinon défaut = l'unique). */
  departmentCode?: string;
  relatedEngagementId?: string;
}

/** Entrée de décision (Face B). `comment` requis si Decline (le serveur refuse un Decline sans commentaire). */
export interface DecideParticipationInput {
  participationRequestId: string;
  action: ParticipationAction;
  comment?: string;
}

async function readRead<T>(response: Response): Promise<ReadResult<T>> {
  if (response.status === 403) return { kind: 'forbidden' };
  if (response.status === 404) return { kind: 'notfound' };
  if (response.status === 503) return { kind: 'unavailable' };
  if (!response.ok) return { kind: 'error', status: response.status };
  return { kind: 'ok', value: (await response.json()) as T };
}

async function readWrite<T>(response: Response): Promise<WriteResult<T>> {
  if (response.status === 403) return { kind: 'forbidden' };
  if (response.status === 422) {
    const body = (await response.json().catch(() => ({}))) as { field?: string; message?: string };
    return { kind: 'invalid', field: body.field ?? '(global)', message: body.message ?? 'Saisie invalide.' };
  }
  if (response.status === 503) return { kind: 'unavailable' };
  if (!response.ok) return { kind: 'error', status: response.status };
  return { kind: 'ok', value: (await response.json()) as T };
}

const jsonInit = (body: unknown, signal?: AbortSignal): RequestInit => ({
  method: 'POST',
  credentials: 'same-origin',
  headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
  body: JSON.stringify(body),
  signal,
});

export interface ParticipationApi {
  listMine(signal?: AbortSignal): Promise<ReadResult<ParticipationRequestListItem[]>>;
  listIncoming(signal?: AbortSignal): Promise<ReadResult<ParticipationRequestListItem[]>>;
  get(id: string, signal?: AbortSignal): Promise<ReadResult<ParticipationRequestDetail>>;
  submit(input: SubmitParticipationInput, signal?: AbortSignal): Promise<WriteResult<{ participationRequestId: string }>>;
  decide(input: DecideParticipationInput, signal?: AbortSignal): Promise<WriteResult<{ status: string }>>;
}

export function createHttpParticipationApi(baseUrl = ''): ParticipationApi {
  const url = (path: string) => `${baseUrl.replace(/\/$/, '')}${path}`;
  const getInit = (signal?: AbortSignal): RequestInit => ({
    method: 'GET',
    credentials: 'same-origin',
    headers: { Accept: 'application/json' },
    signal,
  });
  const base = '/api/v1/participation-requests';
  return {
    listMine: async (signal) => {
      try {
        return await readRead<ParticipationRequestListItem[]>(await fetch(url(`${base}/mine`), getInit(signal)));
      } catch {
        return { kind: 'error' };
      }
    },
    listIncoming: async (signal) => {
      try {
        return await readRead<ParticipationRequestListItem[]>(await fetch(url(`${base}/incoming`), getInit(signal)));
      } catch {
        return { kind: 'error' };
      }
    },
    get: async (id, signal) => {
      try {
        return await readRead<ParticipationRequestDetail>(await fetch(url(`${base}/${encodeURIComponent(id)}`), getInit(signal)));
      } catch {
        return { kind: 'error' };
      }
    },
    submit: async (input, signal) => {
      try {
        return await readWrite(await fetch(url(base), jsonInit(input, signal)));
      } catch {
        return { kind: 'error' };
      }
    },
    decide: async (input, signal) => {
      try {
        return await readWrite(
          await fetch(url(`${base}/${encodeURIComponent(input.participationRequestId)}/decision`), jsonInit(input, signal)),
        );
      } catch {
        return { kind: 'error' };
      }
    },
  };
}
