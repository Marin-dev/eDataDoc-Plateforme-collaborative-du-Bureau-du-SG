// BC-01 — Client d'écriture : enregistrer une invitation (US-011), tracer une décision (US-012),
// gérer les réunions (US-023).
//
// IMPORTANT (sécurité) : le client N'AUTORISE RIEN. La garde serveur décide (P05 saisit ; P02 décide ;
// P03/P05 gèrent les réunions). Le client ne fournit NI auteur NI horodatage : ils sont résolus serveur
// (SEC-REQ-17). Un 403 est NEUTRE (non-divulgation). Les erreurs de validation portent un champ pour
// afficher un message ciblé (role="status"/aria) sans perdre la saisie.

import type { ConfidentialityCode, DecisionStatusCode, EngagementTypeCode } from './planningLabels';

export interface RegisterEngagementInput {
  title: string;
  type: EngagementTypeCode;
  country: string;
  location: string;
  start: string; // ISO 8601
  end: string; // ISO 8601
  /** Classification à la saisie ; l'UI propose par défaut le plus restrictif applicable. */
  confidentiality: ConfidentialityCode;
}

export type DecisionAction = 'Approve' | 'Decline';

export interface RecordDecisionInput {
  engagementId: string;
  action: DecisionAction;
  /** Obligatoire pour Decline (US-012) : le serveur refuse un Decline sans motif. */
  rationale?: string;
}

export interface MeetingInput {
  engagementId: string;
  meetingId?: string; // présent en modification
  title: string;
  start: string; // ISO 8601
  end: string; // ISO 8601
}

/** Ligne de liste d'un engagement (sélection / état Vide). Seuls des engagements visibles y figurent. */
export interface EngagementListItem {
  engagementId: string;
  title: string; // déjà neutralisé (inerte) côté serveur
  type: EngagementTypeCode;
  start: string; // ISO 8601
  end: string; // ISO 8601
  decisionStatus: DecisionStatusCode;
  confidentiality: ConfidentialityCode;
  meetingCount: number;
}

/** Décision courante d'un engagement. `null` pour Pending (rien à divulguer sur un décideur inexistant). */
export interface EngagementDecisionView {
  status: DecisionStatusCode;
  decidedByProfileId: string | null;
  decidedAtUtc: string | null; // ISO 8601
  rationale: string | null;
}

/** Réunion rattachée à un engagement (US-023). */
export interface MeetingView {
  meetingId: string;
  title: string;
  start: string; // ISO 8601
  end: string; // ISO 8601
}

/** Vue détaillée d'un engagement (détail + décision + réunions) pour l'écran de décision. */
export interface EngagementDetail {
  engagementId: string;
  title: string;
  type: EngagementTypeCode;
  country: string;
  location: string;
  start: string; // ISO 8601
  end: string; // ISO 8601
  confidentiality: ConfidentialityCode;
  decision: EngagementDecisionView;
  meetings: MeetingView[];
  /**
   * B.3 — MissionId canonique si une mission est DÉJÀ provisionnée pour cet engagement ET lisible par le
   * profil (projection BC-02 cloisonnée, même source que le calendrier). Présent => l'écran propose
   * « Ouvrir l'espace mission » au lieu de « Créer une mission » (empêche une 2e mission). Absent => création.
   */
  missionId?: string | null;
}

/**
 * Résultat de lecture. `notfound` = 404 NEUTRE : indistinct d'un identifiant inconnu ou hors périmètre
 * (non-divulgation R-ENG-03). `unavailable`/`error` pilotent l'état Erreur avec reprise.
 */
export type ReadResult<T> =
  | { kind: 'ok'; value: T }
  | { kind: 'forbidden' }
  | { kind: 'notfound' }
  | { kind: 'unavailable' }
  | { kind: 'error'; status?: number };

/** Résultat d'écriture normalisé. `field` cible un message d'erreur de champ (validation). */
export type WriteResult<T> =
  | { kind: 'ok'; value: T }
  | { kind: 'invalid'; field: string; message: string }
  | { kind: 'forbidden' }
  | { kind: 'unavailable' }
  | { kind: 'error'; status?: number };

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

export interface EngagementApi {
  list(signal?: AbortSignal): Promise<ReadResult<EngagementListItem[]>>;
  get(engagementId: string, signal?: AbortSignal): Promise<ReadResult<EngagementDetail>>;
  register(input: RegisterEngagementInput, signal?: AbortSignal): Promise<WriteResult<{ engagementId: string }>>;
  decide(input: RecordDecisionInput, signal?: AbortSignal): Promise<WriteResult<{ status: string }>>;
  addMeeting(input: MeetingInput, signal?: AbortSignal): Promise<WriteResult<{ meetingId: string }>>;
  updateMeeting(input: MeetingInput, signal?: AbortSignal): Promise<WriteResult<{ meetingId: string }>>;
  removeMeeting(engagementId: string, meetingId: string, signal?: AbortSignal): Promise<WriteResult<Record<string, never>>>;
}

export function createHttpEngagementApi(baseUrl = ''): EngagementApi {
  const url = (path: string) => `${baseUrl.replace(/\/$/, '')}${path}`;
  const getInit = (signal?: AbortSignal): RequestInit => ({
    method: 'GET',
    credentials: 'same-origin',
    headers: { Accept: 'application/json' },
    signal,
  });
  return {
    list: async (signal) => {
      try {
        return await readRead<EngagementListItem[]>(await fetch(url('/api/v1/engagements'), getInit(signal)));
      } catch {
        return { kind: 'error' };
      }
    },
    get: async (engagementId, signal) => {
      try {
        const path = `/api/v1/engagements/${encodeURIComponent(engagementId)}`;
        return await readRead<EngagementDetail>(await fetch(url(path), getInit(signal)));
      } catch {
        return { kind: 'error' };
      }
    },
    register: async (input, signal) => {
      try {
        return await readWrite(await fetch(url('/api/v1/engagements'), jsonInit(input, signal)));
      } catch {
        return { kind: 'error' };
      }
    },
    decide: async (input, signal) => {
      try {
        return await readWrite(
          await fetch(url(`/api/v1/engagements/${encodeURIComponent(input.engagementId)}/decision`), jsonInit(input, signal)),
        );
      } catch {
        return { kind: 'error' };
      }
    },
    addMeeting: async (input, signal) => {
      try {
        return await readWrite(
          await fetch(url(`/api/v1/engagements/${encodeURIComponent(input.engagementId)}/meetings`), jsonInit(input, signal)),
        );
      } catch {
        return { kind: 'error' };
      }
    },
    updateMeeting: async (input, signal) => {
      try {
        const path = `/api/v1/engagements/${encodeURIComponent(input.engagementId)}/meetings/${encodeURIComponent(input.meetingId ?? '')}`;
        return await readWrite(await fetch(url(path), { ...jsonInit(input, signal), method: 'PUT' }));
      } catch {
        return { kind: 'error' };
      }
    },
    removeMeeting: async (engagementId, meetingId, signal) => {
      try {
        const path = `/api/v1/engagements/${encodeURIComponent(engagementId)}/meetings/${encodeURIComponent(meetingId)}`;
        return await readWrite(await fetch(url(path), { method: 'DELETE', credentials: 'same-origin', signal }));
      } catch {
        return { kind: 'error' };
      }
    },
  };
}
