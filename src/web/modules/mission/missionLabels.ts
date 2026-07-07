// BC-02 — Mapping libellé FR affiché + canonique EN (convention bilingue DEC-0021).
// R4 (ui-frontend-quality) : les libellés d'états/entités proviennent du design system ; ce mapping
// matérialise la table du design-system (StatusBadge Mission Lifecycle, domaine/type de logistique,
// niveau de confidentialité) et NE recalcule aucun libellé ad hoc (jamais de recalcul local — R4/R5).
//
// Convention UI : un seul mot d'entité exposé côté utilisateur = « Mission ». Les termes canoniques EN
// (Mission Workspace, Mission Lifecycle Status, Logistics Item…) restent en tooltip / aria-label.

export interface BiLabel {
  fr: string; // libellé affiché (FR)
  en: string; // terme canonique (EN) -> tooltip / aria-label
}

/** Ton = intent du StatusBadge (design-system). Jamais la couleur SEULE (R3) : toujours doublé du libellé. */
export type StatusTone = 'info' | 'warning' | 'success' | 'neutral';

/** Statut du cycle de vie de la mission. Code EN canonique = valeur d'enum serveur (MissionLifecycleStatus). */
export type MissionStatusCode =
  | 'Provisioned'
  | 'InPreparation'
  | 'PackageAssembled'
  | 'AwaitingSignOff'
  | 'SignedOff'
  | 'Delivered'
  | 'Executed'
  | 'OutcomesCaptured'
  | 'Archived';

/** Mapping design-system (badge.status.*) : libellé FR + terme EN + ton. Ne jamais recalculer localement. */
export const missionStatusLabels: Record<MissionStatusCode, BiLabel & { tone: StatusTone }> = {
  Provisioned: { fr: 'Créée', en: 'Provisioned', tone: 'info' },
  InPreparation: { fr: 'En préparation', en: 'In preparation', tone: 'info' },
  PackageAssembled: { fr: 'Package assemblé', en: 'Package assembled', tone: 'info' },
  AwaitingSignOff: { fr: "En attente d'approbation", en: 'Awaiting sign-off', tone: 'warning' },
  SignedOff: { fr: 'Approuvée', en: 'Signed off', tone: 'success' },
  Delivered: { fr: 'Livrée au SG', en: 'Delivered', tone: 'success' },
  Executed: { fr: 'Exécutée', en: 'Executed', tone: 'neutral' },
  OutcomesCaptured: { fr: 'Décisions saisies', en: 'Outcomes captured', tone: 'neutral' },
  Archived: { fr: 'Archivée', en: 'Archived', tone: 'neutral' },
};

/** Niveau de confidentialité (VO partagé BC-08). Interne (C0/C1) sans marqueur ; C2 violet ; C3 rouge. */
export type ConfidentialityCode = 'PublicInternal' | 'Confidential' | 'HighlyConfidential';

export const confidentialityLabels: Record<ConfidentialityCode, BiLabel & { tone: 'none' | 'confidential' | 'highly' }> = {
  PublicInternal: { fr: 'Interne', en: 'Public/Internal', tone: 'none' },
  Confidential: { fr: 'Confidentiel', en: 'Confidential', tone: 'confidential' },
  HighlyConfidential: { fr: 'Fortement confidentiel', en: 'Highly confidential', tone: 'highly' },
};

/** Domaine d'un matériau de logistique (US-022). RH/Finance/Protocole = cloisonnés C3 (R-ACC-04). */
export type LogisticsDomainCode = 'General' | 'HR' | 'Finance' | 'Protocol';

export const logisticsDomainLabels: Record<LogisticsDomainCode, BiLabel & { confidential: boolean }> = {
  General: { fr: 'Général', en: 'General', confidential: false },
  HR: { fr: 'RH', en: 'HR', confidential: true },
  Finance: { fr: 'Finance', en: 'Finance', confidential: true },
  Protocol: { fr: 'Protocole', en: 'Protocol', confidential: true },
};

/** Type d'un matériau de logistique (US-022). */
export type LogisticsTypeCode = 'Travel' | 'Programme' | 'Material' | 'Receipt';

export const logisticsTypeLabels: Record<LogisticsTypeCode, BiLabel> = {
  Travel: { fr: 'Voyage', en: 'Travel' },
  Programme: { fr: 'Programme', en: 'Programme' },
  Material: { fr: 'Matériaux', en: 'Material' },
  Receipt: { fr: 'Justificatif', en: 'Receipt' },
};

export function missionStatusLabel(code: string): BiLabel & { tone: StatusTone } {
  return missionStatusLabels[code as MissionStatusCode] ?? { fr: code, en: code, tone: 'neutral' };
}
export function confidentialityLabel(code: string): BiLabel & { tone: 'none' | 'confidential' | 'highly' } {
  return confidentialityLabels[code as ConfidentialityCode] ?? { fr: code, en: code, tone: 'none' };
}
export function logisticsDomainLabel(code: string): BiLabel & { confidential: boolean } {
  return logisticsDomainLabels[code as LogisticsDomainCode] ?? { fr: code, en: code, confidential: false };
}
export function logisticsTypeLabel(code: string): BiLabel {
  return logisticsTypeLabels[code as LogisticsTypeCode] ?? { fr: code, en: code };
}
