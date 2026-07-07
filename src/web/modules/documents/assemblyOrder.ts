// BC-04 / US-041 — Logique PURE d'ordonnancement des sections de l'assemblage (« Ordre des sections »).
//
// L'ordre des Contributions retenues est CONTRÔLABLE par P03 (réordonnancement monter/descendre, clavier)
// et envoyé tel quel à l'assemblage : `AssembleDocumentCommand.ContributionIds` est un IReadOnlyList qui
// PRÉSERVE l'ordre reçu côté serveur (vérifié : DocumentVersion._sourceContributions = List(sources)).
// Ces fonctions sont pures et déterministes (aucun I/O, aucune décision d'accès) — testables en L2.

/** Ajoute (à la fin, préservant l'ordre existant) ou retire un identifiant de la sélection ordonnée. */
export function toggleSelection(orderedIds: readonly string[], id: string): string[] {
  return orderedIds.includes(id) ? orderedIds.filter((x) => x !== id) : [...orderedIds, id];
}

/**
 * Déplace l'élément à `index` d'un cran vers le haut (`dir=-1`) ou le bas (`dir=+1`). Renvoie un NOUVEAU
 * tableau ; renvoie l'entrée inchangée (référence différente) si le déplacement sort des bornes (no-op sûr).
 */
export function moveItem(orderedIds: readonly string[], index: number, dir: -1 | 1): string[] {
  const next = [...orderedIds];
  const target = index + dir;
  if (index < 0 || index >= next.length || target < 0 || target >= next.length) return next;
  [next[index], next[target]] = [next[target], next[index]];
  return next;
}
