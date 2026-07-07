import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { createElement } from 'react';
import { AppShell, NAV_GROUPS, NAV_FOOT, activeNavPath } from './AppShell';
import { ProfileProvider, canReadAuditTrail, isAdminRole } from './ProfileContext';

/** Item de nav visible pour un rôle donné (réplique la garde de moindre privilège de l'AppShell). */
function visibleNavPaths(code: Parameters<typeof isAdminRole>[0]): string[] {
  return NAV_GROUPS.flatMap((g) => g.items)
    .filter((it) => (!it.adminOnly || isAdminRole(code)) && (!it.auditOnly || canReadAuditTrail(code)))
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

  it('marque « Administration des accès » comme réservé P07 (adminOnly) et rien d’autre', () => {
    const adminItems = NAV_GROUPS.flatMap((g) => g.items).filter((i) => i.adminOnly);
    expect(adminItems.map((i) => i.path)).toEqual(['/administration']);
  });

  it('marque « Journal d’audit » comme réservé au rôle habilité (auditOnly) et rien d’autre (ADR-022, T-013)', () => {
    const auditItems = NAV_GROUPS.flatMap((g) => g.items).filter((i) => i.auditOnly);
    expect(auditItems.map((i) => i.path)).toEqual(['/audit']);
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
