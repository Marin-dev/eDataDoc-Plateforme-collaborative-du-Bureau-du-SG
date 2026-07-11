// BC-04 — Client de lecture/écriture de la production documentaire (US-040..044, US-061).
//
// IMPORTANT (sécurité) : ce client ne fait qu'APPELER le serveur. AUCUNE décision de visibilité, d'autorité
// (version faisant foi) ni d'autorisation n'est prise côté client. L'autorité de version est CALCULÉE
// SERVEUR (SEC-REQ-22) ; le cloisonnement mission/confidentialité (R-ACC-02/04) et l'autorisation des
// commandes (P03 pivot) sont appliqués CÔTÉ SERVEUR : un document hors périmètre n'est jamais reçu par le
// front (non-rendu, pas de grisage — non-divulgation). La requête ne porte AUCUN paramètre « périmètre/rôle ».
//
// Source de vérité runtime (URLs) : /livrables/00-contexte/infrastructure-locale.md — pas d'URL en dur.

import type {
  ConfidentialityCode,
  DocumentTypeCode,
  GroupingCode,
  SourceOfTruthBadgeCode,
} from './documentsLabels';

/** Contribution retenable pour consolidation (US-040) — seulement Submitted + sélectionnable, périmètre autorisé. */
export interface ContributionOptionView {
  contributionId: string;
  departmentCode: string;
  deliverableType?: DocumentTypeCode;
  deliverableLabel?: string;
  classification: ConfidentialityCode;
}

/**
 * US-082 — PROVENANCE d'un candidat d'assemblage : les contenus RÉUTILISÉS depuis le Knowledge Centre insérés
 * dans la mission arrivent dans la liste retenable (catalogue back) avec un `contributionId` de forme
 * « reused:<missionId>:<entryId> » (cf. HostContributionCatalog). Pure fonction de PRÉSENTATION : détecte cette
 * provenance côté client pour afficher un badge « issu du Knowledge Centre » — aucune décision d'accès (le
 * serveur reste seul juge de la sélectionnabilité R-CON-03).
 */
export function isReusedFromKnowledge(contributionId: string): boolean {
  return contributionId.startsWith('reused:');
}

/** Vue d'une version d'un Final Document (US-043 / US-061). Le badge est calculé serveur. */
export interface FinalDocumentVersionView {
  finalDocId: string;
  versionId: string;
  ordinal: number;
  missionId: string;
  type: DocumentTypeCode;
  grouping: GroupingCode;
  origin: 'Assembled' | 'Uploaded';
  classification: ConfidentialityCode;
  isCurrentSourceOfTruth: boolean;
  isFrozen: boolean;
  isSigned: boolean;
  badge: SourceOfTruthBadgeCode;
  sourceContributionCount: number;
  /**
   * Identité du Sign-off réel créé lors de la soumission (US-044 → BC-05, T-006-F1). Présent UNIQUEMENT
   * dans la réponse de `submitForSignOff` ; sert à ouvrir l'écran SignOffPanel sur la cible exacte.
   */
  signOffId?: string;
  /** US-046 (DEC-0109) : lien/chemin fichier de la version (stocké tel quel) ou absent. Rendu en lien ouvrable sûr. */
  sourceFileLink?: string | null;
}

/**
 * US-045 (ADR-030) — Section de l'aperçu structuré : contenu TEXTE d'une contribution retenue, dans l'ordre
 * d'assemblage, avec son en-tête (Direction source + libellé). Le texte est INERTE ; il est échappé AU SINK
 * au rendu (React échappe le contenu texte — ADR-013). Aucun HTML actif n'est reçu du serveur.
 */
export interface PreviewSectionView {
  order: number;
  departmentCode: string;
  deliverableLabel?: string | null;
  text: string;
}

/** US-045 — Source composant la version (identité + libellé). Aucun contenu. */
export interface PreviewSourceView {
  contributionId: string;
  departmentCode: string;
  deliverableLabel?: string | null;
}

