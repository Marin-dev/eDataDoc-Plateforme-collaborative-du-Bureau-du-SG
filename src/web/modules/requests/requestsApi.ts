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
  /**
   * US-039 (R-AUDIT-04) — verdict de la porte de révision #1 projeté DANS le suivi : `Validated` = la
   * contribution soumise a été RETENUE pour l'assemblage. OPTIONNEL : le back peut ne pas (encore) le
   * projeter dans ce read model — tant qu'il est absent, l'état d'acceptation n'est pas distinguable de
   * « Soumis » (DÉPENDANCE BACK, cf. note d'impl). Présent = le front rend le badge « Validée (retenue
   * pour l'assemblage) » et n'offre plus « Renvoyer en révision » (le renvoi d'une contribution déjà
   * retenue n'a pas de sens). Le serveur reste seul juge de la transition.
   */
  reviewStatus?: ContributionReviewStatusCode | null;
}

/** Verdict de la porte de révision #1 (US-039). Code EN canonique = valeur d'enum serveur. */
export type ContributionReviewStatusCode = 'PendingReview' | 'Validated';

/**
 * Élément de la FILE DE RÉVISION #1 côté DataDoc (US-039) : une contribution reçue à réviser (ou déjà
 * validée). Ne porte QUE ce que le DataDoc habilité peut voir (cloisonnement serveur). Le `contentPreview`
 * est un texte INERTE (échappé au sink d'affichage — ADR-013) ; jamais de HTML actif.
 */
export interface ContributionReviewItemView {
  requestId: string;
  draftId: string;
  contributionId: string;
  departmentCode: string;
  deliverable: string;
  title: string;
  classification: ConfidentialityCode;
  submittedAtUtc: string; // ISO 8601, horodatage serveur
  reviewStatus: ContributionReviewStatusCode;
  contentPreview: string;
  /** US-046 : lien/chemin fichier source (stocké tel quel) ou absent. Rendu en lien ouvrable sûr par le front. */
  sourceFileLink?: string | null;
  missionId?: string;
}

/**
 * Métadonnées d'une pièce jointe projetées dans l'APERÇU de contrôle (US-094 / ADR-034). NE PORTE QUE le nom,
 * le type MIME et la taille : la référence de stockage interne (`contentRef`) n'est JAMAIS transportée par le
 * serveur (ADR-034 §Contrainte de sécurité). Aucun rendu binaire in-app (Niveau 2, post-MVP).
 */
export interface PreviewAttachmentView {
  filename: string;
  contentType: string;
  sizeBytes: number;
}

/**
 * Aperçu d'une contribution INDIVIDUELLE au moment du contrôle (US-094 / ADR-034, grain contribution). Calculé
 * SERVEUR derrière les mêmes gardes que la file de révision (P03 habilité + cloisonnement). `fullContent` est le
 * texte INTÉGRAL déjà neutralisé serveur, transporté INERTE et échappé AU SINK par React (ADR-013) — jamais de
 * HTML actif. `sourceFileLink` est le SEUL lien affichable (US-046) ; `contentRef` n'existe pas dans ce contrat.
 */
export interface ContributionPreviewView {
  contributionId: string;
  departmentCode: string;
  classification: ConfidentialityCode;
  fullContent: string;
  attachments: PreviewAttachmentView[];
  sourceFileLink?: string | null;
}

/** Tâche du tableau de bord d'accueil (US-002/US-007) : agrège BC-03 (demandes), BC-05 (sign-offs) et BC-01 (invitations). */
export interface DashboardTaskView {
  sourceId: string;
  title: string;
  origin: 'InputRequest' | 'Notification';
  departmentCode?: string;
  status?: DerivedDraftStatusCode;
  dueUtc?: string; // ISO 8601
  overdue: boolean;
  classification: ConfidentialityCode;
  /**
   * US-007 — nature fine de la tâche, calculée SERVEUR. Pilote le routage front vers l'écran exact
   * (jamais un cul-de-sac, US-008) : "InputRequest" → suivi/request-centre, "SignOffPending" → SignOffPanel,
   * "EngagementDecision" → décision d'invitation. Absent = repli sur `origin`.
   */
  kind?: 'InputRequest' | 'SignOffPending' | 'EngagementDecision' | string;
  /** US-007 — mission portant l'objet cible (routage sign-off `/missions/{missionId}/documents/{sourceId}/signoff`). */
  missionId?: string;
}

/** Accusé de réception d'une soumission (US-032). */
export interface ContributionReceiptView {
  contributionId: string;
  draftId: string;
  requestId: string;
  submittedAtUtc: string;
  overdue: boolean;
  // US-046 : lien/chemin fichier accepté (stocké tel quel) ou absent. Rendu en lien ouvrable sûr par le front.
  sourceFileLink?: string | null;
}

/**
 * ADR-039 — Métadonnées d'une pièce jointe dans l'aperçu d'une contribution. `isPreviewable` = les octets
 * réels sont stockés côté serveur (le visualiseur E4 peut les afficher) ; `previewContentUri` = URL relative
 * GARDÉE où lire ces octets (jamais la référence de stockage interne `contentRef`), ou `null` si aucun
 * contenu n'est prévisualisable (métadonnées seules — Production fail-closed, ou fichier sans octets). Le
 * cloisonnement et l'autorisation restent 100 % SERVEUR : cet URI répond 403/404 neutre hors périmètre.
 */
