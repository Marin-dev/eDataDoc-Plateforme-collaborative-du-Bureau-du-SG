// BC-03 — Mapping libellé FR affiché + canonique EN (convention bilingue DEC-0021).
// R4 (ui-frontend-quality) : les libellés d'états/entités proviennent du design system ; ce mapping
// matérialise la table du design-system (StatusBadge DraftStatus, niveau de confidentialité) et NE
// recalcule AUCUN libellé ad hoc. « En retard / Overdue » est un statut DÉRIVÉ côté serveur
// (Pending + échéance dépassée), jamais recalculé localement.

export interface BiLabel {
  fr: string; // libellé affiché (FR)
  en: string; // terme canonique (EN) -> tooltip / aria-label
}

/** Statut d'affichage d'un Draft (dérivé serveur). Code EN canonique = valeur d'enum serveur. */
export type DerivedDraftStatusCode =
  | 'Pending'
  | 'Submitted'
  | 'NoInputsIntended'
  | 'CancelledByDataDoc'
  | 'Overdue';

/** ton = intent du StatusBadge (design-system) ; jamais la couleur SEULE (R3) : toujours doublé du libellé + icône. */
export const draftStatusLabels: Record<
  DerivedDraftStatusCode,
  BiLabel & { tone: 'info' | 'success' | 'neutral' | 'danger' }
> = {
  Pending: { fr: 'En attente', en: 'Pending', tone: 'info' },
  Submitted: { fr: 'Soumis', en: 'Submitted', tone: 'success' },
  NoInputsIntended: { fr: 'Aucune contribution prévue', en: 'No inputs intended', tone: 'neutral' },
  CancelledByDataDoc: { fr: 'Annulée par DataDoc', en: 'Cancelled by DataDoc', tone: 'neutral' },
  Overdue: { fr: 'En retard', en: 'Overdue', tone: 'danger' },
};

/** Verdict de la porte de révision #1 (US-039). Code EN canonique = valeur d'enum serveur. */
export type ContributionReviewStatusCode = 'PendingReview' | 'Validated';

/** ton = intent du StatusBadge (design-system) ; jamais la couleur SEULE (R3) : toujours doublé du libellé. */
export const contributionReviewStatusLabels: Record<
  ContributionReviewStatusCode,
  BiLabel & { tone: 'info' | 'success' }
> = {
  PendingReview: { fr: 'En attente de révision', en: 'Pending review', tone: 'info' },
  Validated: { fr: 'Validée', en: 'Validated', tone: 'success' },
};

export function contributionReviewStatusLabel(
  code: string,
): BiLabel & { tone: 'info' | 'success' } {
  return contributionReviewStatusLabels[code as ContributionReviewStatusCode] ?? { fr: code, en: code, tone: 'info' };
}

/**
 * US-039 — libellé RENFORCÉ « Validée (retenue pour l'assemblage) » utilisé dans le SUIVI et le Request
 * Centre pour rendre VISIBLE l'acceptation d'une contribution (une contribution validée ne se lit plus
 * seulement « Soumis »). Distinct du libellé neutre de la file de révision : ici on signale que la
 * contribution est RETENUE pour l'assemblage du package. Ton `success`, doublé du libellé (jamais couleur seule, R3).
 */
export const contributionValidatedForAssemblyLabel: BiLabel & { tone: 'success' } = {
  fr: 'Validée (retenue pour l’assemblage)',
  en: 'Validated (kept for assembly)',
  tone: 'success',
};

/** Niveau de confidentialité (VO partagé BC-08). Interne (C0/C1) sans marqueur ; C2 confidentiel ; C3 fortement. */
export type ConfidentialityCode = 'PublicInternal' | 'Confidential' | 'HighlyConfidential';

export const confidentialityLabels: Record<
  ConfidentialityCode,
  BiLabel & { tone: 'none' | 'confidential' | 'highly' }
> = {
  PublicInternal: { fr: 'Interne', en: 'Public/Internal', tone: 'none' },
  Confidential: { fr: 'Confidentiel', en: 'Confidential', tone: 'confidential' },
  HighlyConfidential: { fr: 'Fortement confidentiel', en: 'Highly confidential', tone: 'highly' },
};

/** Entités de domaine BC-03 exposées (FR affiché, EN canonique en tooltip/aria) — DEC-0021. */
export const requestsEntityLabels = {
  requestCentre: { fr: 'Mes demandes', en: 'Request Centre' },
  inputRequest: { fr: 'Demande d’inputs', en: 'Input Request' },
  draftZone: { fr: 'Zone de travail', en: 'Draft Zone' },
  contribution: { fr: 'Contribution', en: 'Contribution' },
  deadline: { fr: 'Échéance', en: 'Send by' },
} satisfies Record<string, BiLabel>;

export function draftStatusLabel(code: string): BiLabel & { tone: 'info' | 'success' | 'neutral' | 'danger' } {
  return draftStatusLabels[code as DerivedDraftStatusCode] ?? { fr: code, en: code, tone: 'neutral' };
}
export function confidentialityLabel(code: string): BiLabel & { tone: 'none' | 'confidential' | 'highly' } {
  return confidentialityLabels[code as ConfidentialityCode] ?? { fr: code, en: code, tone: 'none' };
}

/**
 * Directions (Department) sélectionnables au ciblage d'une demande (US-030). Au MVP simulé, la liste
 * n'est pas servie par une API dédiée : elle reflète les Directions amorcées côté serveur (démo
 * NonProduction). Le `code` est l'identifiant canonique envoyé au back ; le `fr` est le libellé affiché.
 * Le cloisonnement réel reste appliqué CÔTÉ SERVEUR (R-INP-06) — cette liste n'accorde aucun droit.
 */
export const knownDepartments: { code: string; fr: string; en: string }[] = [
  { code: 'Finance', fr: 'Direction des Finances', en: 'Finance' },
  { code: 'HR', fr: 'Direction des Ressources Humaines', en: 'Human Resources' },
  { code: 'Protocol', fr: 'Direction du Protocole', en: 'Protocol' },
  { code: 'DeptA', fr: 'Direction A', en: 'Department A' },
  { code: 'DeptB', fr: 'Direction B', en: 'Department B' },
];

export function departmentLabel(code: string): string {
  return knownDepartments.find((d) => d.code === code)?.fr ?? code;
}

/** Options de classification proposées à la création (C1/C2/C3), libellés bilingues du design-system. */
export const classificationOptions: { code: ConfidentialityCode; fr: string; en: string }[] = [
  { code: 'PublicInternal', fr: 'Interne (C1)', en: 'Public/Internal' },
  { code: 'Confidential', fr: 'Confidentiel (C2)', en: 'Confidential' },
  { code: 'HighlyConfidential', fr: 'Fortement confidentiel (C3)', en: 'Highly confidential' },
];
