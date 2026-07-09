import { useEffect, useState } from 'react';
import { adminApi, calendarApi, documentsApi, engagementApi, knowledgeApi, knowledgeCentreApi, missionApi, missionMeetingsApi, participationApi, requestsApi } from './apis';
import { navigate } from './router';
import { takePendingSearchTerm } from './searchHandoff';
import { isAdminRole, isContributorRole, isDataDocRole, isDeciderRole, isSupportRole, useProfile } from './ProfileContext';
import { isRouteAllowed } from './routeAccess';
import { taskRoute } from '../../modules/home/taskRoute';
import type { CalendarWindow } from '../../modules/planning/calendarApi';
import { MissionsCalendar } from '../../modules/planning/MissionsCalendar';
import { RegisterInvitation } from '../../modules/planning/RegisterInvitation';
import { EngagementWorkspace } from '../../modules/planning/EngagementWorkspace';
import { RequestCalendarDepartment } from '../../modules/planning/RequestCalendarDepartment';
import { InvitationsList } from '../../modules/planning/InvitationsList';
import { CreateMissionWorkspace } from '../../modules/mission/CreateMissionWorkspace';
import { MissionWorkspaceScreen } from '../../modules/mission/MissionWorkspace';
import { MissionRequestsSummary } from '../../modules/requests/MissionRequestsSummary';
import { MissionRequestsPanel } from '../../modules/requests/MissionRequestsPanel';
import { SubmissionDetail } from '../../modules/requests/SubmissionDetail';
import { MissionMeetingsPanel } from '../../modules/planning/MissionMeetingsPanel';
import { SgMobileConsultation } from '../../modules/mission/SgMobileConsultation';
import { ConsolidationAssembly } from '../../modules/documents/ConsolidationAssembly';
import { SignOffPanel } from '../../modules/signoff/SignOffPanel';
import { MesApprobations } from '../../modules/signoff/MesApprobations';
import { RequestCentre } from '../../modules/requests/RequestCentre';
import { HomeDashboard } from '../../modules/home/HomeDashboard';
import { homeRoleContentForPersona } from '../../modules/home/homeContent';
import { CreateInputRequest } from '../../modules/requests/CreateInputRequest';
import { DraftZone } from '../../modules/requests/DraftZone';
import { RequestTrackingDashboard } from '../../modules/requests/RequestTrackingDashboard';
import { SearchKnowledgeCentre } from '../../modules/search/SearchKnowledgeCentre';
import { NotificationCenter } from '../../modules/notifications/NotificationCenter';
import { AuditTrail } from '../../modules/audit/AuditTrail';
import { MissionClosureWorkspace } from '../../modules/knowledge/MissionClosureWorkspace';
import { KnowledgeCentreBrowser } from '../../modules/knowledge/KnowledgeCentreBrowser';
import { AdministrationWorkspace } from '../../modules/admin/AdministrationWorkspace';

// Wrappers d'écran fins : ils injectent l'API et traduisent les callbacks de navigation
// (onXxx) en changements de route. Aucune logique métier ajoutée — les composants G2 restent
// la source de vérité de comportement (états Chargement/Vide/Erreur, Fluent 2, Gherkin).

/** Fenêtre calendrier autour du mois courant (30 j en arrière → 90 j en avant). */
function defaultWindow(offsetMonths = 0): CalendarWindow {
  const now = new Date();
  const from = new Date(now.getFullYear(), now.getMonth() + offsetMonths - 1, 1);
  const to = new Date(now.getFullYear(), now.getMonth() + offsetMonths + 3, 0);
  return { from: from.toISOString(), to: to.toISOString() };
}

export function CalendarScreen() {
  const [offset, setOffset] = useState(0);
  return (
    <MissionsCalendar
      api={calendarApi}
      // Drill-down « mission-chapeau » (ADR-035) : au dépliage d'une ligne mission, charge ses réunions
      // enfants via le détail engagement EXISTANT (visibilité déjà appliquée serveur, 404 neutre hors périmètre).
      engagementApi={engagementApi}
      window={defaultWindow(offset)}
      onChangePeriod={() => setOffset((o) => o + 3)}
      onCreateMission={() => navigate('/missions/nouvelle')}
      // Correctif T-046 (dead-end « Mission indisponible ») — patron « ligne = lien » : la ligne ouvre
      // l'espace mission (US-021) par son MissionId CANONIQUE quand une mission est provisionnée et lisible
      // (projection serveur cloisonnée), sinon route vers l'espace engagement (US-012) — jamais un cul-de-sac
      // (R2). Le serveur reste l'autorité (il n'expose le missionId qu'aux profils habilités à lire la mission).
      onOpenRow={(item) =>
        item.missionId
          ? navigate(`/missions/${encodeURIComponent(item.missionId)}`)
          : navigate(`/invitations/${encodeURIComponent(item.engagementId)}`)
      }
    />
  );
}

