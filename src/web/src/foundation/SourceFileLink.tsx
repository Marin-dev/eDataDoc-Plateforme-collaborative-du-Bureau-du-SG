import type { ReactNode } from 'react';
import { SafeLink, safeExternalHref } from './SafeLink';

// SourceFileLink — US-094 (commodité de contrôle). Petit composant AU-DESSUS de SafeLink : il ne prend
// AUCUNE décision de sûreté (elle reste déléguée à `safeExternalHref`/SafeLink — neutralisation au sink,
// ADR-013), il ADAPTE seulement l'action proposée au TYPE de référence saisie :
//   - fichier LOCAL (schéma `file:` ou chemin UNC `\\…`, contexte dev) → « Ouvrir le fichier » ;
//   - document SharePoint / M365 (`https:`, contexte prod)            → « Visualiser le document ».
// Un schéma refusé / vide retombe sur le rendu inerte de SafeLink (« Lien non affichable »), jamais un
// lien actif. Objectif : au moment de la porte de révision (US-039), le DataDoc a au minimum un accès
// cliquable au document source, avant le rendu in-app riche (nice-to-have, cf. US-045).

/** Type de référence fichier, dérivé du schéma DÉJÀ jugé sûr par `safeExternalHref`. */
export type SourceFileKind = 'local' | 'online' | 'none';

/**
 * Classe une référence fichier APRÈS filtrage de sûreté. `none` = rien à ouvrir (vide ou schéma refusé) :
 * on ne fabrique jamais de lien actif dans ce cas. Miroir front de la liste blanche serveur (US-046).
 */
export function classifySourceFile(raw: string | null | undefined): SourceFileKind {
  const safe = safeExternalHref(raw);
  if (safe == null) return 'none';
  if (safe.startsWith('\\\\')) return 'local'; // chemin UNC local (dev)
  const scheme = /^([a-zA-Z][a-zA-Z0-9+.-]*):/.exec(safe)?.[1]?.toLowerCase();
  if (scheme === 'file') return 'local'; // fichier local (dev)
  if (scheme === 'https') return 'online'; // SharePoint / M365 (prod)
  return 'none';
}

// Icônes décoratives (aria-hidden) — « ouvrir un fichier » (feuille) vs « visualiser » (œil).
const IconOpen: ReactNode = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true" className="inline-block h-4 w-4 align-text-bottom">
    <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
    <path d="M14 2v6h6" />
  </svg>
);
const IconView: ReactNode = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true" className="inline-block h-4 w-4 align-text-bottom">
    <path d="M1 12s4-7 11-7 11 7 11 7-4 7-11 7-11-7-11-7z" />
    <circle cx="12" cy="12" r="3" />
  </svg>
);

export interface SourceFileLinkProps {
  /** Lien/chemin fichier saisi (stocké tel quel côté serveur). */
  href: string | null | undefined;
  /** Nom du fichier à annoncer, optionnel — enrichit le nom accessible du lien. */
  name?: string;
  className?: string;
}

/**
 * Rend un lien source ADAPTÉ au type (local → ouvrir, SharePoint → visualiser). Toute la sûreté
 * (schéma autorisé, rel=noopener, texte inerte si refusé) est portée par SafeLink.
 */
export function SourceFileLink({ href, name, className }: SourceFileLinkProps) {
  const kind = classifySourceFile(href);
  // Rien à ouvrir (vide ou schéma refusé) : on délègue à SafeLink, qui rend un texte inerte sûr.
  if (kind === 'none') {
    return <SafeLink href={href} label="Ouvrir le fichier source" className={className} />;
  }
  const isLocal = kind === 'local';
  const action = isLocal ? 'Ouvrir le fichier' : 'Visualiser le document';
  const label: ReactNode = (
    <>
      {isLocal ? IconOpen : IconView}
      <span className="ml-1">{name ? `${action} — ${name}` : action}</span>
    </>
  );
  return <SafeLink href={href} label={label} className={className} />;
}
