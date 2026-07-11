// BC-04 — Mapping libellé FR affiché + canonique EN (convention bilingue DEC-0021).
// R4 (ui-frontend-quality) : les libellés d'états/entités proviennent du design system ; ce mapping
// matérialise la table (SourceOfTruthBadge, DocumentType, Grouping, niveau de confidentialité) et NE
// recalcule AUCUN libellé ad hoc. L'AUTORITÉ (badge « Version faisant foi ») est calculée CÔTÉ SERVEUR
// (SEC-REQ-22) : le front ne fait que rendre l'état reçu, il ne le recompute jamais.

export interface BiLabel {
  fr: string; // libellé affiché (FR)
  en: string; // terme canonique (EN) -> tooltip / aria-label
}

/** État du badge de Source of Truth (calculé serveur — valeur d'enum serveur). */
export type SourceOfTruthBadgeCode = 'None' | 'SourceOfTruth' | 'PendingApproval' | 'Superseded';

/**
 * Mapping badge : libellé FR + EN + intent + icône. R3 : JAMAIS la couleur seule — toujours doublé d'un
 * libellé ET d'une icône. Le badge « faisant foi » (autorité pleine) est distinct, textuellement et
 * visuellement, de « en attente d'approbation » et de « version antérieure » (US-043 / US-061).
 */
export const sourceOfTruthBadgeLabels: Record<
  SourceOfTruthBadgeCode,
  BiLabel & { tone: 'success' | 'warning' | 'neutral' | 'none'; icon: string }
> = {
  SourceOfTruth: { fr: 'Version faisant foi', en: 'Source of Truth', tone: 'success', icon: 'checkmark-seal' },
  PendingApproval: { fr: 'En attente d’approbation', en: 'Pending approval', tone: 'warning', icon: 'clock' },
  Superseded: { fr: 'Version antérieure', en: 'Superseded version', tone: 'neutral', icon: 'history' },
  None: { fr: 'Aucune version faisant foi', en: 'No source of truth', tone: 'none', icon: 'document-none' },
};

/** Type de document final (VO DocumentType, code EN = valeur d'enum serveur). */
export type DocumentTypeCode =
  | 'Speech'
  | 'BriefingNote'
  | 'TalkingPoints'
  | 'KeyIssues'
  | 'ContextDocument'
  | 'Biography'
  | 'Other';

export const documentTypeLabels: Record<DocumentTypeCode, BiLabel> = {
  Speech: { fr: 'Discours', en: 'Speech' },
  BriefingNote: { fr: 'Note de briefing', en: 'Briefing Note' },
  TalkingPoints: { fr: 'Éléments de langage', en: 'Talking Points' },
  KeyIssues: { fr: 'Points clés', en: 'Key Issues' },
  ContextDocument: { fr: 'Document de contexte', en: 'Context Document' },
  Biography: { fr: 'Biographie', en: 'Biography' },
  Other: { fr: 'Autre', en: 'Other' },
};

/** Critère de regroupement d'assemblage (VO Grouping). */
export type GroupingCode = 'ByType' | 'ByKeyTopic' | 'ByMeeting' | 'ByDepartment';

export const groupingLabels: Record<GroupingCode, BiLabel> = {
  ByType: { fr: 'Par type', en: 'By type' },
  ByKeyTopic: { fr: 'Par sujet clé', en: 'By key topic' },
  ByMeeting: { fr: 'Par réunion', en: 'By meeting' },
  ByDepartment: { fr: 'Par direction', en: 'By department' },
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

export function sourceOfTruthBadgeLabel(code: string) {
  return sourceOfTruthBadgeLabels[code as SourceOfTruthBadgeCode] ?? sourceOfTruthBadgeLabels.None;
}
export function documentTypeLabel(code: string): BiLabel {
  return documentTypeLabels[code as DocumentTypeCode] ?? { fr: code, en: code };
}
export function groupingLabel(code: string): BiLabel {
  return groupingLabels[code as GroupingCode] ?? { fr: code, en: code };
}
export function confidentialityLabel(code: string) {
  return confidentialityLabels[code as ConfidentialityCode] ?? { fr: code, en: code, tone: 'none' as const };
}
