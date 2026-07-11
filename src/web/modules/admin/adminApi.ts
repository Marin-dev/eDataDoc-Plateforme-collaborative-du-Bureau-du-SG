// F6 — Client de l'Administration des accès (US-090 profils & rôles, US-091 cloisonnement &
// confidentialité, US-092 profondeur de sign-off, US-093 garde-fou mode simulé). Consommé par l'écran
// /administration.
//
// IMPORTANT (sécurité) : ce client ne fait qu'APPELER le serveur. AUCUNE décision d'autorisation n'est
// prise côté client. Le cloisonnement de l'administration à P07 (R-ACC-06), la validation d'intégrité du
// modèle (rôle valide, portée non vide, Department existante), l'invariant « >= 1 étape » du Sign-off et
// le garde-fou fail-closed du mode simulé sont appliqués CÔTÉ SERVEUR : un accès hors droits renvoie 403
// NEUTRE (non-divulgation), une entrée invalide renvoie 422. Le front ne transmet ni identité ni portée
// (l'identité simulée vit dans le cookie x-sim-profile, lu par le host en NonProduction).
//
// Source de vérité runtime (URLs) : /livrables/00-contexte/infrastructure-locale.md — pas d'URL en dur.

/** Vue à plat d'un Access Profile (US-090) : rôle + périmètre (moindre privilège). */
export interface AccessProfileView {
  profileId: string;
  role: string; // enum serveur (« P07_Admin »…)
  allDepartments: boolean;
  departments: string[];
}

/** Vue d'une habilitation de confidentialité (US-091) — entrée de l'ACL applicative (source de vérité). */
export interface ConfidentialityEntitlementView {
  role: string;
  department: string;
  level: string; // enum serveur (« HighlyConfidential »…)
}

/** Données de référence pour les listes de l'écran (rôles / departments / niveaux). */
export interface AccessReferenceView {
  roles: string[];
  departments: string[];
  levels: string[];
}

/** Profondeur EFFECTIVE d'une portée de Sign-off (US-092) — défaut mono-étape (1) si non réglée. */
export interface SignOffDepthView {
  scopeKey: string;
  depth: number;
  steps: string[]; // rôles approbateurs ordonnés (« P03 », « P02 »…)
}

/** Statut du garde-fou du mode simulé (US-093) : autorisé / message / environnement résolu. */
export interface SimulatedModeStatusView {
  allowed: boolean;
  message: string;
  environmentUnavailable: boolean;
  environment: string; // « NonProduction » | « Production » | « Unknown »
}

/** Corps de création/mise à jour d'un profil (US-090). Périmètre explicite (moindre privilège). */
export interface UpsertProfilePayload {
  profileId: string;
  role: string;
  allDepartments: boolean;
  departments: string[];
}

/** Corps d'habilitation de confidentialité (US-091). */
export interface GrantConfidentialityPayload {
  role: string;
  department: string;
  level: string;
}

/** Corps de configuration de la profondeur (US-092) : preset OU rôles ordonnés explicites. */
export interface ConfigureDepthPayload {
  scopeKey: string;
  preset?: string;
  approverRolesInOrder?: string[];
}

/**
 * Résultat générique. `forbidden` = 403 neutre (non-divulgation R-ACC-06) ; `invalid` = 422 (message) ;
 * `unavailable`/`error` pilotent l'état Erreur avec reprise. Aligné sur les autres clients (knowledgeApi).
 */
export type ApiResult<T> =
  | { kind: 'ok'; value: T }
  | { kind: 'forbidden' }
  | { kind: 'notfound' }
  | { kind: 'invalid'; message?: string }
  | { kind: 'unavailable' }
  | { kind: 'error'; status?: number };

async function readResult<T>(response: Response): Promise<ApiResult<T>> {
  if (response.status === 403) return { kind: 'forbidden' };
  if (response.status === 404) return { kind: 'notfound' };
  if (response.status === 422) {
    const body = (await response.json().catch(() => ({}))) as { message?: string };
    return { kind: 'invalid', message: body.message };
  }
  if (response.status === 503) return { kind: 'unavailable' };
  if (!response.ok) return { kind: 'error', status: response.status };
  const value = (await response.json()) as T;
  return { kind: 'ok', value };
}

/** Accusé simple des mutations (message serveur). */
export interface AckView {
  message: string;
}

/** Contrat client de l'Administration. L'AppShell injecte une implémentation réelle (fetch). */
export interface AdminApi {
  listProfiles(signal?: AbortSignal): Promise<ApiResult<AccessProfileView[]>>;
  upsertProfile(payload: UpsertProfilePayload): Promise<ApiResult<AckView>>;
  listConfidentiality(signal?: AbortSignal): Promise<ApiResult<ConfidentialityEntitlementView[]>>;
  grantConfidentiality(payload: GrantConfidentialityPayload): Promise<ApiResult<AckView>>;
  getReference(signal?: AbortSignal): Promise<ApiResult<AccessReferenceView>>;
  getSignOffDepth(scopeKey: string, signal?: AbortSignal): Promise<ApiResult<SignOffDepthView>>;
  configureSignOffDepth(payload: ConfigureDepthPayload): Promise<ApiResult<SignOffDepthView>>;
  getSimulatedModeStatus(signal?: AbortSignal): Promise<ApiResult<SimulatedModeStatusView>>;
}

export function createHttpAdminApi(baseUrl = ''): AdminApi {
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
    listProfiles: (signal) => get<AccessProfileView[]>('/api/v1/access/profiles', signal),
    upsertProfile: (payload) => post<AckView>('/api/v1/access/profiles', payload),
    listConfidentiality: (signal) => get<ConfidentialityEntitlementView[]>('/api/v1/access/confidentiality', signal),
    grantConfidentiality: (payload) => post<AckView>('/api/v1/access/confidentiality', payload),
    getReference: (signal) => get<AccessReferenceView>('/api/v1/access/reference', signal),
    getSignOffDepth: (scopeKey, signal) =>
      get<SignOffDepthView>(`/api/v1/signoff-config?scopeKey=${encodeURIComponent(scopeKey)}`, signal),
    configureSignOffDepth: (payload) => post<SignOffDepthView>('/api/v1/signoff-config', payload),
    getSimulatedModeStatus: (signal) => get<SimulatedModeStatusView>('/api/v1/system/simulated-mode-status', signal),
  };
}
