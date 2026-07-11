// BC-09 — Mapping type de notification -> libellé FR affiché + canonique EN (DEC-0021).
// R4 (ui-frontend-quality) : les libellés proviennent du design system ; ce mapping matérialise la
// table pour le composant NotificationCenter et NE recalcule PAS de libellé ad hoc à partir de
// contenu métier (R-NOT-01 : seul le TYPE d'événement est affiché, jamais un extrait sensible).

export interface NotificationLabel {
  fr: string; // libellé affiché (FR)
  en: string; // terme canonique (EN) -> tooltip / aria-label
}

export const notificationTypeLabels: Record<string, NotificationLabel> = {
  InputRequestReceived: { fr: 'Demande reçue', en: 'Input request received' },
  ContributionSubmitted: { fr: 'Contribution soumise', en: 'Contribution submitted' },
  RequestDeadlineApproaching: { fr: 'Échéance approchante', en: 'Request deadline approaching' },
  ApprovalGranted: { fr: 'Approbation accordée', en: 'Approval granted' },
  ChangesRequested: { fr: 'Modifications demandées', en: 'Changes requested' },
  ApprovalRejected: { fr: 'Approbation rejetée', en: 'Approval rejected' },
};

export function labelForNotification(typeCode: string): NotificationLabel {
  return notificationTypeLabels[typeCode] ?? { fr: typeCode, en: typeCode };
}
