// BC-07 — Mapping type de résultat -> libellé FR affiché + canonique EN (convention bilingue DEC-0021).
// R4 (ui-frontend-quality) : les libellés proviennent du design system ; ce mapping matérialise la table
// des `kind` de SearchIndexEntry. Le niveau de confidentialité RÉUTILISE le mapping partagé de BC-04
// (source unique) plutôt que d'en recalculer un ad hoc (R4 : ne jamais recomputer un libellé localement).

import { type BiLabel, confidentialityLabel } from '../documents/documentsLabels';

export type { BiLabel } from '../documents/documentsLabels';
export { confidentialityLabel } from '../documents/documentsLabels';

/** Type d'objet indexé (valeur d'enum serveur SearchKind). */
export type SearchKindCode = 'Mission' | 'Document' | 'Person' | 'KnowledgeItem';

export const searchKindLabels: Record<SearchKindCode, BiLabel & { icon: string }> = {
  Mission: { fr: 'Mission', en: 'Mission', icon: 'briefcase' },
  Document: { fr: 'Document', en: 'Document', icon: 'document' },
  Person: { fr: 'Personne', en: 'Person', icon: 'person' },
  KnowledgeItem: { fr: 'Référence', en: 'Knowledge item', icon: 'library' },
};

export function searchKindLabel(code: string): BiLabel & { icon: string } {
  return searchKindLabels[code as SearchKindCode] ?? { fr: code, en: code, icon: 'document' };
}

// Ré-export pour un point d'import unique côté composant.
export { confidentialityLabel as searchConfidentialityLabel };

/**
 * US-080 — Navigation clavier ROVING sur la listbox de résultats (↑/↓, Home/End). Fonction PURE : calcule
 * l'index cible à partir de la touche, de l'index courant et du nombre d'options ; renvoie -1 si la touche
 * n'est pas une commande de navigation (l'appelant n'agit alors pas). Bornée (jamais hors [0, count-1]).
 */
export function rovingNextIndex(key: string, current: number, count: number): number {
  if (count <= 0) return -1;
  const cur = current < 0 ? 0 : current;
  switch (key) {
    case 'ArrowDown':
      return Math.min(cur + 1, count - 1);
    case 'ArrowUp':
      return Math.max(cur - 1, 0);
    case 'Home':
      return 0;
    case 'End':
      return count - 1;
    default:
      return -1;
  }
}