// BC-01 — Landing « Invitations & décisions » : liste (états Chargement/Vide/Erreur) + entrées US-011/012.
export function InvitationsListScreen() {
  const { persona } = useProfile();
  return (
    <InvitationsList
      api={engagementApi}
      canRegister={isSupportRole(persona.code)}
      onOpen={(engagementId) => navigate(`/invitations/${encodeURIComponent(engagementId)}`)}
      onRegister={() => navigate('/invitations/nouvelle')}
    />
  );
}

// US-095 / ADR-036 — Request Calendar (surface entrante Department-facing). Deux faces selon le rôle
// (résolu serveur) : P04/P06 soumettent (Face A) ; P02/P05 décident (Face B). Les props ne font que RENDRE ;
// la garde serveur (matrice BC-08 + cloisonnement Direction R-PRQ-04) reste l'autorité.
export function RequestCalendarScreen() {
  const { persona } = useProfile();
  const canSubmit = persona.code === 'P04' || persona.code === 'P06';
  const canDecide = persona.code === 'P02' || persona.code === 'P05';
  return <RequestCalendarDepartment api={participationApi} canSubmit={canSubmit} canDecide={canDecide} />;
}

// US-011 — Enregistrer une invitation. Rôle Support/Coordinator (P05) requis (R5, garde serveur en plus).
export function RegisterInvitationScreen() {
  const { persona } = useProfile();
  return (
    <RegisterInvitation
      api={engagementApi}
      canRegister={isSupportRole(persona.code)}
      onRegistered={(engagementId) => navigate(`/invitations/${encodeURIComponent(engagementId)}`)}
      onExit={() => navigate('/invitations')}
    />
  );
}

// US-012 (décision) + US-023 (réunions) — Décision d'engagement & gestion des réunions.
// canDecide = décideur habilité (P02) ; canManageMeetings = DataDoc (P03/P05). Gardes serveur en plus.
export function EngagementWorkspaceScreen({ id }: { id: string }) {
  const { persona } = useProfile();
  return (
    <EngagementWorkspace
      api={engagementApi}
      engagementId={id}
      canDecide={isDeciderRole(persona.code)}
      canManageMeetings={isDataDocRole(persona.code)}
      // Transmet l'engagementId approuvé au récap de création (DEC-0102) — auparavant non transmis.
      onCreateMission={(engagementId) => navigate(`/missions/nouvelle/${encodeURIComponent(engagementId)}`)}
      // B.3 — si une mission existe déjà pour cet engagement, l'écran propose « Ouvrir l'espace mission »
      // (vers la mission existante) au lieu de « Créer une mission » : plus de 2e mission possible.
      onOpenMission={(missionId) => navigate(`/missions/${encodeURIComponent(missionId)}`)}
      onExit={() => navigate('/invitations')}
    />
  );
}

// US-020 (DEC-0102) — Récap en lecture des données héritées de l'invitation approuvée. L'engagementId
// vient de l'écran de décision ; s'il est absent, l'écran guide vers les invitations (pas de cul-de-sac).
export function CreateMissionScreen({ engagementId }: { engagementId?: string }) {
  return (
    <CreateMissionWorkspace
      api={missionApi}
      engagementApi={engagementApi}
      engagementId={engagementId}
      onCreated={(missionId) => navigate(`/missions/${encodeURIComponent(missionId)}`)}
      onExit={() => navigate(engagementId ? `/invitations/${encodeURIComponent(engagementId)}` : '/calendrier')}
      onGoToInvitations={() => navigate('/invitations')}
    />
  );
}

