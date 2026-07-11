// US-008 / ADR-031 / ADR-032 — MIROIR front de la table d'accès rôle → route.
//
// SOURCE DE VÉRITÉ = le serveur (`RouteAccessMap.Default(AuthorizationMatrix)`, module Access BC-08).
// Ce fichier est une PROJECTION cliente de cette table, VERROUILLÉE contre les sources C# par
// `routeAccess.concordance.test.ts` (dérive front⇄serveur = échec de test). Il ne DÉCIDE aucun droit :
// il détermine seulement quelles rubriques de navigation / raccourcis / CTA sont RENDUS (masqués, pas
// grisés — R-ACC-06 / R5). La garde serveur reste l'autorité : un accès direct à une route masquée est
// refusé côté API (403 neutre, journalisé) — le masquage UI n'est jamais journalisé (US-008 §Sécurité).

import type { PersonaCode } from './ProfileContext';

const ALL: readonly PersonaCode[] = ['P01', 'P02', 'P03', 'P04', 'P05', 'P06', 'P07'];

// Table faisant autorité (contrats-techniques-partages §1.3). Chaque route PROTÉGÉE mappe l'ensemble des
// profils qui la voient. Les routes non listées ici (routes profondes, ex. « /missions/:id ») sont
// autorisées par défaut côté UI — leur vraie protection est la garde serveur de l'API qu'elles appellent.
export const ROUTE_ACCESS: Readonly<Record<string, readonly PersonaCode[]>> = {
  '/': ALL,
  '/calendrier': ALL, // ViewCalendarPublic (tous)
  '/recherche': ALL, // Search (tous)
  '/invitations': ['P02', 'P03', 'P05'], // anyOf(DecideEngagement, RegisterInvitation, ManageMeetings)
  '/request-calendar': ['P02', 'P04', 'P05', 'P06'], // US-095 — Submit (P04/P06) ∪ Decide (P02/P05)
  '/request-centre': ['P04'], // SubmitContribution (P04 uniquement — corrige le défaut « exposé à tous »)
  '/suivi-demandes': ['P03', 'P05'], // anyOf(CreateInputRequest, CancelRequest, ReturnForRevision) — DataDoc
  '/knowledge-centre': ['P03', 'P05'], // roles{P03,P05} (dette §1.5)
  '/mes-approbations': ['P02'], // US-055 — inbox « Mes approbations » : roles{P02} (approbateur SGM ; dette §1.5)
  '/m/missions': ['P01', 'P02', 'P03', 'P05', 'P06'], // ReadDocument
  '/audit': ['P07'], // roles{P07} (dette §1.5, aligné HostAuditReadAuthorization)
  '/administration': ['P07'], // AdministerAccess
  '/notifications': ALL, // cloche transverse (topbar) — accessible à tout profil authentifié
};

/**
 * Vrai si la route est ouverte au rôle courant. Une route NON déclarée (route profonde) est autorisée
 * ici : sa protection réelle est la garde serveur de l'API sous-jacente (défense en profondeur).
 */
export function isRouteAllowed(code: PersonaCode, routeKey: string): boolean {
  const rule = ROUTE_ACCESS[routeKey];
  return rule === undefined || rule.includes(code);
}

/** Liste des routeKeys déclarés visibles pour le rôle (miroir de `RouteAccessMap.AllowedRoutes`). */
export function allowedRoutes(code: PersonaCode): string[] {
  return Object.keys(ROUTE_ACCESS).filter((routeKey) => ROUTE_ACCESS[routeKey].includes(code));
}
