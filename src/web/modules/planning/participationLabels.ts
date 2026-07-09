// BC-01 / US-095 — Mapping libellé FR affiché + canonique EN (convention bilingue DEC-0021) pour la
// Request Calendar. R4 (ui-frontend-quality) : les libellés d'état proviennent du design-system ; ce mapping
// les matérialise SANS les recalculer ad hoc. R3 : jamais couleur seule — le libellé FR + une icône portent
// l'information ; le terme canonique EN est exposé en title/aria-label.
//
// NB : le statut d'une ParticipationDecision réutilise l'enum serveur {Pending, Approved, Declined}, mais le
// LIBELLÉ métier diffère de celui de l'engagement : ici « Approuvée » (et non « Engagée »).

import type { ParticipationStatusCode } from './participationApi';

export interface BiLabel {
  fr: string;
  en: string;
}

/** Entité canonique exposée côté Department : « Demande de participation » (EN en tooltip/aria-label). */
export const participationEntityLabel: BiLabel = { fr: 'Demande de participation', en: 'ParticipationRequest' };

export const participationStatusLabels: Record<
  ParticipationStatusCode,
  BiLabel & { tone: 'info' | 'success' | 'neutral'; glyph: string }
> = {
  Pending: { fr: 'En attente', en: 'Pending', tone: 'info', glyph: '◔' },
  Approved: { fr: 'Approuvée', en: 'Approved', tone: 'success', glyph: '✓' },
  Declined: { fr: 'Refusée', en: 'Declined', tone: 'neutral', glyph: '✕' },
};

export function participationStatusLabel(code: string): BiLabel & { tone: 'info' | 'success' | 'neutral'; glyph: string } {
  return participationStatusLabels[code as ParticipationStatusCode] ?? { fr: code, en: code, tone: 'neutral', glyph: '•' };
}
