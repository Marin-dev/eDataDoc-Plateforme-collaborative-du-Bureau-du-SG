// BC-01 — Mapping libellé FR affiché + canonique EN (convention bilingue DEC-0021).
// R4 (ui-frontend-quality) : les libellés d'états/entités proviennent du design system ; ce mapping
// matérialise la table du design-system (StatusBadge EngagementDecision, type d'engagement, niveau
// de confidentialité) et NE recalcule aucun libellé ad hoc.
//
// Convention UI : un seul mot d'entité exposé côté utilisateur = « Mission » ; le terme canonique
// EN « Engagement » reste en tooltip / aria-label.

export interface BiLabel {
  fr: string; // libellé affiché (FR)
  en: string; // terme canonique (EN) -> tooltip / aria-label
}

/** Type d'engagement (ensemble fermé). Code EN canonique = valeur d'enum serveur. */
export type EngagementTypeCode = 'Visit' | 'Meeting' | 'HighLevelEvent';

export const engagementTypeLabels: Record<EngagementTypeCode, BiLabel> = {
  Visit: { fr: 'Visite', en: 'Visit' },
  Meeting: { fr: 'Réunion', en: 'Meeting' },
  HighLevelEvent: { fr: 'Événement haut niveau', en: 'High-level event' },
};

/** État de la décision d'engagement. Mapping design-system : Pending/Approved/Declined. */
export type DecisionStatusCode = 'Pending' | 'Approved' | 'Declined';

/** ton = intent du StatusBadge (design-system) ; jamais la couleur SEULE (R3) : toujours doublé du libellé. */
export const decisionStatusLabels: Record<DecisionStatusCode, BiLabel & { tone: 'info' | 'success' | 'neutral' }> = {
  Pending: { fr: 'À décider', en: 'Pending', tone: 'info' },
  Approved: { fr: 'Engagée', en: 'Approved', tone: 'success' },
  Declined: { fr: 'Refusée', en: 'Declined', tone: 'neutral' },
};

/** Niveau de confidentialité (VO partagé BC-08). Interne (C0/C1) sans marqueur ; C2 violet ; C3 rouge. */
export type ConfidentialityCode = 'PublicInternal' | 'Confidential' | 'HighlyConfidential';

export const confidentialityLabels: Record<ConfidentialityCode, BiLabel & { tone: 'none' | 'confidential' | 'highly' }> = {
  PublicInternal: { fr: 'Interne', en: 'Public/Internal', tone: 'none' },
  Confidential: { fr: 'Confidentiel', en: 'Confidential', tone: 'confidential' },
  HighlyConfidential: { fr: 'Fortement confidentiel', en: 'Highly confidential', tone: 'highly' },
};

/** Options de type d'engagement proposées à la saisie (US-011) — ensemble fermé, libellés bilingues. */
export const engagementTypeOptions: { code: EngagementTypeCode; fr: string; en: string }[] = [
  { code: 'Visit', fr: 'Visite', en: 'Visit' },
  { code: 'Meeting', fr: 'Réunion', en: 'Meeting' },
  { code: 'HighLevelEvent', fr: 'Événement haut niveau', en: 'High-level event' },
];

/** Options de classification proposées à la saisie (C1/C2/C3), libellés bilingues du design-system. */
export const confidentialityOptions: { code: ConfidentialityCode; fr: string; en: string }[] = [
  { code: 'PublicInternal', fr: 'Interne (C1)', en: 'Public/Internal' },
  { code: 'Confidential', fr: 'Confidentiel (C2)', en: 'Confidential' },
  { code: 'HighlyConfidential', fr: 'Fortement confidentiel (C3)', en: 'Highly confidential' },
];

/** Entités BC-01 exposées (FR affiché, EN canonique en tooltip/aria) — convention DEC-0021. */
export const planningEntityLabels = {
  engagement: { fr: 'Mission', en: 'Engagement' },
  meeting: { fr: 'Réunion', en: 'Meeting' },
} satisfies Record<string, BiLabel>;

/**
 * Facette « Cycle de vie » de l'engagement (ADR-035). Axe de LECTURE orthogonal à la Nature
 * (EngagementType) : il est DÉRIVÉ côté front des champs déjà exposés dans EngagementCalendarItem
 * (`decisionStatus` + `missionId`). Ce n'est PAS une dimension de confidentialité — la visibilité
 * reste filtrée serveur (R-ACC-02) ; ce filtre ne fait que masquer/afficher des items DÉJÀ reçus.
 */
export type LifecycleCode = 'invitation' | 'mission' | 'declined';

export const lifecycleLabels: Record<LifecycleCode, BiLabel> = {
  invitation: { fr: 'Invitation (à décider)', en: 'Invitation (pending)' },
  mission: { fr: 'Mission (provisionnée)', en: 'Mission (provisioned)' },
  declined: { fr: 'Refusée', en: 'Declined' },
};

/**
 * Options VISIBLES de la facette Cycle de vie. « Refusée » est intentionnellement masquée par défaut
 * (option, ADR-035) : elle reste dérivable via `lifecycleLabels.declined` mais n'est pas proposée au MVP.
 */
export const lifecycleOptions: { code: LifecycleCode; fr: string; en: string }[] = [
  { code: 'invitation', fr: lifecycleLabels.invitation.fr, en: lifecycleLabels.invitation.en },
  { code: 'mission', fr: lifecycleLabels.mission.fr, en: lifecycleLabels.mission.en },
];

export function engagementTypeLabel(code: string): BiLabel {
  return engagementTypeLabels[code as EngagementTypeCode] ?? { fr: code, en: code };
}
export function decisionStatusLabel(code: string): BiLabel & { tone: 'info' | 'success' | 'neutral' } {
  return decisionStatusLabels[code as DecisionStatusCode] ?? { fr: code, en: code, tone: 'neutral' };
}
export function confidentialityLabel(code: string): BiLabel & { tone: 'none' | 'confidential' | 'highly' } {
  return confidentialityLabels[code as ConfidentialityCode] ?? { fr: code, en: code, tone: 'none' };
}
