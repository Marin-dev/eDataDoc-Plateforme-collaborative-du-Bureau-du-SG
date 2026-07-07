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

  return {
    browse: (signal) => get<KnowledgeCentreView>('/api/v1/knowledge-centre', signal),
    consult: (entryId, signal) => get<KnowledgeCentreEntryView>(entry(entryId), signal),
    reuse: (entryId, payload) => post<ReuseConfirmationView>(`${entry(entryId)}/reuse`, payload),
    listEditableMissions: (signal) =>
      get<EditableMissionView[]>('/api/v1/knowledge-centre/editable-missions', signal),
  };
}
