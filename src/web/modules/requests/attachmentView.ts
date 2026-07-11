// BC-03 — US-094 (ADR-034) : formatage LISIBLE de la taille d'une pièce jointe pour l'aperçu de contrôle.
//
// A11y (R3) : la taille est un TEXTE lisible (jamais une couleur ni une barre seule), en unités FR (o / Ko /
// Mo / Go, base 1024, arrondi 1 décimale). Pure fonction de présentation : aucune décision d'accès ni d'I/O.
// Le serveur (US-094) ne transporte que { filename, contentType, sizeBytes } — jamais la référence de stockage.

const UNITS = ['o', 'Ko', 'Mo', 'Go', 'To'] as const;

/**
 * Formate une taille en octets en libellé FR lisible (ex. `2048` -> « 2 Ko », `512` -> « 512 o »). Une taille
 * absente/nulle/négative (ex. réhydratation d'un état antérieur au champ `sizeBytes`, défaut serveur 0) rend
 * « Taille inconnue » plutôt qu'un « 0 o » trompeur — pas de cul-de-sac ni d'information fausse.
 */
export function formatFileSize(bytes: number | null | undefined): string {
  if (bytes == null || !Number.isFinite(bytes) || bytes <= 0) return 'Taille inconnue';
  let value = bytes;
  let unit = 0;
  while (value >= 1024 && unit < UNITS.length - 1) {
    value /= 1024;
    unit += 1;
  }
  const rounded = unit === 0 ? Math.round(value) : Math.round(value * 10) / 10;
  // Espace ASCII simple entre le nombre et l'unité (rendu déterministe et testable).
  return rounded + ' ' + UNITS[unit];
}