/**
 * US-045 (ADR-030) — Aperçu STRUCTURÉ d'une version consolidée : sections de contenu texte (ordre
 * d'assemblage), liste des sources, marqueur « version faisant foi » (calcul serveur, R-FIN-01). Aucun rendu
 * binaire (le seam M365 reste post-MVP) ; aucune donnée ne sort de la plateforme (résidence G0 q8).
 */
export interface StructuredPreviewView {
  finalDocId: string;
  versionId: string;
  ordinal: number;
  /** Vrai UNIQUEMENT sur la version faisant foi ET signée (R-FIN-01). Calculé serveur (SEC-REQ-22). */
  isSourceOfTruth: boolean;
  sections: PreviewSectionView[];
  sources: PreviewSourceView[];
  confidentialityCode: ConfidentialityCode;
}

/** Accusé de production (assemblage US-041 / upload US-042). */
export interface FinalDocumentReceiptView {
  finalDocId: string;
  versionId: string;
  ordinal: number;
  type: DocumentTypeCode;
  grouping: GroupingCode;
  origin: 'Assembled' | 'Uploaded';
  isCurrentSourceOfTruth: boolean;
  classification: ConfidentialityCode;
  /** US-046 : lien/chemin fichier accepté (stocké tel quel) ou absent, pour affichage immédiat en lien ouvrable sûr. */
  sourceFileLink?: string | null;
}

/**
 * Résultat générique. `empty`/`notfound` sont indistinguables d'une absence réelle (non-divulgation).
 * `forbidden` = 403 neutre ; `conflict` = 409 (version figée, sélection non conforme) ; `unavailable`/
 * `error` pilotent l'état Erreur avec reprise ; `invalid` remonte un message de champ (validation).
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

export interface AssembleDocumentPayload {
  missionId: string;
  documentType: DocumentTypeCode;
  grouping: GroupingCode;
  contributionIds: string[];
  /** US-046 (DEC-0109) : lien/chemin fichier optionnel de la version produite. Validé/refusé côté serveur. */
  sourceFileLink?: string;
}

export interface UploadFinalDocumentPayload {
  missionId: string;
  documentType: DocumentTypeCode;
  grouping: GroupingCode;
  classification?: ConfidentialityCode;
  ownerDepartmentCode?: string;
  // Le fichier est téléversé via multipart ; contrôle antimalware/conformité côté serveur AVANT stockage
  // (SEC-REQ-20, AB-07). Ici, seule la référence logique est passée.
  file: { filename: string; contentType: string; sizeBytes: number; contentRef: string };
  /** US-046 (DEC-0109) : lien/chemin fichier optionnel de la version uploadée. Validé/refusé côté serveur. */
  sourceFileLink?: string;
}

