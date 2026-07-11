// BC-06 — Knowledge Centre : mapping libellé FR affiché + canonique EN (convention bilingue DEC-0021, R4).
// Réutilise `confidentialityLabels` de knowledgeLabels.ts (aucun libellé de statut recalculé — R4/R1). Le ton
// n'est JAMAIS porté par la couleur seule (R3) : toujours doublé du libellé + icône côté composant.

import type { BiLabel } from './knowledgeLabels';
import type { DirectoryEntryKindCode, KnowledgeCategoryCode, WallPostCategoryCode } from './knowledgeCentreApi';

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

// ── O4 — DataDoc Wall + Annuaires : mappings bilingues (FR affiché, EN canonique en tooltip/aria) ─────

/** Catégorie d'une annonce du DataDoc Wall (O4). Le ton n'est jamais couleur seule (R3) : doublé du libellé. */
export const wallCategoryLabels: Record<WallPostCategoryCode, BiLabel & { tone: 'brand' | 'warning' | 'info' }> = {
  Announcement: { fr: 'Annonce', en: 'Announcement', tone: 'brand' },
  Reminder: { fr: 'Rappel', en: 'Reminder', tone: 'warning' },
  Information: { fr: 'Information', en: 'Information', tone: 'info' },
};

export function wallCategoryLabel(code: string): BiLabel & { tone: 'brand' | 'warning' | 'info' } {
  return wallCategoryLabels[code as WallPostCategoryCode] ?? { fr: code, en: code, tone: 'info' };
}

/** Type d'un répertoire (O4). */
export const directoryKindLabels: Record<DirectoryEntryKindCode, BiLabel> = {
  Contact: { fr: 'Contacts', en: 'Contacts' },
  Hotel: { fr: 'Hôtels', en: 'Hotels' },
};

export function directoryKindLabel(code: string): BiLabel {
  return directoryKindLabels[code as DirectoryEntryKindCode] ?? { fr: code, en: code };
}

/** Entités / champs des annuaires (FR affiché, EN canonique) — DEC-0021 / R4. */
export const directoryFieldLabels = {
  wall: { fr: 'DataDoc Wall', en: "Bureau's news wall" },
  directories: { fr: 'Annuaires', en: 'Directories' },
  browse: { fr: 'Parcourir', en: 'Browse' },
  publish: { fr: 'Publier une annonce', en: 'Publish an announcement' },
  manage: { fr: 'Gérer', en: 'Manage' },
  name: { fr: 'Nom', en: 'Name' },
  role: { fr: 'Fonction', en: 'Role / Function' },
  organization: { fr: 'Organisation', en: 'Organization' },
  email: { fr: 'E-mail', en: 'Email' },
  phone: { fr: 'Téléphone', en: 'Phone' },
  city: { fr: 'Ville', en: 'City' },
  country: { fr: 'Pays', en: 'Country' },
  notes: { fr: 'Notes', en: 'Notes' },
  publishedBy: { fr: 'Publiée par', en: 'Published by' },
  publishedAt: { fr: 'Publiée le', en: 'Published at' },
} satisfies Record<string, BiLabel>;
