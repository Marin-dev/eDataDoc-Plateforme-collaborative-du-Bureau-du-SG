// BC-06 — Knowledge Centre : mapping libellé FR affiché + canonique EN (convention bilingue DEC-0021, R4).
// Réutilise `confidentialityLabels` de knowledgeLabels.ts (aucun libellé de statut recalculé — R4/R1). Le ton
// n'est JAMAIS porté par la couleur seule (R3) : toujours doublé du libellé + icône côté composant.

import type { BiLabel } from './knowledgeLabels';
import type { KnowledgeCategoryCode } from './knowledgeCentreApi';

/** Catégorie d'une entrée (US-081) — valeur EN canonique = enum serveur. FR affiché, EN en tooltip/aria (R4). */
export const knowledgeCategoryLabels: Record<KnowledgeCategoryCode, BiLabel> = {
  MissionReport: { fr: 'Rapports de mission', en: 'Mission Reports' },
  Reference: { fr: 'Références', en: 'References' },
  Template: { fr: 'Modèles', en: 'Templates' },
  Guideline: { fr: 'Lignes directrices', en: 'Guidelines' },
  KeyCorporateDocument: { fr: 'Documents corporate clés', en: 'Key Corporate Documents' },
};

export function knowledgeCategoryLabel(code: string): BiLabel {
  return knowledgeCategoryLabels[code as KnowledgeCategoryCode] ?? { fr: code, en: code };
}

/** Entités de domaine du Knowledge Centre (FR affiché, EN canonique) — DEC-0021 / R4. */
export const knowledgeCentreEntityLabels = {
  knowledgeCentre: { fr: 'Knowledge Centre', en: 'Knowledge Centre' },
  reuse: { fr: 'Réutiliser dans une mission', en: 'Reuse in a mission' },
  missionWorkspace: { fr: 'Espace mission', en: 'Mission Workspace' },
  accessProfile: { fr: 'Profil d’accès', en: 'Access Profile' },
  reuseCount: { fr: 'Réutilisations', en: 'Reuse count' },
} satisfies Record<string, BiLabel>;
