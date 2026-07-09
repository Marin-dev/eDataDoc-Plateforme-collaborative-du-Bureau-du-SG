// US-036 (+ US-034 / US-035) — Preuve L3/UI (rendu SSR) : le suivi se monte (état Chargement), et le
// tableau rend les lignes + statuts ; les actions de cycle de vie sont CONDITIONNÉES rôle + statut (R5) :
// un DataDoc voit « Renvoyer en révision » (Submitted) et « Annuler » ; un non-DataDoc ne les voit PAS.
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { RequestTrackingDashboard, TrackingTable } from './RequestTrackingDashboard';
import type { RequestLineView } from './requestsApi';
import { makeRequestsApi } from './_fakes';

// Refonte UI (ADR-024) : plus aucun @fluentui à l'exécution — le rendu SSR ne dépend plus d'un provider.
function render(node: React.ReactNode): string {
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const rows: RequestLineView[] = [
  { requestId: 'R1', draftId: 'D1', title: 'Demande soumise', deliverable: 'Note', departmentCode: 'Finance', status: 'Submitted', sendBy: '2026-08-01T00:00:00Z', classification: 'PublicInternal' },
  { requestId: 'R2', draftId: 'D2', title: 'Demande en attente', deliverable: 'Note', departmentCode: 'HR', status: 'Pending', sendBy: '2026-08-05T00:00:00Z', classification: 'Confidential' },
  { requestId: 'R3', draftId: 'D3', title: 'Demande en retard', deliverable: 'Note', departmentCode: 'IT', status: 'Overdue', sendBy: '2026-06-01T00:00:00Z', classification: 'PublicInternal' },
];

describe('US-036/034/035 · RequestTrackingDashboard (SSR)', () => {
  it('monte le suivi (état Chargement au premier rendu)', () => {
    const html = render(<RequestTrackingDashboard api={makeRequestsApi()} canManage />);
    expect(html).toContain('Suivi des demandes');
    expect(html).toContain('Chargement du suivi');
  });

  it('rend les lignes + expose les actions DataDoc conditionnées au statut (R5)', () => {
    const html = render(<TrackingTable rows={rows} canManage onReturn={() => {}} onCancel={() => {}} onRemind={() => {}} />);
    expect(html).toContain('Demande soumise');
    expect(html).toContain('Demande en attente');
    expect(html).toContain('Soumis'); // libellé FR du statut
    // US-034 : « Renvoyer en révision » visible sur la ligne Submitted uniquement.
    expect(html).toContain('Renvoyer en révision');
    // US-035 : « Annuler » visible (Pending + Submitted).
    expect(html).toContain('Annuler');
    // US-036 « Relancer » : visible sur les lignes encore en attente (Pending + Overdue), câblé au back testé.
    expect(html).toContain('Relancer');
    expect(html).toContain('Relancer : Demande en attente'); // aria-label de la ligne Pending
    expect(html).toContain('Relancer : Demande en retard'); // aria-label de la ligne Overdue
    // R5 : marqueur de confidentialité (métadonnée) présent, jamais le contenu.
    expect(html).toContain('Confidentiel');
  });

  it('n’expose « Relancer » que sur les Drafts en attente, jamais sur un Draft soumis (R5)', () => {
    const html = render(<TrackingTable rows={rows} canManage onReturn={() => {}} onCancel={() => {}} onRemind={() => {}} />);
    // La ligne « Demande soumise » (Submitted) ne propose PAS de relance (rien à relancer).
    expect(html).not.toContain('Relancer : Demande soumise');
  });

  it('n’expose PAS les actions de cycle de vie ni la relance à un rôle non DataDoc (R5)', () => {
    const html = render(<TrackingTable rows={rows} canManage={false} onReturn={() => {}} onCancel={() => {}} onRemind={() => {}} />);
    expect(html).toContain('Demande soumise');
    expect(html).not.toContain('Renvoyer en révision');
    expect(html).not.toContain('Annuler la demande');
    expect(html).not.toContain('Relancer');
  });

  it('US-039 : une contribution VALIDÉE est visiblement acceptée (badge distinct) et n’offre plus « Renvoyer en révision »', () => {
    const validatedRows: RequestLineView[] = [
      { ...rows[0], reviewStatus: 'Validated' }, // Demande soumise + retenue pour l'assemblage
    ];
    const html = render(<TrackingTable rows={validatedRows} canManage onReturn={() => {}} onCancel={() => {}} onRemind={() => {}} />);
    // Badge d'acceptation distinct (plus « seulement Soumis »).
    expect(html).toContain('Validée (retenue pour l’assemblage)');
    // Le renvoi en révision n'a plus de sens sur une contribution déjà retenue.
    expect(html).not.toContain('Renvoyer en révision');
    // Annuler reste possible (Submitted).
    expect(html).toContain('Annuler');
  });

  it('US-036 (R-AUDIT-09) : rend la colonne Progression « n / N » et l’action « Ouvrir »', () => {
    const withCounts: RequestLineView[] = [
      { ...rows[0], received: 1, target: 3, missionId: 'MIS-001' },
    ];
    const html = render(
      <TrackingTable rows={withCounts} canManage onOpen={() => {}} onReturn={() => {}} onCancel={() => {}} onRemind={() => {}} />,
    );
    // En-tête de colonne Progression.
    expect(html).toContain('Progression');
    // Valeur « 1 / 3 » + libellé accessible.
    expect(html).toContain('1 / 3');
    expect(html).toContain('1 reçus sur 3 Directions ciblées');
    // Action « Ouvrir » présente + aria-label par ligne.
    expect(html).toContain('Ouvrir la demande : Demande soumise');
  });
});
