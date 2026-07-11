// BC-08 — Contrat client de la connexion simulée (US-001).
//
// IMPORTANT (sécurité) : ce client ne fait qu'APPELER le serveur. Aucune décision d'accès
// n'est prise côté client. La sélection de profil est validée, le garde-fou production appliqué
// et l'événement AccessProfileSelected émis par le serveur (SimulatedLoginService, garde US-003).
// Le masquage côté client ne remplace jamais la garde serveur (R-ACC-06).

/** Rôles simulés du MVP (miroir du VO `Role` domaine, BC-08). */
export type RoleId =
  | 'P01_SGL'
  | 'P02_SGM'
  | 'P03_DSG'
  | 'P04_DEPT'
  | 'P05_Support'
  | 'P06_MissionHRFinance'
  | 'P07_Admin';

/** Profil d'accès tel qu'exposé au client (aucune donnée sensible : rôle + Department seulement). */
export interface AccessProfileView {
  profileId: string;
  role: RoleId;
  /** Libellé FR affiché (ubiquitous language). */
  labelFr: string;
  /** Department de rattachement (ou null pour une portée transverse). */
  department: string | null;
}

/** Résultat serveur d'une sélection de profil. */
export interface LoginResultView {
  success: boolean;
  profile: AccessProfileView | null;
  /** Message FR lisible (succès ou motif de refus neutre). */
  message: string;
}

/**
 * Port client vers l'API BC-08. L'AppShell injecte une implémentation réelle (fetch) ;
 * les tests/prototypes peuvent injecter un double. Ne pas coder d'URL en dur ici
 * (source de vérité runtime : infrastructure-locale.md).
 */
export interface AccessApi {
  /** Liste des profils sélectionnables (validés côté serveur). Vide si le mode simulé est bloqué (prod). */
  listSelectableProfiles(): Promise<AccessProfileView[]>;
  /** Demande au serveur d'appliquer la sélection de profil. */
  selectProfile(profileId: string): Promise<LoginResultView>;
  /** Le mode simulé est-il autorisé dans cet environnement ? (garde-fou US-093). */
  isSimulatedModeEnabled(): Promise<boolean>;
}

/** Implémentation HTTP par défaut, adossée à l'API REST v1 (ADR-009). */
export function createHttpAccessApi(baseUrl: string): AccessApi {
  const url = (path: string) => `${baseUrl.replace(/\/$/, '')}${path}`;
  const asJson = async <T>(res: Response): Promise<T> => {
    if (!res.ok) {
      // 403 neutre : ne pas déduire d'information de l'erreur (non-divulgation US-003/US-038).
      throw new Error(`access_api_error_${res.status}`);
    }
    return (await res.json()) as T;
  };

  return {
    listSelectableProfiles: () =>
      fetch(url('/api/v1/access/profiles'), { credentials: 'include' }).then((r) =>
        asJson<AccessProfileView[]>(r),
      ),
    selectProfile: (profileId) =>
      fetch(url('/api/v1/access/session'), {
        method: 'POST',
        credentials: 'include',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ profileId }),
      }).then((r) => asJson<LoginResultView>(r)),
    isSimulatedModeEnabled: () =>
      fetch(url('/api/v1/access/simulated-mode'), { credentials: 'include' })
        .then((r) => asJson<{ enabled: boolean }>(r))
        .then((x) => x.enabled),
  };
}
