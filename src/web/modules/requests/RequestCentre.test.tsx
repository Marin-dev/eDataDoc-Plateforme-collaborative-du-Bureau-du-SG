// US-031 — Preuve L3/UI (rendu SSR, react-dom/server) du « Request Centre » côté Department.
// Aucune nouvelle dépendance (react-dom déjà approuvé). Prouve (a) le MONTAGE (état Chargement) et
// (b) le rendu nominal de la liste des demandes reçues, « En retard » doublé d'un libellé + icône
// (R3), marqueur de confidentialité (R5), et l'action « Contribuer » (ouverture de la Draft Zone
// DANS la plateforme). Le cloisonnement Department est appliqué serveur (R-INP-06).
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { RequestCentre, RequestList, filterRequestsByStatus, requestStatusesPresent } from './RequestCentre';
import type { RequestLineView } from './requestsApi';
import { makeRequestsApi } from './_fakes';

// Refonte UI (ADR-024) : plus aucun @fluentui à l'exécution — le rendu SSR ne dépend plus d'un provider.
function render(node: React.ReactNode): string {
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const rows: RequestLineView[] = [
  { requestId: 'R1', draftId: 'D1', title: 'Note de synthèse Finance', deliverable: 'Note', departmentCode: 'Finance', status: 'Overdue', sendBy: '2026-06-01T00:00:00Z', classification: 'Confidential' },
  { requestId: 'R2', draftId: 'D2', title: 'Contribution RH', deliverable: 'Fiche', departmentCode: 'HR', status: 'Pending', sendBy: '2026-08-01T00:00:00Z', classification: 'PublicInternal' },
];

describe('US-031 · Request Centre (SSR)', () => {
  it('monte le centre des demandes (titre + état Chargement)', () => {
    const html = render(<RequestCentre api={makeRequestsApi()} />);
    expect(html).toContain('Mes demandes');
    expect(html).toContain('Chargement de mes demandes');
  });

  it('rend les demandes reçues : « En retard » + confidentialité doublés d’un libellé, action Contribuer', () => {
    const html = render(<RequestList rows={rows} onOpenDraft={() => {}} />);
    expect(html).toContain('Note de synthèse Finance');
    expect(html).toContain('Contribution RH');
    expect(html).toContain('En retard'); // statut Overdue, jamais couleur seule (R3)
    expect(html).toContain('Confidentiel'); // marqueur de confidentialité (R5)
    expect(html).toContain('Contribuer'); // ouverture Draft Zone dans la plateforme
  });

  // US-031 (R-AUDIT-09) — filtre léger par statut (logique cliente pure). Le cloisonnement reste serveur.
  it('liste les statuts présents (ordre stable) et filtre par statut', () => {
    expect(requestStatusesPresent(rows)).toEqual(['Pending', 'Overdue']);
    expect(filterRequestsByStatus(rows, 'Overdue').map((r) => r.draftId)).toEqual(['D1']);
    expect(filterRequestsByStatus(rows, 'Pending').map((r) => r.draftId)).toEqual(['D2']);
    expect(filterRequestsByStatus(rows, 'all')).toHaveLength(2);
  });
});
