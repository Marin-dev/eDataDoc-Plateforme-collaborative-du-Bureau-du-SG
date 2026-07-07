// BC-03 — Client de lecture/écriture des demandes d'inputs et contributions (US-030..036, US-002).
//
// IMPORTANT (sécurité) : ce client ne fait qu'APPELER le serveur. AUCUNE décision de visibilité ni
// d'autorisation n'est prise côté client. Le cloisonnement Department (R-INP-06 / R-ACC-03) et
// l'autorisation des commandes (DataDoc vs contributeur) sont appliqués CÔTÉ SERVEUR : une demande hors
// périmètre n'est jamais reçue par le front (non-rendu, pas de grisage — non-divulgation, AB-01). La
// requête ne porte AUCUN paramètre « périmètre/rôle » : le serveur ignorerait tout champ de ce type.
//
// Source de vérité runtime (URLs) : /livrables/00-contexte/infrastructure-locale.md — pas d'URL en dur.

import type { ConfidentialityCode, DerivedDraftStatusCode } from './requestsLabels';

/** Dernier renvoi pour révision projeté vers le contributeur (US-034). Feedback déjà neutralisé serveur. */
export interface RevisionReturnView {
  atUtc: string; // ISO 8601, horodatage serveur
  byProfileId: string;
  feedback: string;
}

/** Ligne du Request Centre / du suivi — seulement des demandes que l'utilisateur peut voir. */
export interface RequestLineView {
  requestId: string;
  draftId: string;
  title: string; // déjà neutralisé (inerte) côté serveur
  deliverable: string;
  departmentCode: string;
  status: DerivedDraftStatusCode; // dérivé serveur (dont Overdue)
  sendBy: string; // ISO 8601
  classification: ConfidentialityCode;
  missionId?: string;
  /** US-034 (R-AUDIT-04) : dernier renvoi pour révision (présent = Draft ré-ouvert après un renvoi). */
  lastRevision?: RevisionReturnView | null;
  /** US-032 (R-AUDIT-05) : brouillon serveur restitué à la réouverture (contenu de travail neutralisé). */
  workingContent?: string | null;
  /** US-032 : sujets proposés déjà enregistrés (restitués à la réouverture). */
  proposedTopics?: string[] | null;
  /** US-036 (R-AUDIT-09) : progression de la demande — nombre de Departments ayant répondu (reçu). */
  received?: number;
  /** US-036 (R-AUDIT-09) : progression de la demande — nombre de Departments ciblées (dans le périmètre). */
  target?: number;
}

/** Tâche du tableau de bord d'accueil (US-002) : agrège BC-03 (demandes) et BC-09 (notifications). */
export interface DashboardTaskView {
  sourceId: string;
  title: string;
  origin: 'InputRequest' | 'Notification';
  departmentCode?: string;
  status?: DerivedDraftStatusCode;
  dueUtc?: string; // ISO 8601
  overdue: boolean;
  classification: ConfidentialityCode;
}

/** Accusé de réception d'une soumission (US-032). */
export interface ContributionReceiptView {
  contributionId: string;
  draftId: string;
  requestId: string;
  submittedAtUtc: string;
  overdue: boolean;
}

/**
 * Résultat générique. `empty` est indistinguable d'une absence réelle (aucun compteur masqué).
 * `forbidden` = 403 neutre ; `notfound` = 404 neutre (non-divulgation) ; `unavailable`/`error`
 * pilotent l'état Erreur avec reprise ; `invalid` remonte un message de champ (validation).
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
  if (response.status === 409) return { kind: 'conflict' };
  if (response.status === 422) {
    const body = (await response.json().catch(() => ({}))) as { field?: string; message?: string };
    return { kind: 'invalid', field: body.field, message: body.message };
  }
  if (response.status === 503) return { kind: 'unavailable' };
  if (!response.ok) return { kind: 'error', status: response.status };
  const value = (await response.json()) as T;
  return { kind: 'ok', value };
}

export interface CreateInputRequestPayload {
  missionId?: string;
  meetingRef?: string;
  title: string;
  deliverables: string;
  topic: string;
  audience?: string;
  typeOfSpeech?: string;
  length?: string;
  comments?: string;
  targetDepartmentCodes: string[];
  sendBy: string; // ISO 8601, échéance future
  classification?: ConfidentialityCode;
}

/**
 * Charge utile d'un BROUILLON de demande (US-030, R-AUDIT-09). Contrairement à une demande émise, un
 * brouillon peut être incomplet : tous les champs sont optionnels (les invariants R-INP-01 ne sont
 * vérifiés qu'à l'émission). Les champs absents sont omis du corps (le serveur les traite comme nuls).
 */
export type InputRequestDraftPayload = Partial<CreateInputRequestPayload>;

export interface SubmitContributionPayload {
  draftId: string;
  inlineContent?: string;
  proposedTopics?: string[];
  // Les pièces jointes sont téléversées via multipart ; contrôle antimalware/conformité côté serveur
  // AVANT stockage (SEC-REQ-20). Ici, seule la référence logique est passée.
  attachmentRefs?: { filename: string; contentType: string; sizeBytes: number; contentRef: string }[];
}

