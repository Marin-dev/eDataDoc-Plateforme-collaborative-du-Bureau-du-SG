// US-005 / US-037 — Preuve L3/UI (rendu SSR, react-dom/server) du « Centre de notifications ».
// Écran refonte UI (ADR-024) : plus aucun @fluentui à l'exécution — le rendu SSR ne dépend donc plus
// de FluentProvider. Prouve (a) le MONTAGE (titre + état Chargement / skeleton), (b) le rendu nominal
// des notifications REGROUPÉES PAR MISSION (RUX6), le compteur de non-lues, le libellé de TYPE FR +
// canonique EN (R4, DEC-0021), la distinction non-lue/lue doublée d'un libellé (R3, jamais couleur seule)
// et l'action « Marquer lu » qui reste DANS la plateforme (DEC-0015 / SEC-REQ-25 : aucun lien e-mail).
// Seul le TYPE d'événement est affiché (R-NOT-01).
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { NotificationCenter, MissionGroups } from './NotificationCenter';
import type { MissionNotificationGroupView } from './notificationsApi';

function render(node: React.ReactNode): string {
  // React échappe l'apostrophe en &#x27; : on la re-décode pour asserter sur le texte lisible.
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const groups: MissionNotificationGroupView[] = [
  {
    missionId: 'M-1',
    missionLabel: 'Sommet économique',
    unreadCount: 1,
    latestAt: '2026-07-03T12:00:00Z',
    notifications: [
      { notificationId: 'N-1', typeCode: 'InputRequestReceived', missionId: 'M-1', missionLabel: 'Sommet économique', occurredAt: '2026-07-03T12:00:00Z', createdAt: '2026-07-03T12:00:00Z', isRead: false },
      { notificationId: 'N-2', typeCode: 'ApprovalGranted', missionId: 'M-1', missionLabel: 'Sommet économique', occurredAt: '2026-07-02T09:00:00Z', createdAt: '2026-07-02T09:00:00Z', isRead: true },
    ],
  },
];

describe('US-005/037 · Centre de notifications (SSR, refonte Tailwind/DaisyUI)', () => {
  it('monte le centre (titre + état Chargement / skeleton)', () => {
    const html = render(<NotificationCenter />);
    expect(html).toContain('Centre de notifications');
    expect(html).toContain('Chargement des notifications');
  });

  it('rend les notifications regroupées par mission (RUX6) avec libellé FR + EN canonique (R4)', () => {
    const html = render(<MissionGroups groups={groups} onMarkRead={() => {}} onOpenMission={() => {}} />);
    expect(html).toContain('Sommet économique'); // en-tête de groupe = mission (RUX6)
    expect(html).toContain('Demande reçue'); // libellé FR (InputRequestReceived)
    expect(html).toContain('Approbation accordée'); // libellé FR (ApprovalGranted)
    expect(html).toContain('Input request received'); // EN canonique porté en title/aria (R4)
  });

  it('distingue non-lue / lue par un libellé, jamais couleur seule (R3), et rend le compteur de non-lues', () => {
    const html = render(<MissionGroups groups={groups} onMarkRead={() => {}} onOpenMission={() => {}} />);
    expect(html).toContain('non lue'); // marqueur textuel « — non lue » (aria) + « 1 non lue » (compteur)
    expect(html).toContain('Nouveau'); // badge textuel sur la non-lue (pas seulement une couleur)
  });

  it('rend « Marquer lu » sur la non-lue uniquement — action DANS la plateforme (US-037, DEC-0015)', () => {
    const html = render(<MissionGroups groups={groups} onMarkRead={() => {}} onOpenMission={() => {}} />);
    // Une seule action « Marquer lu » (N-1 non lue), aucune sur N-2 (lue) : bouton rendu 1 fois exactement.
    expect(html.match(/>Marquer lu</g)?.length ?? 0).toBe(1);
    // Aucune affordance e-mail / externe (DEC-0015 / SEC-REQ-25 : tout reste dans la plateforme).
    expect(html).not.toContain('mailto:');
    expect(html).not.toContain('e-mail');
  });
});
