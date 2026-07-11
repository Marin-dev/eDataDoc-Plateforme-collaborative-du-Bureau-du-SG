// BC-05 — Mapping états/verdicts de Sign-off -> libellé FR affiché + canonique EN + ton (DEC-0021).
// R4 (ui-frontend-quality) : les libellés d'états proviennent du design system ; ce mapping les
// matérialise pour le SignOffPanel et NE recalcule pas de libellé ad hoc. Le ton n'est jamais porté
// par la couleur seule (R3) : le libellé + l'icône doublent toujours le statut.

import type { SignOffStateCode, VerdictCode } from './signoffApi';

/** Ton visuel aligné sur les intents Fluent 2 / design-system (jamais couleur seule). */
export type Tone = 'informative' | 'brand' | 'success' | 'warning' | 'danger';

export interface StatusLabel {
  fr: string; // libellé affiché (FR)
  en: string; // terme canonique (EN) -> tooltip / aria-label
  tone: Tone;
}

export const signOffStateLabels: Record<SignOffStateCode, StatusLabel> = {
  Requested: { fr: 'Approbation demandée', en: 'Requested', tone: 'informative' },
  InReview: { fr: 'En revue', en: 'In review', tone: 'brand' },
  Approved: { fr: 'Approuvé', en: 'Approved', tone: 'success' },
  ChangesRequested: { fr: 'À corriger', en: 'Changes requested', tone: 'warning' },
  Rejected: { fr: 'Rejeté', en: 'Rejected', tone: 'danger' },
};

export const verdictLabels: Record<VerdictCode, StatusLabel> = {
  Approve: { fr: 'Approuver', en: 'Approve', tone: 'success' },
  RequestChanges: { fr: 'Renvoyer pour correction', en: 'Request changes', tone: 'warning' },
  Reject: { fr: 'Rejeter', en: 'Reject', tone: 'danger' },
};

export function stateLabel(code: SignOffStateCode): StatusLabel {
  return signOffStateLabels[code] ?? { fr: code, en: code, tone: 'informative' };
}

export function verdictLabel(code: VerdictCode): StatusLabel {
  return verdictLabels[code] ?? { fr: code, en: code, tone: 'informative' };
}

/**
 * « Étape k/n » — visible DÈS LA CRÉATION, y compris en mono-étape (US-050 NFR l.26 : k=1, n=profondeur ;
 * scénario Nominal « Étape 1/1 » affichée). R-SGN-04 : l'UI est identique quelle que soit la profondeur
 * (1..N étapes empilées) ; l'indicateur n'est donc PAS masqué à depth=1. Retourne `null` uniquement pour
 * une profondeur invalide (≤ 0), jamais rendue.
 */
export function stepIndicator(currentStep: number, depth: number): string | null {
  if (depth < 1) return null;
  return `Étape ${currentStep}/${depth}`;
}