/** Contrat client BC-04. L'AppShell injecte une implémentation réelle (fetch). */
export interface DocumentsApi {
  listSelectableContributions(
    missionId: string,
    filters?: { documentType?: DocumentTypeCode; departmentCode?: string },
    signal?: AbortSignal,
  ): Promise<ApiResult<ContributionOptionView[]>>;
  assemble(payload: AssembleDocumentPayload): Promise<ApiResult<FinalDocumentReceiptView>>;
  upload(payload: UploadFinalDocumentPayload): Promise<ApiResult<FinalDocumentReceiptView>>;
  markSourceOfTruth(finalDocId: string, versionId: string): Promise<ApiResult<FinalDocumentReceiptView>>;
  submitForSignOff(finalDocId: string, versionId: string): Promise<ApiResult<FinalDocumentVersionView>>;
  getCurrent(
    missionId: string,
    documentType: DocumentTypeCode,
    grouping: GroupingCode,
    signal?: AbortSignal,
  ): Promise<ApiResult<FinalDocumentVersionView>>;
  openVersion(finalDocId: string, versionId: string, signal?: AbortSignal): Promise<ApiResult<FinalDocumentVersionView>>;
  listCurrentForMission(missionId: string, signal?: AbortSignal): Promise<ApiResult<FinalDocumentVersionView[]>>;
  /** US-045 (ADR-030) — Aperçu structuré d'une version : sections texte + sources + marqueur (garde serveur). */
  getStructuredPreview(
    missionId: string,
    finalDocId: string,
    versionId: string,
    signal?: AbortSignal,
  ): Promise<ApiResult<StructuredPreviewView>>;
  /**
   * E4 (visualiseur) — URL (relative) du CONTENU d'une version d'un Final Document, pour l'afficher dans le
   * visualiseur in-app (texte/markdown/PDF selon le type servi). L'adressage passe par l'identité
   * (mission + finalDoc + version) ; la garde d'accès reste 100 % SERVEUR (403/404 neutre hors périmètre).
   * Aucune décision de visibilité côté client : cette méthode ne fabrique qu'une URL (aucune I/O).
   */
  documentContentUrl(missionId: string, finalDocId: string, versionId: string): string;
}

export function createHttpDocumentsApi(baseUrl = ''): DocumentsApi {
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

  const qs = (params: Record<string, string | undefined>) => {
    const entries = Object.entries(params).filter(([, v]) => v != null && v !== '') as [string, string][];
    return entries.length ? `?${new URLSearchParams(entries).toString()}` : '';
  };

  return {
    listSelectableContributions: (missionId, filters, signal) =>
      get<ContributionOptionView[]>(
        `/api/v1/missions/${encodeURIComponent(missionId)}/contributions/selectable${qs({
          documentType: filters?.documentType,
          departmentCode: filters?.departmentCode,
        })}`,
        signal,
      ),
    assemble: (payload) => post<FinalDocumentReceiptView>('/api/v1/final-documents/assemble', payload),
    upload: (payload) => post<FinalDocumentReceiptView>('/api/v1/final-documents/upload', payload),
    markSourceOfTruth: (finalDocId, versionId) =>
      post<FinalDocumentReceiptView>(
        `/api/v1/final-documents/${encodeURIComponent(finalDocId)}/versions/${encodeURIComponent(versionId)}/mark-source-of-truth`,
        {},
      ),
    submitForSignOff: (finalDocId, versionId) =>
      post<FinalDocumentVersionView>(
        `/api/v1/final-documents/${encodeURIComponent(finalDocId)}/versions/${encodeURIComponent(versionId)}/submit-sign-off`,
        {},
      ),
    getCurrent: (missionId, documentType, grouping, signal) =>
      get<FinalDocumentVersionView>(
        `/api/v1/missions/${encodeURIComponent(missionId)}/final-documents/current${qs({ documentType, grouping })}`,
        signal,
      ),
    openVersion: (finalDocId, versionId, signal) =>
      get<FinalDocumentVersionView>(
        `/api/v1/final-documents/${encodeURIComponent(finalDocId)}/versions/${encodeURIComponent(versionId)}`,
        signal,
      ),
    listCurrentForMission: (missionId, signal) =>
      get<FinalDocumentVersionView[]>(
        `/api/v1/missions/${encodeURIComponent(missionId)}/final-documents/current-versions`,
        signal,
      ),
    getStructuredPreview: (missionId, finalDocId, versionId, signal) =>
      get<StructuredPreviewView>(
        `/api/v1/missions/${encodeURIComponent(missionId)}/documents/${encodeURIComponent(finalDocId)}/versions/${encodeURIComponent(versionId)}/preview`,
        signal,
      ),
    documentContentUrl: (missionId, finalDocId, versionId) =>
      url(
        `/api/v1/missions/${encodeURIComponent(missionId)}/final-documents/${encodeURIComponent(finalDocId)}/versions/${encodeURIComponent(versionId)}/content`,
      ),
  };
}