export function MissionScreen({ id }: { id: string }) {
  const { persona } = useProfile();
  // B.2 — le suivi COMPLET (/suivi-demandes) n'est ouvrable QUE par les profils qui y ont accès (P03/P05).
  // Sans ce gating, un profil sans accès (P01/P02/P06) cliquant « Ouvrir le suivi » était silencieusement
  // renvoyé à l'accueil (App.tsx rebondit sur une route non autorisée). On MASQUE le CTA (R5) hors accès.
  const canOpenFullTracking = isRouteAllowed(persona.code, '/suivi-demandes');
  return (
    <MissionWorkspaceScreen
      api={missionApi}
      documentsApi={documentsApi}
      missionId={id}
      // R5 — pilotage (créer demande / faire évoluer / assembler) réservé DataDoc (P03/P05) ; serveur revalide.
      canPilot={isDataDocRole(persona.code)}
      onCreateRequest={() => navigate(`/missions/${encodeURIComponent(id)}/demandes/nouvelle`)}
      onOpenAssembly={() => navigate(`/missions/${encodeURIComponent(id)}/documents/assembler`)}
      // R-G6-RUNBOOK-01 — point d'entrée vers l'écran de clôture (US-070..073). Le CTA n'est rendu
      // par MissionWorkspace qu'aux états Executed/OutcomesCaptured et pour un pilote (P03/P05).
      onOpenClosure={() => navigate(`/missions/${encodeURIComponent(id)}/cloture`)}
      onExit={() => navigate('/calendrier')}
      // UR1/W4 : chemin d'action depuis l'onglet Demandes vers le suivi complet (conservé comme sortie).
      // B.2 : rendu SEULEMENT si la route est atteignable pour ce profil (sinon plus de rebond accueil).
      onOpenRequests={canOpenFullTracking ? () => navigate('/suivi-demandes') : undefined}
      // ADR-037 : lien de CONSULTATION de l'invitation liée (lecture) ; la GESTION des réunions est dans l'onglet.
      onOpenEngagement={(engagementId) => navigate(`/invitations/${encodeURIComponent(engagementId)}`)}
      // US-021 (R-AUDIT-09) : widget de suivi des demandes dans l'Aperçu (read model BC-03 filtré par
      // mission). Découple BC-02 de BC-03 : le wrapper d'écran compose le widget du module Requests.
      requestsSummary={<MissionRequestsSummary api={requestsApi} missionId={id} />}
      // UR1/W4 : LISTE PILOTABLE des demandes de la mission (Ouvrir/Relancer/Renvoyer/Annuler in situ) —
      // embarquée dans l'onglet Demandes. Le serveur borne au périmètre autorisé + à la mission.
      requestsPanel={
        <MissionRequestsPanel
          api={requestsApi}
          missionId={id}
          canManage={isDataDocRole(persona.code)}
          // « Ouvrir » → DÉTAIL de la soumission DANS le contexte mission (route profonde autorisée aux
          // pilotes). Corrige le rebond accueil : l'ancienne cible `/request-centre/:id` (Draft Zone P04)
          // renvoyait le DataDoc à l'accueil via la garde de route. Zéro cul-de-sac, serveur = autorité.
          onOpen={(row) => navigate(`/missions/${encodeURIComponent(id)}/demandes/${encodeURIComponent(row.draftId)}`)}
          // B.2 : « Ouvrir le suivi complet » masqué (R5) pour un profil sans accès à /suivi-demandes
          // (évite le rebond accueil silencieux). La liste in-situ reste, elle, toujours disponible.
          onOpenFullTracking={canOpenFullTracking ? () => navigate('/suivi-demandes') : undefined}
        />
      }
      // ADR-037 (T-MTG-01) : SURFACE DE GESTION des réunions de la mission (lister + ajouter/éditer/supprimer),
      // câblée au vrai back (mission-meetings). Écriture réservée DataDoc (P03/P05) ; le serveur revalide.
      renderMeetingsPanel={(missionId) => (
        <MissionMeetingsPanel
          api={missionMeetingsApi}
          missionId={missionId}
          canManage={isDataDocRole(persona.code)}
        />
      )}
    />
  );
}

// BC-03 — DÉTAIL d'une soumission (demande d'inputs) dans le contexte mission (onglet Demandes → « Ouvrir »).
// Route profonde `/missions/:id/demandes/:draftId` : non déclarée dans routeAccess → autorisée côté UI aux
// profils pilotes (la garde serveur des API sous-jacentes reste l'autorité). L'aperçu détaillé + le lien
// fichier (US-046) ne sont lus que pour le profil de révision (P03) ; l'en-tête reste visible pour P05.
export function SubmissionDetailScreen({ id, draftId }: { id: string; draftId: string }) {
  const { persona } = useProfile();
  return (
    <SubmissionDetail
      api={requestsApi}
      missionId={id}
      draftId={draftId}
      // La file de révision (aperçu + lien fichier) est servie au décideur DataDoc P03 (403 neutre sinon).
      canReadContribution={persona.code === 'P03'}
      onBack={() => navigate(`/missions/${encodeURIComponent(id)}`)}
    />
  );
}