export interface PreviewAttachmentView {
  filename: string;
  contentType: string;
  sizeBytes: number;
  isPreviewable: boolean;
  previewContentUri?: string | null;
}

/**
 * ADR-039 — Aperçu d'une contribution : texte intégral (déjà neutralisé serveur, à échapper AU SINK par
 * React — ADR-013) + pièces jointes avec indicateur/URI de contenu prévisualisable. Calculé SERVEUR
 * derrière la garde d'accès (rôle habilité + cloisonnement Department) ; ne porte JAMAIS le `contentRef`.
 */
export interface ContributionPreviewView {
  contributionId: string;
  departmentCode: string;
  classification: ConfidentialityCode;
  fullContent: string;
  attachments: PreviewAttachmentView[];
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
  // Contrôle antimalware/conformité côté serveur AVANT stockage (SEC-REQ-20). Les pièces jointes sont
  // téléversées via multipart ; ici la référence logique est passée.
  // ADR-039 (POC content store) : `contentBase64` OPTIONNEL = les OCTETS RÉELS du fichier (base64), pour
  // rendre le contenu prévisualisable in-app (visualiseur E4). Persistés seulement APRÈS un scan accepté
  // et seulement en NonProduction (fail-closed en Production). Absent = comportement métadonnées seules.
  attachmentRefs?: {
    filename: string;
    contentType: string;
    sizeBytes: number;
    contentRef: string;
    contentBase64?: string;
  }[];
  // US-046 (DEC-0109) : lien/chemin de fichier source optionnel (chemin local en dev, URL SharePoint en
  // prod). Validé côté serveur (liste blanche de schémas) puis stocké tel quel. Le serveur ignore/refuse
  // tout schéma dangereux — aucune décision de sécurité côté client.
  sourceFileLink?: string;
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
  /**
   * ADR-039 : APERÇU d'une contribution (texte intégral + pièces jointes avec indicateur/URI de contenu).
   * Garde SERVEUR (rôle habilité P03/P04 + cloisonnement Department) : 403 hors rôle, 404 neutre hors
   * périmètre / inexistant. Le visualiseur E4 consomme `attachments[].previewContentUri` pour le rendu.
   */
  getContributionPreview(
    contributionId: string,
    signal?: AbortSignal,
  ): Promise<ApiResult<ContributionPreviewView>>;
  /**
   * ADR-039 : URL (relative) du CONTENU RÉEL (octets) d'une pièce jointe, pour l'afficher dans le
   * visualiseur E4 (balise `<img>`/`<iframe>`/`<embed>` ou `fetch` → Blob). Identique à
   * `previewContentUri` renvoyé par l'aperçu (adressage par identité + index, jamais le `contentRef`).
   * La garde d'accès reste 100 % SERVEUR : cette URL répond 403/404 neutre hors périmètre.
   */
  attachmentContentUrl(contributionId: string, attachmentIndex: number): string;
  /** US-032 : enregistre le brouillon serveur SANS soumettre (le Draft reste Pending). */
  saveDraft(payload: SaveDraftPayload): Promise<ApiResult<null>>;
  declareNoInputs(draftId: string, reason?: string): Promise<ApiResult<null>>;
  returnForRevision(draftId: string, feedback: string): Promise<ApiResult<null>>;
  /**
   * US-039 (porte de révision #1) : file des contributions reçues à réviser d'une mission (DataDoc P03).
   * Refusée (403 neutre) hors P03 ; liste vide si rien à réviser. Le serveur reste l'autorité.
   */
  listContributionsToReview(missionId: string, signal?: AbortSignal): Promise<ApiResult<ContributionReviewItemView[]>>;
  /** US-039 : VALIDER une contribution reçue (DataDoc P03) → elle devient sélectionnable à l'assemblage. */
  validateContribution(draftId: string): Promise<ApiResult<null>>;
  /**
   * US-094 (ADR-034) : APERÇU d'une contribution individuelle au contrôle (DataDoc P03) — texte intégral
   * neutralisé + métadonnées des pièces jointes + lien source US-046. Mêmes gardes serveur que la file de
   * révision : 403 neutre hors P03 ; 404 neutre si introuvable / hors périmètre / autre mission (aucun oracle).
   */
  getContributionPreview(
    missionId: string,
    contributionId: string,
    signal?: AbortSignal,
  ): Promise<ApiResult<ContributionPreviewView>>;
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
    getContributionPreview: (contributionId, signal) =>
      get<ContributionPreviewView>(
        `/api/v1/contributions/${encodeURIComponent(contributionId)}/preview`,
        signal,
      ),
    attachmentContentUrl: (contributionId, attachmentIndex) =>
      url(
        `/api/v1/contributions/${encodeURIComponent(contributionId)}/attachments/${attachmentIndex}/content`,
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
    listContributionsToReview: (missionId, signal) =>
      get<ContributionReviewItemView[]>(
        `/api/v1/missions/${encodeURIComponent(missionId)}/contributions/review`,
        signal,
      ),
    validateContribution: (draftId) =>
      post<null>(`/api/v1/drafts/${encodeURIComponent(draftId)}/validate`, {}),
    getContributionPreview: (missionId, contributionId, signal) =>
      get<ContributionPreviewView>(
        `/api/v1/missions/${encodeURIComponent(missionId)}/contributions/${encodeURIComponent(contributionId)}/preview`,
        signal,
      ),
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
