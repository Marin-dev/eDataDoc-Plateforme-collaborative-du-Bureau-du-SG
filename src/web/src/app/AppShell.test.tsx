import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { createElement } from 'react';
import { AppShell, NAV_GROUPS, NAV_FOOT, activeNavPath } from './AppShell';
import { ProfileProvider } from './ProfileContext';
import type { PersonaCode } from './ProfileContext';
import { isRouteAllowed } from './routeAccess';

/** Item de nav visible pour un rôle donné (réplique la garde de moindre privilège de l'AppShell — US-008). */
function visibleNavPaths(code: PersonaCode): string[] {
  return NAV_GROUPS.flatMap((g) => g.items)
    .filter((it) => isRouteAllowed(code, it.path))
    .map((i) => i.path);
}

// Preuve L3/UI (niveau A, SSR react-dom/server) de la Vague 0 : le SOCLE monte réellement — AppShell
// à NAV GROUPÉE en 5 sections + bannière permanente « Mode simulé » + landmark #main. On prouve aussi
// le modèle de nav de façon déterministe (conditionnement Admin P07, séparation Recherche/KC).

function renderShell(): string {
  return renderToStaticMarkup(
    createElement(ProfileProvider, null, createElement(AppShell, null, createElement('p', null, 'contenu'))),
  );
}

describe('AppShell — socle à navigation groupée (Vague 0)', () => {
  it('monte le shell avec la bannière permanente « Mode simulé » et le skip link', () => {
    const html = renderShell();
    expect(html).toContain('Mode simulé');
    expect(html).toContain('Aller au contenu principal');
    expect(html).toContain('id="main"');
    expect(html).toContain('class="shell"');
  });

  it('rend les sections accessibles au rôle courant (P03 par défaut) — titres non cliquables', () => {
    const html = renderShell();
    // Pour P03, les 4 premières sections ont des items visibles ; « Gouvernance » ne contient que des
    // items réservés (/audit auditOnly + /administration adminOnly) → section entière NON rendue
    // (pas d'en-tête de section vide, cohérent avec « hide, don't disable » — R5 / ADR-022 / R-ACC-06).
    for (const label of ['Mon espace', 'Cycle mission', 'Collaboration', 'Connaissance']) {
      expect(html, `section ${label}`).toContain(label);
    }
    expect(html, 'Gouvernance masquée pour P03').not.toContain('Gouvernance');
    // Les titres de section sont des <p class="grouplabel">, pas des liens.
    expect(html).toContain('class="grouplabel"');
  });

  it('sépare nettement Recherche (BC-07) et Knowledge Centre (BC-06) — plus de libellé combiné', () => {
    const html = renderShell();
    expect(html).toContain('href="#/recherche"');
    expect(html).toContain('href="#/knowledge-centre"');
    expect(html).not.toContain('Recherche &amp; Knowledge Centre');
    expect(html).not.toContain('Recherche & Knowledge Centre');
  });

  it('ne rend PAS « Administration des accès » pour un rôle non habilité (P03 par défaut, R-ACC-06)', () => {
    const html = renderShell();
    expect(html).not.toContain('Administration des accès');
    expect(html).not.toContain('href="#/administration"');
  });

  it('ne rend PAS « Journal d’audit » pour un rôle non habilité (P03 par défaut, ADR-022)', () => {
    const html = renderShell();
    expect(html).not.toContain('Journal d’audit');
    expect(html).not.toContain('href="#/audit"');
  });
});

describe('AppShell — modèle de navigation (déterministe)', () => {
  it('déclare exactement 5 sections dans l’ordre attendu', () => {
    expect(NAV_GROUPS.map((g) => g.label)).toEqual([
      'Mon espace',
      'Cycle mission',
      'Collaboration',
      'Connaissance',
      'Gouvernance',
    ]);
  });

  it('réserve « Administration des accès » à P07 via la table rôle → route (US-008)', () => {
    for (const code of ['P01', 'P02', 'P03', 'P04', 'P05', 'P06'] as PersonaCode[]) {
      expect(visibleNavPaths(code)).not.toContain('/administration');
    }
    expect(visibleNavPaths('P07')).toContain('/administration');
  });

  it('réserve « Journal d’audit » au rôle habilité (P07 au MVP) via la table rôle → route (ADR-022)', () => {
    for (const code of ['P01', 'P02', 'P03', 'P04', 'P05', 'P06'] as PersonaCode[]) {
      expect(visibleNavPaths(code)).not.toContain('/audit');
    }
    expect(visibleNavPaths('P07')).toContain('/audit');
  });

  it('ne rend PLUS « Request Centre » / « Suivi des demandes » à tous les rôles (défaut US-008 corrigé)', () => {
    // Constat corrigé : /request-centre réservé P04 ; /suivi-demandes réservé P03/P05.
    for (const code of ['P01', 'P02', 'P06', 'P07'] as PersonaCode[]) {
      expect(visibleNavPaths(code)).not.toContain('/request-centre');
      expect(visibleNavPaths(code)).not.toContain('/suivi-demandes');
    }
    expect(visibleNavPaths('P04')).toContain('/request-centre');
    expect(visibleNavPaths('P03')).toContain('/suivi-demandes');
  });

  it('rend /audit et /administration pour P07, et NI l’un NI l’autre pour un rôle non habilité (P04)', () => {
    const p07 = visibleNavPaths('P07');
    expect(p07).toContain('/audit');
    expect(p07).toContain('/administration');
    const p04 = visibleNavPaths('P04');
    expect(p04).not.toContain('/audit');
    expect(p04).not.toContain('/administration');
  });

  it('expose Recherche et Knowledge Centre comme deux items distincts de la section Connaissance', () => {
    const connaissance = NAV_GROUPS.find((g) => g.label === 'Connaissance');
    expect(connaissance?.items.map((i) => i.path)).toEqual(['/recherche', '/knowledge-centre']);
    // Aucun item ne porte le libellé combiné.
    const allLabels = [...NAV_GROUPS.flatMap((g) => g.items), ...NAV_FOOT].map((i) => i.label);
    expect(allLabels).not.toContain('Recherche & Knowledge Centre');
  });

  it('activeNavPath retourne le plus long préfixe correspondant (conservé de l’ancien AppShell)', () => {
    expect(activeNavPath('/')).toBe('/');
    expect(activeNavPath('/missions/M-1')).toBe('/'); // aucun item /missions en nav → accueil
    expect(activeNavPath('/knowledge-centre')).toBe('/knowledge-centre');
    expect(activeNavPath('/recherche')).toBe('/recherche');
    expect(activeNavPath('/request-centre/abc')).toBe('/request-centre');
  });
});