/** Charge utile de sauvegarde de brouillon (US-032, R-AUDIT-05). Aucune soumission : le Draft reste Pending. */
export interface SaveDraftPayload {
  draftId: string;
  content?: string;
  proposedTopics?: string[];
}

/** Contrat client BC-03. L'AppShell injecte une implémentation réelle (fetch). */
export interface RequestsApi {
  listMyRequests(signal?: AbortSignal): Promise<ApiResult<RequestLineView[]>>;
  getMyDraft(draftId: string, signal?: AbortSignal): Promise<ApiResult<RequestLineView>>;
  createRequest(payload: CreateInputRequestPayload): Promise<ApiResult<{ requestId: string }>>;
  /** US-030 (R-AUDIT-09) : enregistre la saisie comme BROUILLON (non émise ; aucun Draft, aucune notification). */
  saveInputRequestDraft(payload: InputRequestDraftPayload): Promise<ApiResult<{ draftRef: string }>>;
  submitContribution(payload: SubmitContributionPayload): Promise<ApiResult<ContributionReceiptView>>;
  /** US-032 : enregistre le brouillon serveur SANS soumettre (le Draft reste Pending). */
  saveDraft(payload: SaveDraftPayload): Promise<ApiResult<null>>;
  declareNoInputs(draftId: string, reason?: string): Promise<ApiResult<null>>;
  returnForRevision(draftId: string, feedback: string): Promise<ApiResult<null>>;
  cancelDraft(draftId: string, reason?: string): Promise<ApiResult<null>>;
  /** US-036 « Relancer » : émet une relance plateforme (échéance approchante) au contributeur du Draft. */
  remind(draftId: string): Promise<ApiResult<null>>;
  /**
   * US-036 / US-021 : suivi des demandes du périmètre autorisé (statut dérivé + progression + échéance).
   * `missionId` optionnel (US-021, R-AUDIT-09) : borne le suivi à une mission (bornage/validation serveur ;
   * une mission hors périmètre ne fait apparaître aucune ligne — jamais un contournement du cloisonnement).
   */
  track(missionId?: string, signal?: AbortSignal): Promise<ApiResult<RequestLineView[]>>;
  myTasks(signal?: AbortSignal): Promise<ApiResult<DashboardTaskView[]>>;
}

export function createHttpRequestsApi(baseUrl = ''): RequestsApi {
  const url = (path: string) => `${baseUrl.replace(/\/$/, '')}${path}`;
  const jsonHeaders = { Accept: 'application/json', 'Content-Type': 'application/json' };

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

  const post = async <T>(path: string, body: unknown): Promise<ApiResult<T>> => {
    try {
      const res = await fetch(url(path), {
        method: 'POST',
        credentials: 'same-origin',
        headers: jsonHeaders,
        body: JSON.stringify(body),
      });
      return await readResult<T>(res);
    } catch {
      return { kind: 'error' };
    }
  };

  return {
    listMyRequests: (signal) => get<RequestLineView[]>('/api/v1/request-centre', signal),
    getMyDraft: (draftId, signal) =>
      get<RequestLineView>(`/api/v1/request-centre/${encodeURIComponent(draftId)}`, signal),
    createRequest: (payload) => post<{ requestId: string }>('/api/v1/input-requests', payload),
    saveInputRequestDraft: (payload) => post<{ draftRef: string }>('/api/v1/input-requests/draft', payload),
    submitContribution: (payload) =>
      post<ContributionReceiptView>(
        `/api/v1/drafts/${encodeURIComponent(payload.draftId)}/contribution`,
        payload,
      ),
    saveDraft: (payload) =>
      post<null>(`/api/v1/drafts/${encodeURIComponent(payload.draftId)}/save`, {
        content: payload.content,
        proposedTopics: payload.proposedTopics,
      }),
    declareNoInputs: (draftId, reason) =>
      post<null>(`/api/v1/drafts/${encodeURIComponent(draftId)}/no-inputs`, { reason }),
    returnForRevision: (draftId, feedback) =>
      post<null>(`/api/v1/drafts/${encodeURIComponent(draftId)}/return`, { feedback }),
    cancelDraft: (draftId, reason) =>
      post<null>(`/api/v1/drafts/${encodeURIComponent(draftId)}/cancel`, { reason }),
    remind: (draftId) => post<null>(`/api/v1/drafts/${encodeURIComponent(draftId)}/remind`, {}),
    track: (missionId, signal) =>
      get<RequestLineView[]>(
        missionId
          ? `/api/v1/requests/tracking?missionId=${encodeURIComponent(missionId)}`
          : '/api/v1/requests/tracking',
        signal,
      ),
    myTasks: (signal) => get<DashboardTaskView[]>('/api/v1/dashboard/my-tasks', signal),
  };
}
