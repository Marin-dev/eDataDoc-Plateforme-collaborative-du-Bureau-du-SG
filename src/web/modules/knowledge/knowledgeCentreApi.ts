// BC-06 — Client du Knowledge Centre : parcours par catégories (US-081) + réutilisation d'un contenu antérieur
// (US-082). Consommé par l'écran KnowledgeCentreBrowser (F5).
//
// IMPORTANT (sécurité) : ce client ne fait qu'APPELER le serveur. AUCUNE décision d'autorisation n'est prise
// côté client. Le cloisonnement (R-SRC-02), la règle R-REP-02 (report Published uniquement) et l'autorisation
// de réutilisation (rôle P03) sont appliqués CÔTÉ SERVEUR : une entrée hors périmètre n'est jamais renvoyée
// (elle n'existe pas dans la réponse), un accès direct non habilité renvoie 404 NEUTRE, une réutilisation hors
// droits renvoie 403 NEUTRE. Le front ne transmet ni identité ni portée (cookie x-sim-profile lu par le host).
//
// Source de vérité runtime (URLs) : /livrables/00-contexte/infrastructure-locale.md — pas d'URL en dur.

import type { ApiResult } from './knowledgeApi';
import type { ConfidentialityCode } from './knowledgeLabels';

/** Catégorie d'une entrée du Knowledge Centre (US-081) — valeur EN canonique = enum serveur. */
export type KnowledgeCategoryCode =
  | 'MissionReport'
  | 'Reference'
  | 'Template'
  | 'Guideline'
  | 'KeyCorporateDocument';

/** Vue d'une entrée du Knowledge Centre (US-081/082). Ne matérialise QUE des entrées habilitées (filtre serveur R-SRC-02). */
export interface KnowledgeCentreEntryView {
  entryId: string;
  category: KnowledgeCategoryCode;
  title: string;
  confidentiality: ConfidentialityCode;
  department?: string | null;
  reuseCount: number;
}

/** Un groupe du parcours : une catégorie et ses entrées habilitées (US-081). */
export interface KnowledgeCentreCategoryView {
  category: KnowledgeCategoryCode;
  entries: KnowledgeCentreEntryView[];
}

/** Vue du parcours (US-081) : catégories ordonnées + total visible + drapeau Vide (déclenche la sortie côté UI). */
export interface KnowledgeCentreView {
  categories: KnowledgeCentreCategoryView[];
  totalVisible: number;
  isEmpty: boolean;
}

/** Confirmation d'une réutilisation aboutie (US-082) : trace l'origine + le compteur K8 incrémenté. */
export interface ReuseConfirmationView {
  entryId: string;
  targetMissionId: string;
  newReuseCount: number;
}

/** Corps de la commande de réutilisation (US-082). L'EntryId est porté par l'URL. */
export interface ReusePayload {
  targetMissionId: string;
}

/**
 * Mission ÉDITABLE proposée dans le sélecteur de mission cible (F5 / US-082). Ne matérialise QUE les missions
 * que l'utilisateur courant peut éditer (liste filtrée CÔTÉ SERVEUR) : chaque option est réellement acceptée
 * par la réutilisation (pas de cul-de-sac). Le libellé est présentationnel ; l'identité pilote l'écriture.
 */
export interface EditableMissionView {
  missionId: string;
  label?: string | null;
}

// ── O4 — DataDoc Wall + Annuaires (Contacts / Hôtels) ─────────────────────────────────────────────
// Read models complémentaires du Knowledge Centre (BC-06). Le cloisonnement (R-ACC-04) et les gardes
// d'écriture (P03/P07 Wall, P05/P07 annuaires) sont appliqués CÔTÉ SERVEUR ; le front ne matérialise QUE
// des éléments habilités (une annonce/entrée hors périmètre n'existe pas dans la réponse) et masque les CTA
// d'écriture hors rôle sans jamais être la garde.

/** Catégorie d'une annonce du DataDoc Wall (O4) — valeur EN canonique = enum serveur. */
export type WallPostCategoryCode = 'Announcement' | 'Reminder' | 'Information';

/** Type d'une entrée d'annuaire (O4) — valeur EN canonique = enum serveur. */
export type DirectoryEntryKindCode = 'Contact' | 'Hotel';

/** Vue d'une annonce du DataDoc Wall (O4). Corps INERTE (échappé au rendu) ; horodatage serveur. */
export interface WallPostView {
  postId: string;
  title: string;
  body: string;
  category: WallPostCategoryCode;
  publishedBy: string;
  publishedAt: string;
  confidentiality: ConfidentialityCode;
  department?: string | null;
  relatedMissionId?: string | null;
}

/** Fil du DataDoc Wall (O4) : annonces habilitées (ordre anté-chronologique) + drapeau Vide. */
export interface WallView {
  posts: WallPostView[];
  isEmpty: boolean;
}

/** Vue d'une entrée d'annuaire (O4) : champs communs + spécifiques par type (Contact / Hôtel). */
export interface DirectoryEntryView {
  entryId: string;
  kind: DirectoryEntryKindCode;
  name: string;
  role?: string | null;
  organization?: string | null;
  email?: string | null;
  phone?: string | null;
  city?: string | null;
  contactPhone?: string | null;
  notes?: string | null;
  country?: string | null;
  confidentiality: ConfidentialityCode;
  department?: string | null;
  tags: string[];
}

