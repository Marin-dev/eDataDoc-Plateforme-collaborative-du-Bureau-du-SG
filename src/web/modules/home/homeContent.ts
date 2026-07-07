// BC-08/03/02 · transverse — Contenu ROLE-AWARE de l'accueil (#1, accueil-role.md).
//
// Table pure (aucune I/O, aucun composant) mappant le rôle actif -> son point d'entrée : CTA
// principal, phrase de valeur (onboarding 1re visite), checklist de démarrage et raccourcis de
// section. Le mapping matérialise design-brief-export.md §1.3 (accueil PAR RÔLE) et la tranche
// D4 (P03 produit ≠ P05 suit). AUCUNE décision d'accès ici : le cloisonnement réel du contenu
// (« Mes tâches ») reste appliqué CÔTÉ SERVEUR (R-ACC-06) ; ce fichier ne fait que choisir des
// libellés et des routes. Le rôle vient de ProfileContext (cookie x-sim-profile, résolu serveur).

export interface HomeCta {
  /** Libellé FR affiché. */
  label: string;
  /** Terme/action canonique EN (bilingue, title/aria). */
  en: string;
  /** Route interne cible (hash-router). */
  path: string;
  /** Explication courte sous le CTA. */
  hint: string;
}

export interface HomeShortcut {
  label: string;
  en: string;
  path: string;
  /** Section de nav d'appartenance (affichée en sous-libellé). */
  group: string;
}

export interface HomeChecklistItem {
  title: string;
  sub: string;
  done: boolean;
}

export interface HomeRoleContent {
  /** Phrase de valeur (titre de la carte onboarding 1re visite). */
  valueLine: string;
  /** Lead sous la phrase de valeur. */
  onboardLead: string;
  /** Message par défaut sous la salutation quand la liste n'est pas encore chargée / vide. */
  sub: string;
  checklist: HomeChecklistItem[];
  /** CTA principal du rôle (masqué, pas grisé, si null). */
  primaryCta: HomeCta | null;
  shortcuts: HomeShortcut[];
}

// Raccourcis réutilisables (routes stables de la nav groupée).
const S = {
  calendrier: { label: 'Calendrier des missions', en: 'Missions calendar', path: '/calendrier', group: 'Cycle mission' },
  invitations: { label: 'Invitations & décisions', en: 'Invitations & decisions', path: '/invitations', group: 'Cycle mission' },
  suivi: { label: 'Suivi des demandes', en: 'Requests tracking', path: '/suivi-demandes', group: 'Collaboration' },
  requestCentre: { label: 'Request Centre', en: 'Request Centre', path: '/request-centre', group: 'Collaboration' },
  recherche: { label: 'Recherche', en: 'Search', path: '/recherche', group: 'Connaissance' },
  administration: { label: 'Administration des accès', en: 'Access administration', path: '/administration', group: 'Gouvernance' },
  audit: { label: 'Journal d’audit', en: 'Audit trail', path: '/audit', group: 'Gouvernance' },
} as const satisfies Record<string, HomeShortcut>;

// Checklist générique de démarrage (rôles sans parcours produit dédié).
const GENERIC_CHECKLIST: HomeChecklistItem[] = [
  { title: 'Choisir votre profil', sub: 'Le contenu s’adapte à votre rôle', done: true },
  { title: 'Ouvrir votre point d’entrée', sub: 'Via l’action prioritaire ci-contre', done: false },
  { title: 'Suivre vos tâches', sub: 'Elles apparaîtront ici dès qu’il y en a', done: false },
];

