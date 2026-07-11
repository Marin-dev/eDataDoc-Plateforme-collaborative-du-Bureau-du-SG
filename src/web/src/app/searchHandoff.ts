// Relais mémoire du terme de recherche saisi dans la TopBar (AppShell) vers l'écran /recherche (IM1 / US-080).
// Le routeur hash-based interne ne porte PAS de query string (matchPath casserait sur '/recherche?q=…') :
// on transmet donc le terme via ce petit relais volatil, CONSOMMÉ UNE seule fois au montage de l'écran.
let pending = '';

export function setPendingSearchTerm(term: string): void {
  pending = term;
}

/** Lit ET vide le terme en attente (consommation unique — le rafraîchissement de l'écran ne le rejoue pas). */
export function takePendingSearchTerm(): string {
  const term = pending;
  pending = '';
  return term;
}
