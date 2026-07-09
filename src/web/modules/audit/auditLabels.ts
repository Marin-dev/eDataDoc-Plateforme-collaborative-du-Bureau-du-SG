// BC-10 — Mapping type d'événement -> libellé FR affiché + canonique EN (DEC-0021).
// R4 (ui-frontend-quality) : les libellés d'états/entités proviennent du design system ;
// ce mapping matérialise la table du design-system pour le composant AuditTrail et NE
// recalcule pas de libellé ad hoc. À terme, aligner sur la source unique du design-system.

export interface AuditLabel {
  fr: string; // libellé affiché (FR)
  en: string; // terme canonique (EN) -> tooltip / aria-label
}

export const auditEventLabels: Record<string, AuditLabel> = {
  MissionStatusChanged: { fr: 'Changement de statut de mission', en: 'Mission status changed' },
  ApprovalGranted: { fr: 'Approbation accordée', en: 'Approval granted' },
  ChangesRequested: { fr: 'Modifications demandées', en: 'Changes requested' },
  ApprovalRejected: { fr: 'Approbation rejetée', en: 'Approval rejected' },
  MissionReportPublished: { fr: 'Rapport de mission publié', en: 'Mission report published' },
  MissionReportUnpublished: { fr: 'Rapport de mission dépublié', en: 'Mission report unpublished' },
  RetentionPurgeExecuted: { fr: 'Purge de rétention exécutée', en: 'Retention purge executed' },
  // Complétion vs le catalogue fermé serveur (AuditEventType.cs, DEC-0073/DEC-0082) : ces 5 types étaient
  // produits par les modules mais non mappés côté front, retombant sur le code EN brut. Bilingue R4 (FR affiché).
  EngagementDecisionRecorded: { fr: "Décision d'engagement enregistrée", en: 'Engagement decision recorded' },
  MeetingAdded: { fr: 'Réunion ajoutée', en: 'Meeting added' },
  ApprovalRequested: { fr: "Demande d'approbation soumise", en: 'Approval requested' },
  ParticipationRequestSubmitted: { fr: 'Demande de participation soumise', en: 'Participation request submitted' },
  ParticipationDecisionRecorded: { fr: 'Décision de participation enregistrée', en: 'Participation decision recorded' },
};

export function labelFor(eventTypeCode: string): AuditLabel {
  return auditEventLabels[eventTypeCode] ?? { fr: eventTypeCode, en: eventTypeCode };
}

// ---- Statut canonique résultant (colonne « Statut » de la maquette) ---------------
// R3/R4 : jamais couleur seule (le StatusBadge fondation porte point + libellé FR + title EN) et
// aucun libellé recalculé inline. `tone` reprend les tons de la fondation StatusBadge
// (info | warning | success | danger | neutral). Mapping figé, dérivé du design-system.
type BadgeTone = 'info' | 'warning' | 'success' | 'danger' | 'neutral';

export interface AuditStatus {
  fr: string; // libellé affiché (FR)
  en: string; // terme canonique EN → title
  tone: BadgeTone;
}

const auditEventStatuses: Record<string, AuditStatus> = {
  MissionStatusChanged: { fr: 'Enregistré', en: 'Recorded', tone: 'info' },
  ApprovalGranted: { fr: 'Approuvé', en: 'Approved', tone: 'success' },
  ChangesRequested: { fr: 'Modifications demandées', en: 'Changes requested', tone: 'warning' },
  ApprovalRejected: { fr: 'Rejeté', en: 'Rejected', tone: 'danger' },
  MissionReportPublished: { fr: 'Publié', en: 'Published', tone: 'success' },
  MissionReportUnpublished: { fr: 'Dépublié', en: 'Unpublished', tone: 'neutral' },
  RetentionPurgeExecuted: { fr: 'Purge exécutée', en: 'Purge executed', tone: 'neutral' },
  // Tons des 5 types complétés (cf. auditEventLabels) — jamais couleur seule (R3), toujours doublés du libellé.
  EngagementDecisionRecorded: { fr: 'Enregistré', en: 'Recorded', tone: 'info' },
  MeetingAdded: { fr: 'Ajouté', en: 'Added', tone: 'info' },
  ApprovalRequested: { fr: 'Soumis', en: 'Submitted', tone: 'info' },
  ParticipationRequestSubmitted: { fr: 'Soumis', en: 'Submitted', tone: 'info' },
  ParticipationDecisionRecorded: { fr: 'Enregistré', en: 'Recorded', tone: 'info' },
};

export function statusFor(eventTypeCode: string): AuditStatus {
  return auditEventStatuses[eventTypeCode] ?? { fr: 'Enregistré', en: 'Recorded', tone: 'neutral' };
}

// ---- Options de filtre « Type d'événement » (dérivées du catalogue de libellés) ---
// Réutilise les libellés FR ci-dessus — aucun libellé recalculé côté composant.
export interface EventTypeFilter {
  code: string;
  fr: string;
}

export const EVENT_TYPE_FILTERS: EventTypeFilter[] = Object.entries(auditEventLabels).map(
  ([code, label]) => ({ code, fr: label.fr }),
);
