import type { PersonaCode } from '../../src/app/ProfileContext';
import { isRouteAllowed } from '../../src/app/routeAccess';

// BC-08/03/02 · transverse — Contenu ROLE-AWARE de l'accueil (#1, accueil-role.md).
//
// Table pure (aucune I/O, aucun composant) mappant le rôle actif -> son point d'entrée : CTA
// principal, phrase de valeur, mini-guide CONCRET « comment ça marche » (par persona, remplace
// l'ancienne checklist générique non actionnable — UR4/W1) et raccourcis de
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

/**
 * Une étape CONCRÈTE du mini-guide « comment ça marche » du rôle (UR4/W1 : remplace la checklist
 * générique à ronds creux). Actionnable et spécifique au persona — jamais un placeholder décoratif.
 */
export interface HomeHowToStep {
  /** Action concrète (impératif court). */
  title: string;
  /** Précision d'une ligne (où / comment). */
  sub: string;
}

/** US-006 — Une responsabilité concrète du rôle dans le cycle mission (libellé FR + canonique EN). */
export interface HomeResponsibility {
  label: string;
  en: string;
}

export interface HomeRoleContent {
  /** US-006 — Terme canonique EN du rôle (bilingue R4 : title/aria du bloc « Vous êtes … »). */
  roleEn: string;
  /** US-006 — Phrase-mission d'une ligne : ce dont le rôle est responsable (dérivée de personas.md). */
  roleSummary: string;
  /** US-006 — Responsabilités explicites du rôle dans le cycle mission (bloc « Vous êtes … »). */
  responsibilities: HomeResponsibility[];
  /** Phrase de valeur (titre de la carte onboarding 1re visite). */
  valueLine: string;
  /** Lead sous la phrase de valeur. */
  onboardLead: string;
  /** Message par défaut sous la salutation quand la liste n'est pas encore chargée / vide. */
  sub: string;
  /** Mini-guide CONCRET « comment ça marche » du rôle (état Vide/onboarding) — 3 étapes actionnables. */
  howItWorks: HomeHowToStep[];
  /** CTA principal du rôle (masqué, pas grisé, si null). */
  primaryCta: HomeCta | null;
  shortcuts: HomeShortcut[];
}

// Raccourcis réutilisables (routes stables de la nav groupée).
const S = {
  calendrier: { label: 'Calendrier des missions', en: 'Missions calendar', path: '/calendrier', group: 'Cycle mission' },
  invitations: { label: 'Invitations & décisions', en: 'Invitations & decisions', path: '/invitations', group: 'Cycle mission' },
  mesApprobations: { label: 'Mes approbations', en: 'My approvals', path: '/mes-approbations', group: 'Sign-off' },
  suivi: { label: 'Suivi des demandes', en: 'Requests tracking', path: '/suivi-demandes', group: 'Collaboration' },
  requestCentre: { label: 'Request Centre', en: 'Request Centre', path: '/request-centre', group: 'Collaboration' },
  recherche: { label: 'Recherche', en: 'Search', path: '/recherche', group: 'Connaissance' },
  administration: { label: 'Administration des accès', en: 'Access administration', path: '/administration', group: 'Gouvernance' },
  audit: { label: 'Journal d’audit', en: 'Audit trail', path: '/audit', group: 'Gouvernance' },
} as const satisfies Record<string, HomeShortcut>;

