import { useEffect, useState } from 'react';
import { adminApi, calendarApi, documentsApi, engagementApi, knowledgeApi, knowledgeCentreApi, missionApi, requestsApi } from './apis';
import { navigate } from './router';
import { isAdminRole, isContributorRole, isDataDocRole, isDeciderRole, isSupportRole, useProfile } from './ProfileContext';
import type { CalendarWindow } from '../../modules/planning/calendarApi';
import { MissionsCalendar } from '../../modules/planning/MissionsCalendar';
import { RegisterInvitation } from '../../modules/planning/RegisterInvitation';
import { EngagementWorkspace } from '../../modules/planning/EngagementWorkspace';
import { InvitationsList } from '../../modules/planning/InvitationsList';
import { CreateMissionWorkspace } from '../../modules/mission/CreateMissionWorkspace';
import { MissionWorkspaceScreen } from '../../modules/mission/MissionWorkspace';
import { MissionRequestsSummary } from '../../modules/requests/MissionRequestsSummary';
import { SgMobileConsultation } from '../../modules/mission/SgMobileConsultation';
import { ConsolidationAssembly } from '../../modules/documents/ConsolidationAssembly';
import { SignOffPanel } from '../../modules/signoff/SignOffPanel';
import { RequestCentre } from '../../modules/requests/RequestCentre';
import { HomeDashboard } from '../../modules/home/HomeDashboard';
import { homeRoleContent } from '../../modules/home/homeContent';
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
      // US-021 (R-AUDIT-09) : widget de suivi des demandes dans l'Aperçu (read model BC-03 filtré par
      // mission). Découple BC-02 de BC-03 : le wrapper d'écran compose le widget du module Requests.
      requestsSummary={<MissionRequestsSummary api={requestsApi} missionId={id} />}
    />
  );
}

export function AssembleScreen({ id }: { id: string }) {
  return (
    <ConsolidationAssembly
      api={documentsApi}
      missionId={id}
      onGoToRequests={() => navigate('/suivi-demandes')}
      onSubmittedForSignOff={(finalDocId) =>
        navigate(`/missions/${encodeURIComponent(id)}/documents/${encodeURIComponent(finalDocId)}/signoff`)
      }
    />
  );
}

export function SignOffScreen({ id, docId }: { id: string; docId: string }) {
  return <SignOffPanel signOffId={docId} onExit={() => navigate(`/missions/${encodeURIComponent(id)}`)} />;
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
      content={homeRoleContent(persona.code)}
      onNavigate={(path) => navigate(path)}
      onOpenTask={(task) => navigate(task.origin === 'Notification' ? '/notifications' : '/suivi-demandes')}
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
  return (
    <SearchKnowledgeCentre
      onExit={() => navigate('/')}
      onOpenResult={(r) => {
        const missionId = r.kind === 'Mission' ? r.entryId : r.missionRef;
        if (missionId) navigate(`/missions/${encodeURIComponent(missionId)}`);
        else navigate('/recherche');
      }}
    />
  );
}

// US-081 (parcours) + US-082 (réutilisation) — Knowledge Centre (BC-06). La réutilisation est réservée P03
// (R5) ; le serveur reste l'autorité. Le parcours est ouvert à tous, filtré par droits CÔTÉ SERVEUR (R-SRC-02).
export function KnowledgeCentreScreen() {
  const { persona } = useProfile();
  return (
    <KnowledgeCentreBrowser
      api={knowledgeCentreApi}
      canReuse={persona.code === 'P03'}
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
