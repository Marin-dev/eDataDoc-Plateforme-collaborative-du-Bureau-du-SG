// US-008 — Preuve L3/UI (rendu SSR, react-dom/server) du filtrage de navigation PAR RÔLE dans l'AppShell.
// On PROUVE, contre le vrai composant AppShell (pas un mock), que la SideNav ne rend QUE les rubriques
// ouvertes au rôle courant (masquer, pas griser — R-ACC-06 / R5) et que le DÉFAUT corrigé (Request Centre /
// Suivi des demandes exposés à tous) ne se reproduit plus. Le rôle est piloté par le profil simulé (US-001) :
// on l'injecte via un window.localStorage stubé, que ProfileProvider.readInitial lit au montage.
import { afterEach, describe, expect, it, vi } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { ProfileProvider } from './ProfileContext';
import { AppShell } from './AppShell';

/** Rend la coquille applicative comme si le profil `code` était sélectionné (localStorage simulé). */
function renderShellAs(code: string): string {
  vi.stubGlobal('window', {
    localStorage: { getItem: () => code, setItem: () => {} },
    location: { hash: '' },
    addEventListener: () => {},
    removeEventListener: () => {},
  });
  return renderToStaticMarkup(
    <ProfileProvider>
      <AppShell>{null}</AppShell>
    </ProfileProvider>,
  );
}

afterEach(() => vi.unstubAllGlobals());

describe('US-008 · SideNav filtrée par rôle (SSR) — masquer, pas griser', () => {
  it('P02 (Management SG) : ni « Request Centre » ni « Suivi des demandes » (défaut corrigé)', () => {
    const html = renderShellAs('P02');
    expect(html).not.toContain('Request Centre');
    expect(html).not.toContain('Suivi des demandes');
    expect(html).not.toContain('Audit trail'); // /audit réservé P07
    expect(html).not.toContain('Administration des accès'); // réservé P07
    // Ce que P02 DOIT voir : Invitations (décideur), Calendrier, Recherche, Consultation SG (ReadDocument).
    expect(html).toContain('Invitations');
    expect(html).toContain('Calendrier des missions');
    expect(html).toContain('Recherche');
    expect(html).toContain('Consultation SG (mobile)');
    // US-055 — l'approbateur P02 voit l'entrée « Mes approbations » (inbox des sign-offs à décider).
    expect(html).toContain('Mes approbations');
  });

  it('P06 (Logistique) : aucune rubrique Collaboration ni Invitations (zéro cul-de-sac)', () => {
    const html = renderShellAs('P06');
    expect(html).not.toContain('Request Centre');
    expect(html).not.toContain('Suivi des demandes');
    expect(html).not.toContain('Invitations');
    expect(html).not.toContain('Administration des accès');
    expect(html).toContain('Calendrier des missions');
    expect(html).toContain('Consultation SG (mobile)'); // P06 a ReadDocument
  });

  it('P04 (Contributeur) : voit « Request Centre » (sa porte), pas « Suivi des demandes » ni /m/missions', () => {
    const html = renderShellAs('P04');
    expect(html).toContain('Request Centre');
    expect(html).not.toContain('Suivi des demandes');
    expect(html).not.toContain('Invitations');
    expect(html).not.toContain('Consultation SG (mobile)'); // P04 n'a pas ReadDocument
    expect(html).not.toContain('Knowledge Centre'); // roles{P03,P05}
    expect(html).not.toContain('Mes approbations'); // US-055 — non-approbateur : entrée non rendue (R5)
  });

  it('P07 (Admin) : voit Gouvernance (Audit + Administration), pas Collaboration', () => {
    const html = renderShellAs('P07');
    expect(html).toContain('Administration des accès');
    expect(html).toContain('Audit trail');
    expect(html).not.toContain('Request Centre');
    expect(html).not.toContain('Suivi des demandes');
  });
});