// Mapping rôle -> contenu d'accueil. Défaut = P03 (pivot DataDoc).
const CONTENT: Record<string, HomeRoleContent> = {
  // P03 — Advisor / DSG (pivot DataDoc) : produit la mission.
  P03: {
    roleEn: 'Orchestrator (DataDoc pivot)',
    roleSummary: 'Vous orchestrez la préparation des missions de bout en bout, du workspace au sign-off.',
    responsibilities: [
      { label: 'Créer et provisionner l’espace de mission', en: 'Create & provision the mission workspace' },
      { label: 'Solliciter les inputs des Directions', en: 'Request inputs from Departments' },
      { label: 'Consolider et assembler les documents', en: 'Consolidate & assemble documents' },
      { label: 'Pousser la version finale au sign-off', en: 'Submit the final version for sign-off' },
    ],
    valueLine: 'Préparez une mission complète sans quitter l’outil.',
    onboardLead: 'Bienvenue. Voici comment démarrer votre première mission de bout en bout.',
    sub: 'Votre tableau de bord personnel — vos tâches prioritaires apparaissent ici.',
    howItWorks: [
      { title: 'Rattacher l’engagement approuvé', sub: 'Depuis une invitation « Engagée », provisionnez l’espace de mission.' },
      { title: 'Demander les inputs aux Directions', sub: 'Un Draft par Direction ciblée, suivi de bout en bout.' },
      { title: 'Consolider puis pousser au sign-off', sub: 'Assemblez la version finale et soumettez-la à l’approbation.' },
    ],
    primaryCta: { label: 'Créer une mission', en: 'Create a mission', path: '/missions/nouvelle', hint: 'Provisionnez un espace de mission depuis un engagement approuvé.' },
    shortcuts: [S.calendrier, S.invitations, S.suivi],
  },
  // P05 — Support / Coordinateur : suit et relance.
  P05: {
    roleEn: 'Office Coordinator',
    roleSummary: 'Vous assurez le suivi opérationnel des demandes, décisions et relances du bureau.',
    responsibilities: [
      { label: 'Enregistrer les invitations reçues', en: 'Register incoming invitations' },
      { label: 'Suivre l’état des demandes et relancer', en: 'Track requests & follow up' },
      { label: 'Tracer les décisions d’engagement', en: 'Trace engagement decisions' },
    ],
    valueLine: 'Fini le suivi Excel : l’état de chaque demande en un coup d’œil.',
    onboardLead: 'Bienvenue. Enregistrez une invitation et suivez les relances au même endroit.',
    sub: 'Vos invitations à enregistrer et vos relances de demandes apparaissent ici.',
    howItWorks: [
      { title: 'Enregistrer une invitation reçue', sub: 'Point d’entrée unique et tracé, sans ressaisie Excel.' },
      { title: 'Suivre les demandes en cours', sub: 'Repérez ce qui traîne et relancez au bon moment.' },
      { title: 'Consulter le calendrier', sub: 'Anticipez les échéances des missions à venir.' },
    ],
    primaryCta: { label: 'Enregistrer une invitation', en: 'Register an invitation', path: '/invitations/nouvelle', hint: 'Saisissez une invitation reçue — point d’entrée unique et tracé.' },
    shortcuts: [S.invitations, S.suivi, S.calendrier],
  },
  // P02 — Management SG : décide les engagements et signe.
  P02: {
    roleEn: 'SG Management (sign-off)',
    roleSummary: 'Vous arbitrez l’engagement des invitations et approuvez la version finale avant transmission.',
    responsibilities: [
      { label: 'Décider de l’engagement sur les invitations', en: 'Decide engagement on invitations' },
      { label: 'Approuver (sign-off) la version finale', en: 'Approve the final version (sign-off)' },
      { label: 'Suivre les décisions et statuts consolidés', en: 'Track consolidated decisions & statuses' },
    ],
    valueLine: 'Vos décisions d’engagement, réunies au même endroit.',
    onboardLead: 'Bienvenue. Les invitations en attente de décision apparaîtront ici.',
    sub: 'Les engagements en attente de votre décision apparaissent ici.',
    howItWorks: [
      { title: 'Ouvrir une invitation en attente', sub: 'Depuis « Invitations & décisions », consultez le contexte.' },
      { title: 'Décider de l’engagement', sub: 'Approuvez ou déclinez : la décision est tracée.' },
      { title: 'Approuver la version finale', sub: 'Signez (sign-off) le dossier avant sa transmission.' },
    ],
    primaryCta: { label: 'Décider un engagement', en: 'Decide an engagement', path: '/invitations', hint: 'Approuvez ou déclinez les invitations en attente de décision.' },
    // US-055 — « Mes approbations » (sign-offs en attente de décision) est un raccourci d'accueil pour P02.
    // Filtré par la table routeAccess (rendu seulement si la route est ouverte au rôle — masqué sinon, R5).
    shortcuts: [S.mesApprobations, S.invitations, S.calendrier],
  },
  // P04 — Contributeur Department : complète et soumet ses contributions.
  P04: {
    roleEn: 'Department Contributor',
    roleSummary: 'Vous fournissez les inputs demandés à votre Direction, simplement et de façon tracée.',
    responsibilities: [
      { label: 'Compléter les demandes d’inputs de votre Direction', en: 'Complete input requests for your Department' },
      { label: 'Soumettre votre contribution ou déclarer « sans input »', en: 'Submit your contribution or declare “no inputs”' },
      { label: 'Suivre la prise en compte de votre contribution', en: 'Track that your contribution was used' },
    ],
    valueLine: 'Vos contributions demandées, claires et suivies.',
    onboardLead: 'Bienvenue. Les demandes d’inputs adressées à votre Direction apparaîtront ici.',
    sub: 'Les demandes d’inputs adressées à votre Direction apparaissent ici.',
    howItWorks: [
      { title: 'Ouvrir le Request Centre', sub: 'Vos demandes d’inputs y sont regroupées et priorisées.' },
      { title: 'Compléter votre contribution', sub: 'Renseignez les inputs, ou déclarez « sans input » si rien à fournir.' },
      { title: 'Soumettre', sub: 'Votre contribution est tracée et sa prise en compte est suivie.' },
    ],
    primaryCta: { label: 'Voir mes demandes', en: 'Open Request Centre', path: '/request-centre', hint: 'Complétez et soumettez les contributions demandées à votre Direction.' },
    shortcuts: [S.requestCentre, S.recherche],
  },
  // P06 — Staff logistique (Protocol / RH / Finance) : rattache la logistique, cloisonnée par domaine.
  P06: {
    roleEn: 'Specialised Logistics',
    roleSummary: 'Vous rattachez vos éléments de logistique aux missions de votre domaine, en périmètre cloisonné.',
    responsibilities: [
      { label: 'Rattacher vos éléments de logistique à la mission', en: 'Attach your logistics materials to the mission' },
      { label: 'Consulter les missions de votre domaine', en: 'Browse missions in your domain' },
      { label: 'Rester dans le cloisonnement de votre périmètre', en: 'Stay within your compartment' },
    ],
    valueLine: 'Votre logistique de mission, cloisonnée par domaine.',
    onboardLead: 'Bienvenue. Consultez les missions et rattachez vos éléments de logistique.',
    sub: 'Les missions concernées par votre domaine apparaissent au calendrier.',
    howItWorks: [
      { title: 'Ouvrir le calendrier des missions', sub: 'Repérez les missions qui concernent votre domaine.' },
      { title: 'Ouvrir une mission concernée', sub: 'Dans votre périmètre cloisonné — rien d’autre n’est visible.' },
      { title: 'Rattacher votre logistique', sub: 'Ajoutez vos éléments (Protocol / RH / Finance) à la mission.' },
    ],
    primaryCta: { label: 'Voir le calendrier', en: 'Open missions calendar', path: '/calendrier', hint: 'Consultez les missions et rattachez vos éléments de logistique.' },
    shortcuts: [S.calendrier],
  },
  // P07 — Administrateur eDataDoc : gouvernance des accès + traçabilité.
  P07: {
    roleEn: 'Platform Administrator',
    roleSummary: 'Vous gouvernez les accès, le cloisonnement, le sign-off et la publication des mission reports.',
    responsibilities: [
      { label: 'Attribuer et contrôler les accès', en: 'Grant & control access' },
      { label: 'Configurer le cloisonnement et le sign-off', en: 'Configure confidentiality & sign-off' },
      { label: 'Publier / dépublier les mission reports', en: 'Publish / unpublish mission reports' },
      { label: 'Consulter le journal d’audit', en: 'Review the audit trail' },
    ],
    valueLine: 'Gouvernance des accès et traçabilité en un coup d’œil.',
    onboardLead: 'Bienvenue. Administrez les profils, le cloisonnement et le sign-off.',
    sub: 'Vos actions d’administration et le journal d’audit sont accessibles ci-contre.',
    howItWorks: [
      { title: 'Ouvrir l’administration des accès', sub: 'Profils, cloisonnement et profondeur de sign-off.' },
      { title: 'Attribuer et contrôler les habilitations', sub: 'Chaque changement d’accès est journalisé.' },
      { title: 'Consulter le journal d’audit', sub: 'Vérifiez la traçabilité des actions sensibles.' },
    ],
    primaryCta: { label: 'Gérer les accès', en: 'Manage access', path: '/administration', hint: 'Administrez les profils, le cloisonnement et la profondeur de sign-off.' },
    shortcuts: [S.administration, S.audit, S.calendrier],
  },
  // P01 — Secrétaire Général : consultation dédiée MOBILE. Le wrapper redirige vers /m/missions ;
  // ce contenu ne sert que de repli si la redirection n'a pas encore eu lieu.
  P01: {
    roleEn: 'Secretary General (mobile)',
    roleSummary: 'Vous consultez les dossiers finaux de vos missions, dans leur version faisant foi.',
    responsibilities: [
      { label: 'Consulter les dossiers finaux de vos missions', en: 'Consult the final mission packages' },
      { label: 'Accéder à la version faisant foi, à jour', en: 'Access the current source-of-truth version' },
    ],
    valueLine: 'Vos dossiers de mission, prêts à consulter.',
    onboardLead: 'Bienvenue. Votre consultation est optimisée pour le mobile.',
    sub: 'Votre consultation des dossiers finaux est optimisée pour le mobile.',
    howItWorks: [
      { title: 'Ouvrir la consultation mobile', sub: 'Une interface optimisée pour votre usage en déplacement.' },
      { title: 'Choisir une mission', sub: 'Accédez au dossier final de la mission voulue.' },
      { title: 'Lire la version faisant foi', sub: 'Toujours la version de référence, à jour.' },
    ],
    primaryCta: { label: 'Ouvrir la consultation mobile', en: 'Open mobile consultation', path: '/m/missions', hint: 'Consultez les dossiers finaux de vos missions (lecture seule).' },
    shortcuts: [S.calendrier],
  },
};

/** Contenu d'accueil du rôle actif. Défaut fail-safe = P03 (pivot) si le code est inconnu. */
export function homeRoleContent(code: string): HomeRoleContent {
  return CONTENT[code] ?? CONTENT.P03;
}

/**
 * US-008 / ADR-031 — Contenu d'accueil FILTRÉ « zéro cul-de-sac ». Applique la MÊME table rôle → route
 * (routeAccess) que la SideNav aux raccourcis ET au CTA principal : un point d'entrée vers une route non
 * ouverte au rôle est MASQUÉ (raccourci retiré, CTA null — jamais grisé-puis-refusé, R5). Défense en
 * profondeur : même si la table de contenu ci-dessus contenait un raccourci mal ciblé, il ne serait pas rendu.
 */
export function homeRoleContentForPersona(code: PersonaCode): HomeRoleContent {
  const base = homeRoleContent(code);
  return {
    ...base,
    shortcuts: base.shortcuts.filter((s) => isRouteAllowed(code, s.path)),
    primaryCta: base.primaryCta && isRouteAllowed(code, base.primaryCta.path) ? base.primaryCta : null,
  };
}
