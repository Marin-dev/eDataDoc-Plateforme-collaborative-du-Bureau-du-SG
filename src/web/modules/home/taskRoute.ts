import type { PersonaCode } from '../../src/app/ProfileContext';
import type { DashboardTaskView } from '../requests/requestsApi';

// US-007 / US-008 — Routage d'une tâche de la file « Mes tâches » vers l'écran cible, SANS cul-de-sac.
//
// La nature de la tâche (`kind`) est calculée CÔTÉ SERVEUR (US-007) ; ce helper ne fait que traduire
// kind + identités en une route interne (hash-router) vers un écran auquel le rôle a droit. AUCUNE
// décision d'accès ici : la tâche n'a été projetée QUE si le serveur l'autorise (pas de re-décision).
// La cible reste gardée serveur (la décision de sign-off / d'engagement est revalidée à l'ouverture).

/**
 * Route interne cible d'une tâche d'accueil selon sa nature serveur. Repli sûr sur `origin` si `kind`
 * est absent (compat US-002). Jamais de cul-de-sac : chaque branche mène à un écran réel de la nav.
 */
export function taskRoute(task: DashboardTaskView, personaCode: PersonaCode): string {
  switch (task.kind) {
    case 'SignOffPending':
      // → SignOffPanel de la cible exacte (`:docId` == signOffId, cf. SignOffScreen). missionId absent
      // = repli sûr sur l'inbox « Mes approbations » (aucun lien mort).
      return task.missionId
        ? `/missions/${encodeURIComponent(task.missionId)}/documents/${encodeURIComponent(task.sourceId)}/signoff`
        : '/mes-approbations';
    case 'EngagementDecision':
      return `/invitations/${encodeURIComponent(task.sourceId)}`;
    case 'InputRequest':
      // Le contributeur (P04) ouvre le Request Centre ; le suivi (P03/P05) ouvre le tableau de suivi.
      return personaCode === 'P04' ? '/request-centre' : '/suivi-demandes';
    default:
      // Repli compat : une notification non typée mène au centre de notifications.
      return task.origin === 'Notification' ? '/notifications' : '/suivi-demandes';
  }
}