// Mapping rôle -> contenu d'accueil. Défaut = P03 (pivot DataDoc).
const CONTENT: Record<string, HomeRoleContent> = {
  // P03 — Advisor / DSG (pivot DataDoc) : produit la mission.
  P03: {
    valueLine: 'Préparez une mission complète sans quitter l’outil.',
    onboardLead: 'Bienvenue. Voici comment démarrer votre première mission de bout en bout.',
    sub: 'Votre tableau de bord personnel — vos tâches prioritaires apparaissent ici.',
    checklist: [
      { title: 'Définir le périmètre', sub: 'Type de mission, dates, confidentialité', done: true },
      { title: 'Rattacher l’engagement approuvé', sub: 'Depuis une invitation « Engagée »', done: false },
      { title: 'Demander les inputs aux Directions', sub: 'Un Draft par Direction ciblée', done: false },
    ],
    primaryCta: { label: 'Créer une mission', en: 'Create a mission', path: '/missions/nouvelle', hint: 'Provisionnez un espace de mission depuis un engagement approuvé.' },
    shortcuts: [S.calendrier, S.invitations, S.suivi],
  },
  // P05 — Support / Coordinateur : suit et relance.
  P05: {
    valueLine: 'Fini le suivi Excel : l’état de chaque demande en un coup d’œil.',
    onboardLead: 'Bienvenue. Enregistrez une invitation et suivez les relances au même endroit.',
    sub: 'Vos invitations à enregistrer et vos relances de demandes apparaissent ici.',
    checklist: [
      { title: 'Enregistrer une invitation', sub: 'Point d’entrée unique et tracé', done: true },
      { title: 'Suivre les demandes en cours', sub: 'Relancez au bon moment', done: false },
      { title: 'Consulter le calendrier', sub: 'Anticipez les échéances', done: false },
    ],
    primaryCta: { label: 'Enregistrer une invitation', en: 'Register an invitation', path: '/invitations/nouvelle', hint: 'Saisissez une invitation reçue — point d’entrée unique et tracé.' },
    shortcuts: [S.invitations, S.suivi, S.calendrier],
  },
  // P02 — Management SG : décide les engagements et signe.
  P02: {
    valueLine: 'Vos décisions d’engagement, réunies au même endroit.',
    onboardLead: 'Bienvenue. Les invitations en attente de décision apparaîtront ici.',
    sub: 'Les engagements en attente de votre décision apparaissent ici.',
    checklist: GENERIC_CHECKLIST,
    primaryCta: { label: 'Décider un engagement', en: 'Decide an engagement', path: '/invitations', hint: 'Approuvez ou déclinez les invitations en attente de décision.' },
    shortcuts: [S.invitations, S.calendrier],
  },
  // P04 — Contributeur Department : complète et soumet ses contributions.
  P04: {
    valueLine: 'Vos contributions demandées, claires et suivies.',
    onboardLead: 'Bienvenue. Les demandes d’inputs adressées à votre Direction apparaîtront ici.',
    sub: 'Les demandes d’inputs adressées à votre Direction apparaissent ici.',
    checklist: GENERIC_CHECKLIST,
    primaryCta: { label: 'Voir mes demandes', en: 'Open Request Centre', path: '/request-centre', hint: 'Complétez et soumettez les contributions demandées à votre Direction.' },
    shortcuts: [S.requestCentre, S.recherche],
  },
  // P06 — Staff logistique (Protocol / RH / Finance) : rattache la logistique, cloisonnée par domaine.
  P06: {
    valueLine: 'Votre logistique de mission, cloisonnée par domaine.',
    onboardLead: 'Bienvenue. Consultez les missions et rattachez vos éléments de logistique.',
    sub: 'Les missions concernées par votre domaine apparaissent au calendrier.',
    checklist: GENERIC_CHECKLIST,
    primaryCta: { label: 'Voir le calendrier', en: 'Open missions calendar', path: '/calendrier', hint: 'Consultez les missions et rattachez vos éléments de logistique.' },
    shortcuts: [S.calendrier],
  },
  // P07 — Administrateur eDataDoc : gouvernance des accès + traçabilité.
  P07: {
    valueLine: 'Gouvernance des accès et traçabilité en un coup d’œil.',
    onboardLead: 'Bienvenue. Administrez les profils, le cloisonnement et le sign-off.',
    sub: 'Vos actions d’administration et le journal d’audit sont accessibles ci-contre.',
    checklist: GENERIC_CHECKLIST,
    primaryCta: { label: 'Gérer les accès', en: 'Manage access', path: '/administration', hint: 'Administrez les profils, le cloisonnement et la profondeur de sign-off.' },
    shortcuts: [S.administration, S.audit, S.calendrier],
  },
  // P01 — Secrétaire Général : consultation dédiée MOBILE. Le wrapper redirige vers /m/missions ;
  // ce contenu ne sert que de repli si la redirection n'a pas encore eu lieu.
  P01: {
    valueLine: 'Vos dossiers de mission, prêts à consulter.',
    onboardLead: 'Bienvenue. Votre consultation est optimisée pour le mobile.',
    sub: 'Votre consultation des dossiers finaux est optimisée pour le mobile.',
    checklist: GENERIC_CHECKLIST,
    primaryCta: { label: 'Ouvrir la consultation mobile', en: 'Open mobile consultation', path: '/m/missions', hint: 'Consultez les dossiers finaux de vos missions (lecture seule).' },
    shortcuts: [S.calendrier],
  },
};

/** Contenu d'accueil du rôle actif. Défaut fail-safe = P03 (pivot) si le code est inconnu. */
export function homeRoleContent(code: string): HomeRoleContent {
  return CONTENT[code] ?? CONTENT.P03;
}
