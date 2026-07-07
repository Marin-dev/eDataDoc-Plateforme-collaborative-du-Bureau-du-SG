// #1 accueil-role (US-002) — Preuve L3/UI (rendu SSR, react-dom/server) de l'accueil ROLE-AWARE.
// Refonte UI (ADR-024) : plus aucun @fluentui à l'exécution — le rendu SSR ne dépend plus de
// FluentProvider (calqué sur le pilote MissionWorkspace.test.tsx). On prouve, PAR RÔLE :
//  - le MONTAGE role-aware (salutation + état Chargement / skeleton) pour P03 et P05 ;
//  - l'onboarding (état Vide) role-aware : phrase de valeur + CTA du rôle (masqué, jamais grisé) ;
//  - la liste priorisée (état Succès) : « En retard » dérivé serveur + statut doublé d'un libellé (R3).
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { HomeDashboard, HomeTaskTable, OnboardCard } from './HomeDashboard';
import { homeRoleContent } from './homeContent';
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

describe('#1 · Accueil role-aware — état Vide / Onboarding (CTA varie par rôle)', () => {
  it('P03 : phrase de valeur + CTA « Créer une mission » (jamais un cul-de-sac)', () => {
    const html = render(<OnboardCard content={homeRoleContent('P03')} onNavigate={() => {}} />);
    expect(html).toContain('Préparez une mission complète sans quitter l’outil.');
    expect(html).toContain('Créer une mission');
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
