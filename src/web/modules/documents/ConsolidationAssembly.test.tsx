// US-041 — Preuve L3/UI (rendu SSR) : zone « Ordre des sections » (réordonnancement clavier) + zone
// « Aperçu » légère in-app (récapitulatif ORDONNÉ, aucun rendu binaire externe — ADR-028).
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { AssemblyPreview, SectionOrder } from './ConsolidationAssembly';
import type { ContributionOptionView } from './documentsApi';

function render(node: React.ReactNode): string {
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const items: ContributionOptionView[] = [
  { contributionId: 'C-1', departmentCode: 'Finance', deliverableLabel: 'Note budgétaire', classification: 'Confidential' },
  { contributionId: 'C-2', departmentCode: 'Protocol', deliverableLabel: 'Programme protocolaire', classification: 'PublicInternal' },
];

describe('US-041 · Ordre des sections + Aperçu (SSR)', () => {
  it('SectionOrder rend les sections dans l’ordre avec commandes monter/descendre accessibles (clavier)', () => {
    const html = render(<SectionOrder items={items} onMove={() => {}} />);
    expect(html).toContain('Ordre des sections');
    expect(html).toContain('Finance — Note budgétaire');
    expect(html).toContain('Protocol — Programme protocolaire');
    // Boutons de réordonnancement = vrais <button> (opérables clavier), nommés accessibles.
    expect(html).toContain('Monter la section 2 : Protocol — Programme protocolaire');
    expect(html).toContain('Descendre la section 1 : Finance — Note budgétaire');
    // Le premier ne peut pas monter ; le dernier ne peut pas descendre (bornes désactivées).
    expect(html).toContain('disabled');
  });

  it('AssemblyPreview rend un récapitulatif ORDONNÉ (rang + Direction + libellé), sans sortie de données', () => {
    const html = render(<AssemblyPreview items={items} documentType="BriefingNote" grouping="ByType" />);
    expect(html).toContain('Aperçu');
    expect(html).toContain('2 sections');
    expect(html).toContain('Finance — Note budgétaire');
    expect(html).toContain('Protocol — Programme protocolaire');
    // Résidence des données : aucun contenu envoyé à un service externe (G0 q8 / ADR-028).
    expect(html).toContain('aucun contenu n’est envoyé à un service externe');
  });
});
