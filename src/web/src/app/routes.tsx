import type { ReactNode } from 'react';
import { matchPath } from './router';
import { PlaceholderScreen } from './PlaceholderScreen';
import {
  AdministrationScreen,
  AssembleScreen,
  AuditScreen,
  CalendarScreen,
  ClosureScreen,
  CreateInputRequestScreen,
  CreateMissionScreen,
  DraftZoneScreen,
  HomeScreen,
  EngagementWorkspaceScreen,
  InvitationsListScreen,
  KnowledgeCentreScreen,
  MesApprobationsScreen,
  MissionScreen,
  SubmissionDetailScreen,
  NotificationsScreen,
  RegisterInvitationScreen,
  RequestCalendarScreen,
  RequestCentreScreen,
  RequestTrackingScreen,
  SearchScreen,
  SgMobileScreen,
  SignOffScreen,
} from './screens';

// Table de routage : 13 écrans du handoff-dev G2 + accueil + notifications + audit.
// 11 écrans câblent un composant réel conçu en G2 ; 4 écrans (invitation, créer-demande,
// clôture, administration) sont des placeholders honnêtes tant que leur composant n'existe pas.
export interface RouteDef {
  pattern: string;
  title: string;
  render: (params: Record<string, string>) => ReactNode;
}

export const routes: RouteDef[] = [
  { pattern: '/', title: 'Accueil', render: () => <HomeScreen /> },
  { pattern: '/calendrier', title: 'Calendrier des missions', render: () => <CalendarScreen /> },
  { pattern: '/invitations', title: 'Invitations & décisions', render: () => <InvitationsListScreen /> },
  // US-095 — Request Calendar (canal d'entrée Department). Une seule route ; l'écran gère ses vues internes
  // (liste / formulaire / détail) et ses deux faces (demandeur P04/P06, décideur P02/P05) selon le rôle.
  { pattern: '/request-calendar', title: 'Request Calendar', render: () => <RequestCalendarScreen /> },
  {
    // NB : « nouvelle » AVANT « :id » — l'ordre décide (premier match). US-011.
    pattern: '/invitations/nouvelle',
    title: 'Enregistrer une invitation',
    render: () => <RegisterInvitationScreen />,
  },
  {
    pattern: '/invitations/:id',
    title: 'Décision d’engagement & réunions',
    render: ({ id }) => <EngagementWorkspaceScreen id={id} />,
  },
  { pattern: '/missions/nouvelle', title: 'Créer une mission', render: () => <CreateMissionScreen /> },
  {
    // Récap de création à partir d'une invitation approuvée (DEC-0102). L'engagementId est transmis
    // par l'écran de décision. 3 segments : aucune collision avec '/missions/:id' (2 segments).
    pattern: '/missions/nouvelle/:engagementId',
    title: 'Créer une mission',
    render: ({ engagementId }) => <CreateMissionScreen engagementId={engagementId} />,
  },
  { pattern: '/missions/:id', title: 'Espace mission', render: ({ id }) => <MissionScreen id={id} /> },
  {
    pattern: '/missions/:id/demandes/nouvelle',
    title: 'Créer une demande d’inputs',
    render: ({ id }) => <CreateInputRequestScreen missionId={id} />,
  },
  {
    // « nouvelle » AVANT « :draftId » (même règle d'ordre) — détail d'une soumission ouvert depuis l'onglet
    // Demandes de l'espace mission. 4 segments : aucune collision avec '/missions/:id/documents/...'.
    pattern: '/missions/:id/demandes/:draftId',
    title: 'Détail de la soumission',
    render: ({ id, draftId }) => <SubmissionDetailScreen id={id} draftId={draftId} />,
  },
  {
    pattern: '/demandes/nouvelle',
    title: 'Créer une demande d’inputs',
    render: () => <CreateInputRequestScreen />,
  },
  { pattern: '/missions/:id/documents/assembler', title: 'Consolidation & assemblage', render: ({ id }) => <AssembleScreen id={id} /> },
  {
    pattern: '/missions/:id/documents/:docId/signoff',
    title: 'Sign-off & approbation',
    render: ({ id, docId }) => <SignOffScreen id={id} docId={docId} />,
  },
  {
    pattern: '/missions/:id/cloture',
    title: 'Capture des décisions & archivage',
    render: ({ id }) => <ClosureScreen id={id} />,
  },
  { pattern: '/request-centre', title: 'Request Centre', render: () => <RequestCentreScreen /> },
  {
    pattern: '/request-centre/:id',
    title: 'Espace de contribution (Draft Zone)',
    render: ({ id }) => <DraftZoneScreen draftId={id} />,
  },
  { pattern: '/suivi-demandes', title: 'Suivi des demandes', render: () => <RequestTrackingScreen /> },
  // US-055 — inbox « Mes approbations » (P02). Point d'entrée vers les sign-offs en attente de décision.
  { pattern: '/mes-approbations', title: 'Mes approbations', render: () => <MesApprobationsScreen /> },
  { pattern: '/m/missions', title: 'Consultation SG (mobile)', render: () => <SgMobileScreen /> },
  // Séparation nette (handoff-dev §C) : /recherche = BC-07 (résultats), distinct de /knowledge-centre = BC-06.
  { pattern: '/recherche', title: 'Recherche', render: () => <SearchScreen /> },
  // US-081/082 (F5) : parcours par catégories + réutilisation — écran RÉEL câblé sur BC-06 (n'est plus la recherche).
  { pattern: '/knowledge-centre', title: 'Knowledge Centre', render: () => <KnowledgeCentreScreen /> },
  { pattern: '/notifications', title: 'Centre de notifications', render: () => <NotificationsScreen /> },
  { pattern: '/audit', title: 'Journal d’audit', render: () => <AuditScreen /> },
  { pattern: '/administration', title: 'Administration des accès', render: () => <AdministrationScreen /> },
];

export interface ResolvedRoute {
  title: string;
  node: ReactNode;
}

/** Résout un chemin en écran. Retourne un écran « introuvable » (sans cul-de-sac) si aucun match. */
export function resolveRoute(path: string): ResolvedRoute {
  for (const route of routes) {
    const params = matchPath(route.pattern, path);
    if (params) return { title: route.title, node: route.render(params) };
  }
  return {
    title: 'Page introuvable',
    node: (
      <PlaceholderScreen
        title="Page introuvable"
        usRefs="—"
        note="Le lien demandé n’existe pas."
      />
    ),
  };
}