export function AssembleScreen({ id }: { id: string }) {
  return (
    <ConsolidationAssembly
      api={documentsApi}
      missionId={id}
      requestsApi={requestsApi}
      onGoToRequests={() => navigate('/suivi-demandes')}
      onSubmittedForSignOff={(finalDocId) =>
        navigate(`/missions/${encodeURIComponent(id)}/documents/${encodeURIComponent(finalDocId)}/signoff`)
      }
    />
  );
}

export function SignOffScreen({ id, docId }: { id: string; docId: string }) {
  // US-045 (ADR-030) : documentsApi injecté → le panneau rend l'aperçu STRUCTURÉ de la version figée (P02
  // relit le contenu consolidé avant de décider). La garde de lecture reste serveur (BC-04).
  return (
    <SignOffPanel
      signOffId={docId}
      documentsApi={documentsApi}
      onExit={() => navigate(`/missions/${encodeURIComponent(id)}`)}
    />
  );
}

// US-055 — Inbox « Mes approbations » (P02). Chaque item route vers le SignOffPanel de la cible par son
// signOffId (le paramètre `:docId` de la route sign-off EST le signOffId — cf. SignOffScreen). L'entrée de
// nav n'est de toute façon rendue que pour l'approbateur (routeAccess) ; le serveur reste l'autorité (la
// liste est calculée serveur, et la décision est revalidée à l'ouverture du panneau). Zéro cul-de-sac.
export function MesApprobationsScreen() {
  return (
    <MesApprobations
      onOpen={(item) =>
        navigate(
          `/missions/${encodeURIComponent(item.missionId)}/documents/${encodeURIComponent(item.signOffId)}/signoff`,
        )
      }
      onExit={() => navigate('/')}
    />
  );
}

export function SgMobileScreen() {
  return <SgMobileConsultation api={missionApi} />;
}

export function RequestCentreScreen() {
  return (
    <RequestCentre
      api={requestsApi}
      onOpenDraft={(draftId) => navigate(`/request-centre/${encodeURIComponent(draftId)}`)}
      onExit={() => navigate('/')}
    />
  );
}

// #1 accueil-role (US-002) — Accueil ROLE-AWARE (remplace l'ancien DashboardScreen à plat). Le rôle
// vient de ProfileContext (résolu serveur) et pilote UNIQUEMENT la présentation (salutation, CTA,
// onboarding, raccourcis) ; le contenu « Mes tâches » reste filtré CÔTÉ SERVEUR (R-ACC-06). P01 (SG)
// est redirigé vers la consultation mobile dédiée (/m/missions) — cf. accueil-role.md §Rôle.
export function HomeScreen() {
  const { persona } = useProfile();
  useEffect(() => {
    if (persona.code === 'P01') navigate('/m/missions');
  }, [persona.code]);
  return (
    <HomeDashboard
      api={requestsApi}
      roleLabel={persona.label}
      content={homeRoleContentForPersona(persona.code)}
      onNavigate={(path) => navigate(path)}
      onOpenTask={(task) => navigate(taskRoute(task, persona.code))}
    />
  );
}

// US-030 — Créer une demande d'inputs. Rôle DataDoc (P03/P05) requis (R5, garde serveur en plus).
export function CreateInputRequestScreen({ missionId }: { missionId?: string }) {
  const { persona } = useProfile();
  return (
    <CreateInputRequest
      api={requestsApi}
      canCreate={isDataDocRole(persona.code)}
      missionId={missionId}
      onCreated={() => navigate('/suivi-demandes')}
      onExit={() => navigate(missionId ? `/missions/${encodeURIComponent(missionId)}` : '/suivi-demandes')}
    />
  );
}

// US-032 / US-033 — Draft Zone du contributeur Department (P04).
export function DraftZoneScreen({ draftId }: { draftId: string }) {
  const { persona } = useProfile();
  return (
    <DraftZone
      api={requestsApi}
      draftId={draftId}
      canContribute={isContributorRole(persona.code)}
      onBack={() => navigate('/request-centre')}
    />
  );
}

// US-036 (+ US-034 / US-035) — Suivi des demandes, actions de cycle de vie DataDoc (P03/P05).
// P03 crée / P05 relance (handoff-dev §C) : `canManage` (P03/P05) autorise relancer/renvoyer/annuler ;
// `canCreate` (P03 seul) conditionne le CTA « Créer une demande » — masqué, pas grisé, pour P05 (R5).
export function RequestTrackingScreen() {
  const { persona } = useProfile();
  return (
    <RequestTrackingDashboard
      api={requestsApi}
      canManage={isDataDocRole(persona.code)}
      canCreate={persona.code === 'P03'}
      onCreateRequest={() => navigate('/demandes/nouvelle')}
      // US-036 : « Ouvrir » vers le détail de la demande — l'espace mission qui la porte (contexte complet),
      // à défaut la Draft Zone du draft. Navigation DANS la plateforme, zéro cul-de-sac.
      onOpen={(row) =>
        navigate(
          row.missionId
            ? `/missions/${encodeURIComponent(row.missionId)}`
            : `/request-centre/${encodeURIComponent(row.draftId)}`,
        )
      }
      onExit={() => navigate('/')}
    />
  );
}

