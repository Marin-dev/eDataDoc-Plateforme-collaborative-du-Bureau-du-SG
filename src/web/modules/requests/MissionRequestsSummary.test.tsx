// US-021 (R-AUDIT-09) — Preuve L3/UI (SSR) du widget « Suivi des demandes » de l'onglet Aperçu de
// l'espace mission : bandeau Reçues/En attente/En retard + prochaines échéances TRIÉES par échéance
// croissante. Les statuts/libellés viennent du design-system (draftStatusLabel), jamais recalculés.
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { MissionRequestsBreakdown, MissionRequestsSummary } from './MissionRequestsSummary';
import type { RequestLineView, RequestsApi } from './requestsApi';

function render(node: React.ReactNode): string {
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const lines: RequestLineView[] = [
  { requestId: 'R1', draftId: 'D-late', title: 'Note Finance', deliverable: 'Synthèse Finance', departmentCode: 'Finance', status: 'Overdue', sendBy: '2026-07-01T09:00:00Z', classification: 'PublicInternal', missionId: 'MIS-1' },
  { requestId: 'R1', draftId: 'D-soon', title: 'Note RH', deliverable: 'Synthèse RH', departmentCode: 'HR', status: 'Pending', sendBy: '2026-07-20T09:00:00Z', classification: 'PublicInternal', missionId: 'MIS-1' },
  { requestId: 'R2', draftId: 'D-done', title: 'Note Protocole', deliverable: 'Synthèse Protocole', departmentCode: 'Protocol', status: 'Submitted', sendBy: '2026-07-10T09:00:00Z', classification: 'PublicInternal', missionId: 'MIS-1' },
];

describe('US-021 · Suivi des demandes dans l’Aperçu (SSR)', () => {
  it('rend le bandeau breakdown Reçues / En attente / En retard', () => {
    const html = render(<MissionRequestsBreakdown lines={lines} />);
    expect(html).toContain('Reçues');
    expect(html).toContain('En attente');
    expect(html).toContain('En retard');
    // Désambiguïsation BC-02/BC-03 : le bandeau décompte les CONTRIBUTIONS attendues par Direction.
    expect(html).toContain('Contributions attendues par Direction pour la mission');
    expect(html).toContain('contributions attendues par Direction');
    expect(html).toContain("Une demande d'inputs peut viser plusieurs Directions");
    // Prochaines échéances triées (croissant) : l'échéance en retard (01/07) précède la suivante (20/07).
    const idxLate = html.indexOf('Synthèse Finance');
    const idxSoon = html.indexOf('Synthèse RH');
    expect(idxLate).toBeGreaterThan(-1);
    expect(idxSoon).toBeGreaterThan(-1);
    expect(idxLate).toBeLessThan(idxSoon);
    // Le Draft déjà soumis n'est pas une « prochaine échéance » (seuls Pending/Overdue).
    expect(html).not.toContain('Synthèse Protocole');
    // Libellé de statut du design-system (jamais recalculé) : « En retard ».
    expect(html).toContain('title="Overdue"');
  });

  it('état Vide : aucune demande rattachée → message clair (pas de cul-de-sac)', () => {
    const html = render(<MissionRequestsBreakdown lines={[]} isEmpty />);
    expect(html).toContain("Aucune demande d'inputs rattachée à cette mission");
  });

  it('monte le widget (état Chargement / skeleton) sans dépendre du back', () => {
    const api: Pick<RequestsApi, 'track'> = { track: () => Promise.resolve({ kind: 'ok', value: [] }) };
    const html = render(<MissionRequestsSummary api={api} missionId="MIS-1" />);
    expect(html).toContain('Suivi des demandes');
    expect(html).toContain('Chargement du suivi des demandes');
  });
});
