import type { ReactNode } from 'react';

// SafeLink — US-046 (DEC-0109). Rendu SÛR d'un lien/chemin fichier saisi par l'utilisateur (chemin local
// en dev, URL SharePoint en prod). NEUTRALISATION AU SINK (ADR-013) : le serveur stocke la valeur telle
// quelle (validée contre une liste blanche de schémas) ; ICI, au rendu, on RE-VÉRIFIE le schéma avant de
// produire un `href` actif. Un schéma dangereux (`javascript:`, `data:`, `vbscript:`, …) ou hors liste
// n'est JAMAIS rendu comme lien cliquable : il est affiché en texte inerte. Défense en profondeur : même
// si le back était contourné, le front ne fabrique pas de lien actif dangereux.
//
// R3 (a11y) : nom accessible EXPLICITE (jamais « cliquez ici ») ; ouverture dans un nouvel onglet annoncée ;
// `:focus-visible` hérité de la couche partagée. Sécurité : `rel="noopener noreferrer"` sur tout lien externe.

/** Schémas d'URL autorisés au rendu (miroir front de la liste blanche serveur). */
const ALLOWED_URL_SCHEMES = new Set(['https', 'file']);

/** Caractères de contrôle C0 (0x00–0x1F) + DEL (0x7F) → jamais un lien actif. */
function hasControlChar(value: string): boolean {
  for (let i = 0; i < value.length; i++) {
    const code = value.charCodeAt(i);
    if (code < 0x20 || code === 0x7f) return true;
  }
  return false;
}

/**
 * Renvoie un href SÛR (la valeur telle quelle) si le schéma est autorisé, sinon `null` (jamais de lien
 * actif). Accepte les chemins UNC locaux (`\\serveur\part\…`) — chemins de dev. La chaîne n'est PAS
 * réécrite (cohérent « stockée telle quelle », DEC-0109) : on décide seulement de la rendre cliquable ou non.
 */
export function safeExternalHref(raw: string | null | undefined): string | null {
  if (raw == null) return null;
  const trimmed = raw.trim();
  if (trimmed.length === 0) return null;
  if (hasControlChar(trimmed)) return null;

  // Chemin UNC local (dev) : référence de fichier, pas d'injection de script possible.
  if (trimmed.startsWith('\\\\')) return trimmed;

  const match = /^([a-zA-Z][a-zA-Z0-9+.-]*):/.exec(trimmed);
  if (!match) return null; // pas de schéma explicite → pas de lien actif
  return ALLOWED_URL_SCHEMES.has(match[1].toLowerCase()) ? trimmed : null;
}

export interface SafeLinkProps {
  /** Lien/chemin fichier saisi (stocké tel quel côté serveur). */
  href: string | null | undefined;
  /** Nom accessible EXPLICITE du lien (R3) — ex. « Ouvrir le fichier source ». Jamais « cliquez ici ». */
  label: ReactNode;
  className?: string;
}

/**
 * Rend un lien ouvrable et SÛR si le schéma est autorisé ; sinon rend un texte inerte annonçant que le
 * lien n'est pas affichable (aucun `href`, aucun schéma dangereux exécuté). Ouvre dans un nouvel onglet.
 */
export function SafeLink({ href, label, className }: SafeLinkProps) {
  const safe = safeExternalHref(href);
  if (safe == null) {
    // Schéma refusé / vide : jamais de lien actif. Texte inerte (pas de fuite, pas d'exécution).
    return (
      <span className={className} role="note">
        <span aria-hidden="true">⚠ </span>Lien non affichable (schéma non autorisé).
      </span>
    );
  }
  return (
    <a className={className} href={safe} target="_blank" rel="noopener noreferrer">
      {label}
      <span aria-hidden="true"> ↗</span>
      <span className="visually-hidden"> (ouvre un nouvel onglet)</span>
    </a>
  );
}
