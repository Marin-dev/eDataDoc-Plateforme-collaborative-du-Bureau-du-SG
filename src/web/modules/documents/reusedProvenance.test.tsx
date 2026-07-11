import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { createElement } from 'react';
import { isReusedFromKnowledge, type ContributionOptionView } from './documentsApi';
import { ReusedFromKnowledgeBadge, SectionOrder } from './ConsolidationAssembly';

// US-082 — Distinction de PROVENANCE des candidats d'assemblage réutilisés depuis le Knowledge Centre. Le
// catalogue back projette ces candidats dans la liste retenable avec un ContributionRef « reused:<mission>:
// <entry> » (HostContributionCatalog). Le front les détecte (pure fonction) et les marque d'un badge dédié —
// sélectionnables comme les contributions natives. Preuve : fonction pure + rendu SSR du badge dans l'ordre.

function render(node: React.ReactElement): string {
  return renderToStaticMarkup(node);
}

describe('isReusedFromKnowledge — détection de provenance (pure)', () => {
  it('reconnaît un candidat réutilisé (préfixe reused:)', () => {
    expect(isReusedFromKnowledge('reused:MIS-1:ENT-9')).toBe(true);
  });
  it('ignore une contribution native', () => {
    expect(isReusedFromKnowledge('CON-42')).toBe(false);
    expect(isReusedFromKnowledge('')).toBe(false);
  });
});

describe('ReusedFromKnowledgeBadge — badge de provenance (jamais couleur seule, bilingue)', () => {
  it('rend le libellé FR + le terme EN canonique', () => {
    const html = render(createElement(ReusedFromKnowledgeBadge));
    expect(html).toContain('Issu du Knowledge Centre');
    expect(html).toContain('Reused from Knowledge Centre');
  });
});

describe('SectionOrder — marque un candidat réutilisé dans la liste ordonnée', () => {
  const items: ContributionOptionView[] = [
    { contributionId: 'CON-1', departmentCode: 'DIR-A', deliverableLabel: 'Note A', classification: 'PublicInternal' },
    { contributionId: 'reused:MIS-1:ENT-9', departmentCode: 'DIR-B', deliverableLabel: 'Extrait réutilisé', classification: 'Confidential' },
  ];

  it('affiche le badge de provenance seulement sur le candidat réutilisé', () => {
    const html = render(createElement(SectionOrder, { items, onMove: () => undefined }));
    // Le badge apparaît une seule fois (pour l'item reused:), pas pour la contribution native.
    const occurrences = html.split('Issu du Knowledge Centre').length - 1;
    expect(occurrences).toBe(1);
    expect(html).toContain('Extrait réutilisé');
    expect(html).toContain('Note A');
  });
});
