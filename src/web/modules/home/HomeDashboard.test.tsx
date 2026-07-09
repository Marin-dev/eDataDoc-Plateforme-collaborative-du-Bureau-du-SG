// #1 accueil-role (US-002) — Preuve L3/UI (rendu SSR, react-dom/server) de l'accueil ROLE-AWARE.
// Refonte UI (ADR-024) : plus aucun @fluentui à l'exécution — le rendu SSR ne dépend plus de
// FluentProvider (calqué sur le pilote MissionWorkspace.test.tsx). On prouve, PAR RÔLE :
//  - le MONTAGE role-aware (salutation + état Chargement / skeleton) pour P03 et P05 ;
//  - l'onboarding (état Vide) role-aware : phrase de valeur + CTA du rôle (masqué, jamais grisé) ;
//  - la liste priorisée (état Succès) : « En retard » dérivé serveur + statut doublé d'un libellé (R3).
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { HomeDashboard, HomeTaskTable, OnboardCard, RoleResponsibilitiesBlock } from './HomeDashboard';
import { homeRoleContent, homeRoleContentForPersona } from './homeContent';
import type { DashboardTaskView } from '../requests/requestsApi';
import { makeRequestsApi } from '../requests/_fakes';

function render(node: React.ReactNode): string {
  // React échappe l'apostrophe en &#x27; : on la re-décode pour asserter sur le texte lisible.
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const tasks: DashboardTaskView[] = [
  { sourceId: 'REQ-1', title: 'Contribuer à la note de briefing', origin: 'InputRequest', status: 'Submitted', dueUtc: '2026-08-01T00:00:00Z', overdue: false, classification: 'PublicInternal' },
  { sourceId: 'REQ-2', title: 'Rencontre bilatérale secrète', origin: 'InputRequest', status: 'Pending', dueUtc: '2026-06-01T00:00:00Z', overdue: true, classification: 'Confidential' },
  { sourceId: 'REQ-3', title: 'Dossier ultra sensible du SG', origin: 'InputRequest', status: 'Pending', dueUtc: '2026-06-02T00:00:00Z', overdue: true, classification: 'HighlyConfidential' },
];

describe('#1 · Accueil role-aware — montage & état Chargement (SSR)', () => {
  it('monte l’accueil P03 (salutation + skeleton)', () => {
    const html = render(
      <HomeDashboard api={makeRequestsApi()} roleLabel="Advisor / DSG" content={homeRoleContent('P03')} onNavigate={() => {}} />,
    );
    expect(html).toContain('Bonjour — Advisor / DSG');
    expect(html).toContain('Chargement de vos tâches'); // skeleton, jamais un cadre blanc
  });

  it('monte l’accueil P05 avec la salutation du rôle (role-aware)', () => {
    const html = render(
      <HomeDashboard api={makeRequestsApi()} roleLabel="Support Staff / Coordinateur" content={homeRoleContent('P05')} onNavigate={() => {}} />,
    );
    expect(html).toContain('Bonjour — Support Staff / Coordinateur');
  });
});

describe('US-006 · Cockpit — bloc « Vous êtes [rôle] » + responsabilités (role-aware, SSR)', () => {
  it('P03 (Advisor / DSG) : titre de rôle + responsabilités concrètes + canonique EN (R4)', () => {
    const html = render(<RoleResponsibilitiesBlock roleLabel="Advisor / DSG" content={homeRoleContent('P03')} />);
    expect(html).toContain('Vous êtes');
    expect(html).toContain('Advisor / DSG');
    expect(html).toContain('Vos responsabilités');
    expect(html).toContain('Solliciter les inputs des Directions');
    expect(html).toContain('Pousser la version finale au sign-off');
    expect(html).toContain('Orchestrator (DataDoc pivot)'); // canonique EN en title/aria (bilingue R4)
  });

  it('P02 (Management SG) : responsabilités de décision/approbation, distinctes de P03', () => {
    const html = render(<RoleResponsibilitiesBlock roleLabel="Management SG" content={homeRoleContent('P02')} />);
    expect(html).toContain('Décider de l’engagement sur les invitations');
    expect(html).toContain('Approuver (sign-off) la version finale');
    expect(html).not.toContain('Solliciter les inputs des Directions'); // pas les responsabilités DataDoc
  });

  it('P04 (Contributeur Department) : responsabilités de contribution', () => {
    const html = render(<RoleResponsibilitiesBlock roleLabel="Contributeur Department" content={homeRoleContent('P04')} />);
    expect(html).toContain('Soumettre votre contribution ou déclarer');
    expect(html).toContain('Department Contributor');
  });

  it('le bloc rôle est monté DÈS le chargement de la file (rendu synchrone, non bloqué par les tâches)', () => {
    const html = render(
      <HomeDashboard api={makeRequestsApi()} roleLabel="Advisor / DSG" content={homeRoleContentForPersona('P03')} onNavigate={() => {}} />,
    );
    // Bloc rôle présent EN MÊME TEMPS que le skeleton de la file (états indépendants — NFR US-006).
    expect(html).toContain('Vos responsabilités');
    expect(html).toContain('Chargement de vos tâches');
  });
});

describe('US-006 · Cockpit — raccourcis filtrés par rôle (zéro cul-de-sac, R5)', () => {
  it('P02 : aucun raccourci/CTA vers une route réservée (/request-centre, /suivi-demandes, /administration)', () => {
    const content = homeRoleContentForPersona('P02');
    const paths = [...content.shortcuts.map((s) => s.path), ...(content.primaryCta ? [content.primaryCta.path] : [])];
    for (const forbidden of ['/request-centre', '/suivi-demandes', '/administration', '/audit']) {
      expect(paths, `P02 ne doit pas proposer ${forbidden}`).not.toContain(forbidden);
    }
  });

  it('P04 : les raccourcis pointent Request Centre, jamais Suivi des demandes ni Administration', () => {
    const content = homeRoleContentForPersona('P04');
    const paths = [...content.shortcuts.map((s) => s.path), ...(content.primaryCta ? [content.primaryCta.path] : [])];
    expect(paths).toContain('/request-centre');
    for (const forbidden of ['/suivi-demandes', '/administration', '/invitations']) {
      expect(paths).not.toContain(forbidden);
    }
  });
});

describe('#1 · Accueil role-aware — état Vide / Onboarding (CTA varie par rôle)', () => {
  it('P03 : phrase de valeur + CTA « Créer une mission » (jamais un cul-de-sac)', () => {
    const html = render(<OnboardCard content={homeRoleContent('P03')} onNavigate={() => {}} />);
    expect(html).toContain('Préparez une mission complète sans quitter l’outil.');
    expect(html).toContain('Créer une mission');
  });

  // UR4/W1 — l'état Vide n'est plus une checklist générique à ronds creux : c'est un mini-guide CONCRET
  // « comment ça marche », par persona (piloté par homeContent.ts). On prouve le contenu concret ET
  // l'absence de l'ancien placeholder générique non actionnable.
  it('P03 : mini-guide concret « comment ça marche » (par persona), plus de checklist générique', () => {
    const html = render(<OnboardCard content={homeRoleContent('P03')} onNavigate={() => {}} />);
    expect(html).toContain('Comment ça marche');
    expect(html).toContain('Rattacher l’engagement approuvé'); // étape concrète du rôle DataDoc
    expect(html).toContain('Consolider puis pousser au sign-off');
    // L'ancien placeholder générique non actionnable a disparu.
    expect(html).not.toContain('Choisir votre profil');
    expect(html).not.toContain('Ouvrir votre point d’entrée');
  });

  it('P04 : mini-guide de contribution concret (Request Centre), distinct de P03', () => {
    const html = render(<OnboardCard content={homeRoleContent('P04')} onNavigate={() => {}} />);
    expect(html).toContain('Ouvrir le Request Centre');
    expect(html).toContain('Compléter votre contribution');
    expect(html).not.toContain('Rattacher l’engagement approuvé'); // pas les étapes DataDoc
  });

  it('P05 : CTA « Enregistrer une invitation » (différent de P03 — tranche D4)', () => {
    const html = render(<OnboardCard content={homeRoleContent('P05')} onNavigate={() => {}} />);
    expect(html).toContain('Enregistrer une invitation');
    expect(html).not.toContain('Créer une mission');
  });

  it('P07 : CTA « Gérer les accès » (route /administration)', () => {
    const html = render(<OnboardCard content={homeRoleContent('P07')} onNavigate={() => {}} />);
    expect(html).toContain('Gérer les accès');
  });
});

describe('#1 · Accueil role-aware — liste priorisée (état Succès, SSR)', () => {
  it('rend « En retard » dérivé serveur + statut doublé d’un libellé (R3)', () => {
    const html = render(<HomeTaskTable tasks={tasks} onOpenTask={() => {}} />);
    expect(html).toContain('Contribuer à la note de briefing'); // C0/C1 : titre en clair
    expect(html).toContain('En retard'); // dérivé serveur, jamais couleur seule (badge + libellé)
    expect(html).toContain('Soumis'); // libellé FR du statut Submitted (design-system, jamais recalculé)
  });

  // R-AUDIT-03 (US-002) : un titre C2/C3 n'est JAMAIS rendu en clair sur l'accueil — il est anonymisé
  // en libellé neutre + marqueur de confidentialité (le détail reste sur l'écran dédié, entitlement serveur).
  it('n’affiche AUCUN titre C2/C3 en clair (masquage + marqueur de confidentialité)', () => {
    const html = render(<HomeTaskTable tasks={tasks} onOpenTask={() => {}} />);
    // Les titres confidentiels ne fuient nulle part (ni texte, ni aria-label d’ouverture).
    expect(html).not.toContain('Rencontre bilatérale secrète'); // C2 masqué
    expect(html).not.toContain('Dossier ultra sensible du SG'); // C3 masqué
    // Libellé neutre + marqueurs de confidentialité présents (cohérents avec les autres écrans).
    expect(html).toContain('Élément confidentiel');
    expect(html).toContain('Confidentiel');
    expect(html).toContain('Fortement confidentiel');
  });
});