/** Répertoire (O4) : entrées habilitées d'un type donné + drapeau Vide (déclenche la sortie côté UI). */
export interface DirectoryView {
  kind: DirectoryEntryKindCode;
  entries: DirectoryEntryView[];
  isEmpty: boolean;
}

/** Corps de la commande de publication d'une annonce (O4). Garde SERVEUR P03/P07. */
export interface PublishWallPostPayload {
  title: string;
  body: string;
  category?: WallPostCategoryCode;
  confidentiality?: ConfidentialityCode;
  departmentCode?: string | null;
  relatedMissionId?: string | null;
}

/** Corps de la commande de gestion d'une entrée d'annuaire (O4). Garde SERVEUR P05/P07. */
export interface UpsertDirectoryPayload {
  entryId?: string | null;
  kind: DirectoryEntryKindCode;
  name: string;
  role?: string | null;
  organization?: string | null;
  email?: string | null;
  phone?: string | null;
  city?: string | null;
  contactPhone?: string | null;
  notes?: string | null;
  country?: string | null;
  confidentiality?: ConfidentialityCode;
  departmentCode?: string | null;
  tags?: string[];
}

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

/** Contrat client du Knowledge Centre. L'AppShell injecte une implémentation réelle (fetch). */
export interface KnowledgeCentreApi {
  browse(signal?: AbortSignal): Promise<ApiResult<KnowledgeCentreView>>;
  consult(entryId: string, signal?: AbortSignal): Promise<ApiResult<KnowledgeCentreEntryView>>;
  reuse(entryId: string, payload: ReusePayload): Promise<ApiResult<ReuseConfirmationView>>;
  /** F5 / US-082 : missions éditables par l'utilisateur courant (alimente le sélecteur de mission cible). */
  listEditableMissions(signal?: AbortSignal): Promise<ApiResult<EditableMissionView[]>>;
  /** O4 : fil du DataDoc Wall (annonces habilitées, cloisonnées serveur). */
  listWallPosts(signal?: AbortSignal): Promise<ApiResult<WallView>>;
  /** O4 : publier une annonce (garde SERVEUR P03/P07 ; 403 neutre sinon). */
  publishWallPost(payload: PublishWallPostPayload): Promise<ApiResult<WallPostView>>;
  /** O4 : répertoire d'un type (Contacts / Hôtels) + filtre léger optionnel (côté données autorisées). */
  listDirectory(kind: DirectoryEntryKindCode, filter?: string, signal?: AbortSignal): Promise<ApiResult<DirectoryView>>;
  /** O4 : ajouter / mettre à jour une entrée d'annuaire (garde SERVEUR P05/P07 ; 403 neutre sinon). */
  upsertDirectoryEntry(payload: UpsertDirectoryPayload): Promise<ApiResult<DirectoryEntryView>>;
  /**
   * E5 (visualiseur E4) — URL (relative) du CONTENU TEXTE d'une entrée du Knowledge Centre, pour l'afficher
   * dans le visualiseur in-app. L'adressage passe par l'identité (entryId) ; la garde d'accès reste 100 %
   * SERVEUR (même garde que la consultation : cloisonnement R-SRC-02 + confidentialité + Published R-REP-02 →
   * 404 NEUTRE hors périmètre, aucune fuite). Aucune décision de visibilité côté client : cette méthode ne
   * fabrique qu'une URL (aucune I/O). Même patron que documentsApi.documentContentUrl / requestsApi.attachmentContentUrl.
   */
  entryContentUrl(entryId: string): string;
}

export function createHttpKnowledgeCentreApi(baseUrl = ''): KnowledgeCentreApi {
  const url = (path: string) => `${baseUrl.replace(/\/$/, '')}${path}`;
  const entry = (id: string) => `/api/v1/knowledge-centre/${encodeURIComponent(id)}`;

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
        headers: { Accept: 'application/json', 'Content-Type': 'application/json' },
        body: JSON.stringify(body ?? {}),
      });
      return await readResult<T>(res);
    } catch {
      return { kind: 'error' };
    }
  };

  const directoryPath = (kind: DirectoryEntryKindCode, filter?: string) => {
    const params = new URLSearchParams({ kind: kind.toLowerCase() });
    if (filter && filter.trim().length > 0) params.set('filter', filter.trim());
    return `/api/v1/knowledge-centre/directory?${params.toString()}`;
  };

  return {
    browse: (signal) => get<KnowledgeCentreView>('/api/v1/knowledge-centre', signal),
    consult: (entryId, signal) => get<KnowledgeCentreEntryView>(entry(entryId), signal),
    reuse: (entryId, payload) => post<ReuseConfirmationView>(`${entry(entryId)}/reuse`, payload),
    listEditableMissions: (signal) =>
      get<EditableMissionView[]>('/api/v1/knowledge-centre/editable-missions', signal),
    listWallPosts: (signal) => get<WallView>('/api/v1/knowledge-centre/wall', signal),
    publishWallPost: (payload) => post<WallPostView>('/api/v1/knowledge-centre/wall', payload),
    listDirectory: (kind, filter, signal) => get<DirectoryView>(directoryPath(kind, filter), signal),
    upsertDirectoryEntry: (payload) => post<DirectoryEntryView>('/api/v1/knowledge-centre/directory', payload),
    entryContentUrl: (entryId) => url(`${entry(entryId)}/content`),
  };
}