// US-070/071/072/073 — Clôture & Archivage (BC-06). Droits d'action dérivés du rôle (R5) ; le serveur
// reste l'autorité. capture: P03/P05 ; enrichir: P03 ; publier/dépublier: P07 ; archiver: P03/P07.
export function ClosureScreen({ id }: { id: string }) {
  const { persona } = useProfile();
  const code = persona.code;
  return (
    <MissionClosureWorkspace
      api={knowledgeApi}
      missionId={id}
      capabilities={{
        canCapture: code === 'P03' || code === 'P05',
        canEnrich: code === 'P03',
        canPublish: code === 'P07',
        canArchive: code === 'P03' || code === 'P07',
      }}
      onBack={() => navigate(`/missions/${encodeURIComponent(id)}`)}
    />
  );
}

export function SearchScreen() {
  // Ouverture in-app d'un résultat (jamais de sortie de données) : on route vers la mission liée
  // — soit le résultat EST une mission (entryId), soit il référence une mission (missionRef).
  // IM1 : consomme UNE fois le terme saisi dans la TopBar (relais mémoire) pour pré-lancer la recherche.
  const { persona } = useProfile();
  const [initialTerm] = useState(() => takePendingSearchTerm());
  // IM6 : les affordances « Knowledge Centre » ne sont proposées qu'aux rôles qui y ont accès (miroir de
  // l'autorité serveur — routeAccess). Évite le rebond silencieux vers une route interdite (redirigée).
  const canBrowseKnowledgeCentre = isRouteAllowed(persona.code, '/knowledge-centre');
  return (
    <SearchKnowledgeCentre
      initialTerm={initialTerm}
      canBrowseKnowledgeCentre={canBrowseKnowledgeCentre}
      onExit={() => navigate('/')}
      onOpenResult={(r) => {
        const missionId = r.kind === 'Mission' ? r.entryId : r.missionRef;
        if (missionId) navigate(`/missions/${encodeURIComponent(missionId)}`);
        else navigate('/recherche');
      }}
    />
  );
}

// US-081 (parcours) + US-082 (réutilisation) + O4 (DataDoc Wall + Annuaires) — Knowledge Centre (BC-06).
// Sous-onglets : Parcourir · DataDoc Wall · Annuaires (sobriété R6, pas de nouvelle nav). Droits d'écriture
// dérivés du rôle (R5) ; le serveur reste l'autorité : réutilisation P03, publication d'annonce P03/P07,
// gestion des annuaires P05/P07. Lecture filtrée par droits CÔTÉ SERVEUR (R-ACC-04 / R-SRC-02).
export function KnowledgeCentreScreen() {
  const { persona } = useProfile();
  const code = persona.code;
  return (
    <KnowledgeCentreBrowser
      api={knowledgeCentreApi}
      canReuse={code === 'P03'}
      canPublishWall={code === 'P03' || code === 'P07'}
      canManageDirectory={code === 'P05' || code === 'P07'}
      onExitToSearch={() => navigate('/recherche')}
      onOpenMission={(missionId) => navigate(`/missions/${encodeURIComponent(missionId)}`)}
    />
  );
}

export function NotificationsScreen() {
  return (
    <NotificationCenter
      onExit={() => navigate('/')}
      onOpenMission={(missionId) => navigate(`/missions/${encodeURIComponent(missionId)}`)}
    />
  );
}

export function AuditScreen() {
  return <AuditTrail onExit={() => navigate('/')} />;
}

// US-090/091/092/093 — Administration des accès (BC-08 + config Sign-off BC-05). Écran RÉSERVÉ P07
// (R-ACC-06) : `isAdmin` conditionne le RENDU (permission refusée sinon) ; le serveur reste l'autorité
// (chaque API renvoie 403 neutre à un non-P07). L'item de nav n'est de toute façon pas rendu ailleurs.
export function AdministrationScreen() {
  const { persona } = useProfile();
  return (
    <AdministrationWorkspace
      api={adminApi}
      isAdmin={isAdminRole(persona.code)}
      onExit={() => navigate('/')}
      onOpenAudit={() => navigate('/audit')}
    />
  );
}
