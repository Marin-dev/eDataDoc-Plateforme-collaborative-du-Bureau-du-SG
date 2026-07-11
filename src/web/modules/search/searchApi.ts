// BC-07 — Client de recherche légère cloisonnée (US-080).
//
// Recherche LÉGÈRE, NON-IA, read-only (R-SRC-01) : le client ne fait qu'un GET ; aucune donnée ne sort
// de la frontière de résidence (SEC-REQ-23) — l'index et le moteur restent serveur. Le filtrage par
// droits est fait CÔTÉ SERVEUR (R-SRC-02) : la réponse ne contient que des entrées autorisées, jamais
// l'existence d'un objet hors périmètre (AB-06). La session (cookie httpOnly) porte l'identité serveur ;
// le client n'envoie AUCUNE identité ni portée (il ne peut donc pas élargir son périmètre, SEC-REQ-05).

export type SearchKindCode = 'Mission' | 'Document' | 'Person' | 'KnowledgeItem';
export type ConfidentialityCode = 'PublicInternal' | 'Confidential' | 'HighlyConfidential';

export interface SearchResultView {
  entryId: string;
  kind: SearchKindCode; // code canonique EN -> libellé FR calculé par searchLabels
  title: string; // métadonnée autorisée (jamais un extrait de contenu, R-SRC-01)
  departmentCode: string | null;
  confidentiality: ConfidentialityCode;
  missionRef: string | null;
  // US-080 (spec recherche.md l.42) : objet faisant foi (report publié R-REP-02 / version SoT). Pilote le
  // badge « Publié / Version faisant foi ». Optionnel : absent d'un back plus ancien ⇒ traité comme false.
  isAuthoritative?: boolean;
}

export interface SearchResults {
  normalizedQuery: string;
  items: SearchResultView[];
  totalAuthorized: number;
}

export type SearchOutcome =
  | { kind: 'ok'; results: SearchResults }
  | { kind: 'invalid' } // 400 — requête hors bornes (validation serveur), message neutre
  | { kind: 'unauthorized' } // 401 — non authentifié
  | { kind: 'unavailable' } // 503 — moteur indisponible (état Erreur + retry)
  | { kind: 'error'; status?: number };

export interface SearchRequest {
  term: string;
  maxResults?: number;
}

/**
 * Lance une recherche légère. Ne transmet QUE le terme et la pagination : jamais d'identité/portée
 * (résolues serveur). Toute réponse d'erreur reste NEUTRE (aucune fuite d'existence d'objet).
 */
export async function search(req: SearchRequest, signal?: AbortSignal): Promise<SearchOutcome> {
  const params = new URLSearchParams();
  params.set('q', req.term);
  if (req.maxResults) params.set('maxResults', String(req.maxResults));

  try {
    const response = await fetch(`/api/v1/search?${params.toString()}`, {
      method: 'GET',
      credentials: 'same-origin',
      headers: { Accept: 'application/json' },
      signal,
    });

    if (response.status === 400) return { kind: 'invalid' };
    if (response.status === 401) return { kind: 'unauthorized' };
    if (response.status === 503) return { kind: 'unavailable' };
    if (!response.ok) return { kind: 'error', status: response.status };

    const results = (await response.json()) as SearchResults;
    return { kind: 'ok', results };
  } catch {
    // Échec réseau/annulation : traité comme indisponibilité (état Erreur + retry), aucun résultat partiel.
    return { kind: 'error' };
  }
}
