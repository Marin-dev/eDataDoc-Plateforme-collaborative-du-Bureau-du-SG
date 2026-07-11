// F6 — Administration des accès. Mapping libellé FR affiché + canonique EN (convention bilingue
// DEC-0021, R4). Aucun libellé recalculé ad hoc : les rôles, niveaux de confidentialité et presets
// proviennent des enums serveur (valeur EN canonique) ; le FR est l'affichage. Le ton (intent d'un
// badge) n'est JAMAIS la couleur seule (R3) : toujours doublé du libellé + icône côté composant.

export interface BiLabel {
  fr: string; // libellé affiché (FR)
  en: string; // terme canonique (EN) -> tooltip / aria-label
}

/** Rôles (US-090) — valeur EN canonique = enum serveur `Role` (« P07_Admin »…). */
export const roleLabels: Record<string, BiLabel> = {
  P01_SGL: { fr: 'Secrétaire Général', en: 'Secretary General (P01)' },
  P02_SGM: { fr: 'Bureau du SG', en: 'SG Management (P02)' },
  P03_DSG: { fr: 'Advisor / DSG', en: 'Deputy SG (P03)' },
  P04_DEPT: { fr: 'Contributeur Department', en: 'Department Contributor (P04)' },
  P05_Support: { fr: 'Support / Coordinateur', en: 'Office Coordinator (P05)' },
  P06_MissionHRFinance: { fr: 'Mission / Protocole / RH / Finance', en: 'Specialised Logistics (P06)' },
  P07_Admin: { fr: 'Administrateur eDataDoc', en: 'Platform Administrator (P07)' },
};

export function roleLabel(code: string): BiLabel {
  return roleLabels[code] ?? { fr: code, en: code };
}

/** Code de rôle court (« P02 », « P03 »…) tel que porté par les étapes de Sign-off. */
export function shortRoleLabel(code: string): BiLabel {
  // Les étapes de Sign-off portent le préfixe court ; on retrouve le libellé via le rôle complet.
  const full = Object.keys(roleLabels).find((r) => r.startsWith(code + '_'));
  return full ? roleLabels[full] : { fr: code, en: code };
}

/** Niveau de confidentialité (US-091, VO partagé BC-08). Jamais signalé par la couleur seule (R3). */
export type ConfidentialityCode = 'PublicInternal' | 'Confidential' | 'HighlyConfidential';

export const confidentialityLabels: Record<string, BiLabel & { tone: 'none' | 'confidential' | 'highly' }> = {
  PublicInternal: { fr: 'Interne', en: 'Public/Internal (C0/C1)', tone: 'none' },
  Confidential: { fr: 'Confidentiel', en: 'Confidential (C2)', tone: 'confidential' },
  HighlyConfidential: { fr: 'Fortement confidentiel', en: 'Highly confidential (C3)', tone: 'highly' },
};

export function confidentialityLabel(code: string): BiLabel & { tone: 'none' | 'confidential' | 'highly' } {
  return confidentialityLabels[code] ?? { fr: code, en: code, tone: 'none' };
}

/** Preset de profondeur de Sign-off (US-092) — valeur EN canonique = enum serveur `SignOffDepthPreset`. */
export type SignOffPresetCode = 'SingleStepSgm' | 'DsgThenSgm';

export const signOffPresetLabels: Record<SignOffPresetCode, BiLabel & { depth: number }> = {
  SingleStepSgm: { fr: 'Mono-étape (SGM)', en: 'Single step (SGM)', depth: 1 },
  DsgThenSgm: { fr: 'Deux étapes (DSG → SGM)', en: 'DSG then SGM', depth: 2 },
};

/**
 * Portées de Sign-off configurables au MVP (US-092) — données de RÉFÉRENCE (types de document / mission),
 * alignées sur le langage ubiquitaire. Chaque portée a une profondeur EFFECTIVE (défaut mono-étape = 1).
 */
export const signOffScopeOptions: { key: string; fr: string; en: string }[] = [
  { key: 'Speech', fr: 'Discours', en: 'Speech' },
  { key: 'BriefingNote', fr: 'Note de briefing', en: 'Briefing Note' },
  { key: 'TalkingPoints', fr: 'Points de langage', en: 'Talking Points' },
];

/** Entités / onglets de l'écran Administration (FR affiché, EN canonique en tooltip/aria) — DEC-0021. */
export const adminEntityLabels = {
  administration: { fr: 'Administration des accès', en: 'Administration & Access' },
  accessProfile: { fr: 'Profil d’accès', en: 'Access Profile' },
  role: { fr: 'Rôle', en: 'Role' },
  permissionScope: { fr: 'Périmètre', en: 'Permission Scope' },
  // ADR-023 / design-system : l'entité canonique EN « Department » s'affiche « Direction » en UI FR.
  // Le mot anglais brut ne doit jamais être rendu ; il reste porté par title/aria-label (mémoire métier).
  department: { fr: 'Direction', en: 'Department' },
  confidentialityLevel: { fr: 'Niveau de confidentialité', en: 'Confidentiality Level' },
  signOff: { fr: 'Sign-off', en: 'Sign-off' },
  simulatedMode: { fr: 'Mode simulé', en: 'Simulated mode' },
} satisfies Record<string, BiLabel>;
