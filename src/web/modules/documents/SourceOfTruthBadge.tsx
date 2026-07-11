// BC-04 — Composant premier « SourceOfTruthBadge » (US-043 / US-061, RUX3).
//
// REFONTE UI (ADR-024) : reskinné en Tailwind + DaisyUI (thème « edatadoc »). N'utilise PLUS
// @fluentui/react-components : il assemble la couche FONDATION (`.sotbadge` pour la version faisant foi ;
// le StatusBadge fondation pour les autres états) pilotée par tokens.css. La LOGIQUE est conservée.
//
// Marqueur UNIVOQUE de la version faisant foi, cohérent PARTOUT où le document apparaît (workspace,
// écran de consolidation, liste, consultation mobile SG). Règles UI non négociables :
//  - R3 : jamais la couleur seule -> toujours libellé (+ icône pour la version faisant foi) ; focusable.
//  - role="status" -> le marqueur est annoncé aux technologies d'assistance.
//  - Bilingue (DEC-0021) : libellé FR affiché, terme canonique EN en title/aria-label.
//  - L'AUTORITÉ est CALCULÉE SERVEUR (SEC-REQ-22) : ce composant REND l'état reçu, il ne le recompute pas.
//  - « en attente d'approbation » et « version antérieure » sont visuellement ET textuellement distincts de
//    « Version faisant foi » -> aucune version non courante/non signée n'est présentée comme finale.

import { StatusBadge, type StatusTone } from '../../src/foundation';
import { sourceOfTruthBadgeLabel, type SourceOfTruthBadgeCode } from './documentsLabels';

// Ton du StatusBadge fondation pour les états NON « faisant foi » (dot + libellé, jamais couleur seule).
const toneFor: Record<Exclude<SourceOfTruthBadgeCode, 'SourceOfTruth'>, StatusTone> = {
  PendingApproval: 'warning',
  Superseded: 'neutral',
  None: 'neutral',
};

export interface SourceOfTruthBadgeProps {
  /** État calculé côté serveur (jamais recomputé ici). */
  state: SourceOfTruthBadgeCode;
  /** Numéro de version, affiché en complément quand pertinent (ex. « v2 »). */
  ordinal?: number;
}

export function SourceOfTruthBadge({ state, ordinal }: SourceOfTruthBadgeProps) {
  const label = sourceOfTruthBadgeLabel(state);
  const suffix = ordinal ? ` (v${ordinal})` : '';
  const accessibleName = `${label.fr}${suffix} — ${label.en}`;

  // « Version faisant foi » : marqueur premier dédié (`.sotbadge`, vert distinct de success, icône sceau).
  if (state === 'SourceOfTruth') {
    return (
      <div role="status" aria-live="polite">
        <span className="sotbadge" title={label.en} tabIndex={0} aria-label={accessibleName}>
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={3} aria-hidden="true"><path d="M20 6L9 17l-5-5" /></svg>
          {label.fr}
          {suffix}
        </span>
      </div>
    );
  }

  // Autres états : badge de statut fondation (dot coloré + libellé FR + terme EN en title).
  return (
    <div role="status" aria-live="polite">
      <StatusBadge tone={toneFor[state]} en={label.en}>
        {label.fr}
        {suffix}
      </StatusBadge>
    </div>
  );
}
