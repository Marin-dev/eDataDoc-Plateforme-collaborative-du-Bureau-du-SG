import { describe, expect, it } from 'vitest';
import { taskRoute } from './taskRoute';
import type { DashboardTaskView } from '../requests/requestsApi';

// US-007 — Preuve L2 (unité) du routage « zéro cul-de-sac » de la file « Mes tâches » : chaque nature de
// tâche (calculée serveur) mène à l'écran cible attendu, cohérent avec la table de routes (routes.tsx) et
// la table d'accès (US-008). Le clic ne mène jamais à un refus ni à un lien mort.

function task(partial: Partial<DashboardTaskView>): DashboardTaskView {
  return {
    sourceId: 'SRC-1',
    title: 'x',
    origin: 'Notification',
    overdue: false,
    classification: 'PublicInternal',
    ...partial,
  };
}

describe('taskRoute — routage de la file « Mes tâches » (US-007)', () => {
  it('SignOffPending avec missionId → SignOffPanel de la cible exacte (:docId == signOffId)', () => {
    const route = taskRoute(
      task({ kind: 'SignOffPending', sourceId: 'SGN-42', missionId: 'MIS-DEMO-01' }),
      'P02',
    );
    expect(route).toBe('/missions/MIS-DEMO-01/documents/SGN-42/signoff');
  });

  it('SignOffPending sans missionId → repli sûr sur l’inbox « Mes approbations » (aucun lien mort)', () => {
    expect(taskRoute(task({ kind: 'SignOffPending', missionId: undefined }), 'P02')).toBe('/mes-approbations');
  });

  it('EngagementDecision → écran de décision de l’invitation', () => {
    expect(taskRoute(task({ kind: 'EngagementDecision', sourceId: 'ENG-7' }), 'P02')).toBe('/invitations/ENG-7');
  });

  it('InputRequest → suivi des demandes pour le suivi (P03/P05)', () => {
    expect(taskRoute(task({ kind: 'InputRequest', origin: 'InputRequest' }), 'P03')).toBe('/suivi-demandes');
  });

  it('InputRequest → Request Centre pour le contributeur (P04)', () => {
    expect(taskRoute(task({ kind: 'InputRequest', origin: 'InputRequest' }), 'P04')).toBe('/request-centre');
  });

  it('kind absent (compat US-002) → repli sur origin : notification → centre de notifications', () => {
    expect(taskRoute(task({ kind: undefined, origin: 'Notification' }), 'P05')).toBe('/notifications');
  });

  it('identités spéciales → échappées dans l’URL', () => {
    const route = taskRoute(task({ kind: 'SignOffPending', sourceId: 'a/b', missionId: 'm i' }), 'P02');
    expect(route).toBe('/missions/m%20i/documents/a%2Fb/signoff');
  });
});
