// BC-06 — Mapping libellé FR affiché + canonique EN (convention bilingue DEC-0021, R4).
// Les libellés d'états/entités proviennent du design system ; ce mapping matérialise la table
// (DecisionType, ReportLifecycle, PublicationStatus, niveau de confidentialité) et NE recalcule
// AUCUN libellé ad hoc. Le ton (intent du badge) n'est JAMAIS la couleur seule (R3) : toujours
// doublé du libellé + icône côté composant.

import type { DecisionTypeCode, PublicationStatusCode, ReportLifecycleCode } from './knowledgeApi';

export interface BiLabel {
  fr: string; // libellé affiché (FR)
  en: string; // terme canonique (EN) -> tooltip / aria-label
}

/** Type de décision (US-070) — valeur EN canonique = enum serveur. */
export const decisionTypeLabels: Record<DecisionTypeCode, BiLabel & { tone: 'brand' | 'informative' | 'warning' }> = {
  Commitment: { fr: 'Engagement', en: 'Commitment', tone: 'brand' },
  Decision: { fr: 'Décision', en: 'Decision', tone: 'informative' },
  FollowUpAction: { fr: 'Action de suivi', en: 'Follow-up Action', tone: 'warning' },
};

/** Les trois types proposés à la saisie (US-070), dans l'ordre du domaine. */
export const decisionTypeOptions: DecisionTypeCode[] = ['Commitment', 'Decision', 'FollowUpAction'];

/** État éditorial du Mission Report (US-071). */
export const reportLifecycleLabels: Record<ReportLifecycleCode, BiLabel> = {
  Created: { fr: 'Brouillon', en: 'Created (draft)' },
  Enriched: { fr: 'Enrichi', en: 'Enriched' },
};

/** Statut de publication du report (US-072) — jamais signalé par couleur seule (R3). */
export const publicationStatusLabels: Record<PublicationStatusCode, BiLabel & { tone: 'neutral' | 'success' }> = {
  Unpublished: { fr: 'Non publié', en: 'Unpublished', tone: 'neutral' },
  Published: { fr: 'Publié (org-wide)', en: 'Published (org-wide)', tone: 'success' },
};

/** Niveau de confidentialité (VO partagé BC-08). Interne (C0/C1) sans marqueur ; C2 confidentiel ; C3 fortement. */
export type ConfidentialityCode = 'PublicInternal' | 'Confidential' | 'HighlyConfidential';

export const confidentialityLabels: Record<ConfidentialityCode, BiLabel & { tone: 'none' | 'confidential' | 'highly' }> = {
  PublicInternal: { fr: 'Interne', en: 'Public/Internal', tone: 'none' },
  Confidential: { fr: 'Confidentiel', en: 'Confidential', tone: 'confidential' },
  HighlyConfidential: { fr: 'Fortement confidentiel', en: 'Highly confidential', tone: 'highly' },
};

/** Entités de domaine BC-06 exposées (FR affiché, EN canonique en tooltip/aria) — DEC-0021. */
export const knowledgeEntityLabels = {
  closure: { fr: 'Capture des décisions & archivage', en: 'Capture outcomes & archive' },
  decisions: { fr: 'Décisions & outcomes', en: 'Outcomes / Decision Records' },
  missionReport: { fr: 'Rapport de mission', en: 'Mission Report' },
  archivedMission: { fr: 'Archive de mission', en: 'Archived Mission' },
  owner: { fr: 'Responsable', en: 'Owner' },
  dueDate: { fr: 'Échéance', en: 'Due date' },
} satisfies Record<string, BiLabel>;

export function decisionTypeLabel(code: string): BiLabel & { tone: 'brand' | 'informative' | 'warning' } {
  return decisionTypeLabels[code as DecisionTypeCode] ?? { fr: code, en: code, tone: 'informative' };
}
export function reportLifecycleLabel(code: string): BiLabel {
  return reportLifecycleLabels[code as ReportLifecycleCode] ?? { fr: code, en: code };
}
export function publicationStatusLabel(code: string): BiLabel & { tone: 'neutral' | 'success' } {
  return publicationStatusLabels[code as PublicationStatusCode] ?? { fr: code, en: code, tone: 'neutral' };
}
export function confidentialityLabel(code: string): BiLabel & { tone: 'none' | 'confidential' | 'highly' } {
  return confidentialityLabels[code as ConfidentialityCode] ?? { fr: code, en: code, tone: 'none' };
}
