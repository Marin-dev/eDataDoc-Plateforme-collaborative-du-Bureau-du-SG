// US-080 — Preuve L3/UI (rendu SSR, react-dom/server) de l'écran « Recherche » (BC-07).
// REFONTE UI (ADR-024) : plus aucun @fluentui à l'exécution — le rendu SSR ne dépend plus de FluentProvider.
// Prouve (a) le MONTAGE (état 'idle' rendu dès le premier rendu : titre + champ de recherche + invite),
// (b) le rendu nominal des résultats (recherche légère non-IA), avec type FR + canonique EN (R4) et
// pastille de confidentialité doublée d'un libellé (R3/R5). Le filtrage par droits est fait serveur
// (R-SRC-02) : aucun objet hors périmètre. L'écran est DISTINCT du Knowledge Centre (BC-06).
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { SearchKnowledgeCentre, ResultsList } from './SearchKnowledgeCentre';
import { rovingNextIndex } from './searchLabels';
import type { SearchResultView } from './searchApi';

function render(node: React.ReactNode): string {
  // React échappe l'apostrophe en &#x27; : on la re-décode pour asserter sur le texte lisible.
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const items: SearchResultView[] = [
  { entryId: 'S-1', kind: 'Document', title: 'Note de briefing Sommet', departmentCode: 'Finance', confidentiality: 'HighlyConfidential', missionRef: 'M-1' },
  { entryId: 'S-2', kind: 'Mission', title: 'Sommet économique régional', departmentCode: null, confidentiality: 'PublicInternal', missionRef: null, isAuthoritative: true },
];

describe('US-080 · Recherche (SSR, refonte Tailwind/DaisyUI)', () => {
  it('monte l’écran de recherche (titre Recherche + champ + invite idle)', () => {
    const html = render(<SearchKnowledgeCentre />);
    expect(html).toContain('Recherche'); // titre BC-07 (distinct du Knowledge Centre)
    expect(html).toContain('sans IA'); // sous-titre : recherche légère
    expect(html).toContain('Rechercher un document'); // champ de recherche monté
  });

  it('rend les résultats autorisés : type FR + pastille de confidentialité doublée d’un libellé', () => {
    const html = render(<ResultsList items={items} onOpenResult={() => {}} />);
    expect(html).toContain('Note de briefing Sommet');
    expect(html).toContain('Sommet économique régional');
    expect(html).toContain('Document'); // type FR
    expect(html).toContain('Fortement confidentiel'); // pastille C3 (R5), jamais couleur seule
  });

  it('US-080 · listbox avec navigation clavier ROVING (une seule option tabbable) + badge « Publié »', () => {
    const html = render(<ResultsList items={items} selectedId="S-1" onSelect={() => {}} onOpenResult={() => {}} />);
    expect(html).toContain('role="listbox"');
    expect(html).toContain('role="option"');
    // Roving tabindex : l'option sélectionnée est tabbable (0), les autres retirées du tab order (-1).
    expect(html).toContain('tabindex="0"');
    expect(html).toContain('tabindex="-1"');
    // Marqueur « Publié / Version faisant foi » sur le résultat autoritaire (spec l.42).
    expect(html).toContain('Publié');
  });

  it('US-080 · rovingNextIndex (pur) : ↑/↓ bornés, Home/End, touches ignorées', () => {
    expect(rovingNextIndex('ArrowDown', 0, 3)).toBe(1);
    expect(rovingNextIndex('ArrowDown', 2, 3)).toBe(2); // borné au dernier
    expect(rovingNextIndex('ArrowUp', 0, 3)).toBe(0); // borné au premier
    expect(rovingNextIndex('Home', 2, 3)).toBe(0);
    expect(rovingNextIndex('End', 0, 3)).toBe(2);
    expect(rovingNextIndex('Enter', 1, 3)).toBe(-1); // non-navigation → l'appelant n'agit pas
    expect(rovingNextIndex('ArrowDown', 0, 0)).toBe(-1); // liste vide
  });
});
