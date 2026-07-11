import { test, expect, type Page } from '@playwright/test';

// ─────────────────────────────────────────────────────────────────────────────
// US-008 — Preuve L3/UI (navigateur réel) : navigation filtrée par rôle, ZÉRO CUL-DE-SAC.
// Contre le vrai front (Vite :5173) + host .NET (:5000, NonProduction) — pas un mock, pas du SSR.
//
//  1. P02 (Management SG) NE VOIT PLUS « Suivi des demandes » ni « Request Centre » dans la nav
//     (défaut corrigé — R5 : masquer, pas afficher-puis-refuser).
//  2. P04 (Contributeur) VOIT « Request Centre » (sa porte d'entrée légitime).
//  3. Accès DIRECT (URL forcée) à /suivi-demandes en P02 → REDIRECTION SÛRE vers l'accueil (pas le mur
//     serveur affiché après clic). La garde serveur reste l'autorité ; l'UI ne propose plus la porte qui claque.
//  4. La projection serveur GET /api/v1/access/my-routes reflète la table (P02 : ni /request-centre ni /suivi-demandes).
//
// Le profil simulé (US-001) pilote le rôle (cookie x-sim-profile + localStorage, borné NonProduction).
// ─────────────────────────────────────────────────────────────────────────────

const PROFILE_COOKIE = 'x-sim-profile';

async function useProfile(page: Page, code: string): Promise<void> {
  await page.context().addCookies([
    { name: PROFILE_COOKIE, value: code, url: 'http://localhost:5173', sameSite: 'Lax' },
  ]);
  await page.addInitScript(
    ([key, value]) => window.localStorage.setItem(key, value),
    ['edatadoc.simProfile', code],
  );
}

test.describe('US-008 · Navigation filtrée par rôle (zéro cul-de-sac) — L3/UI contre le back local', () => {
  test('P02 : la nav ne rend NI « Suivi des demandes » NI « Request Centre » (défaut corrigé)', async ({ page }) => {
    await useProfile(page, 'P02'); // Management SG
    await page.goto('/#/');
    // Le shell est monté (jamais un cadre blanc).
    await expect(page.locator('#app-nav')).toBeVisible();
    // Rubriques réservées NON rendues pour P02 (masquées, pas grisées).
    await expect(page.getByRole('link', { name: /Suivi des demandes/ })).toHaveCount(0);
    await expect(page.getByRole('link', { name: /Request Centre/ })).toHaveCount(0);
    // Ce que P02 DOIT voir (décideur d'engagement) : Invitations & décisions.
    await expect(page.getByRole('link', { name: /Invitations/ })).toBeVisible();
  });

  test('P04 : la nav rend « Request Centre » (porte d’entrée légitime)', async ({ page }) => {
    await useProfile(page, 'P04'); // Contributeur Department
    await page.goto('/#/');
    await expect(page.getByRole('link', { name: /Request Centre/ })).toBeVisible();
    await expect(page.getByRole('link', { name: /Suivi des demandes/ })).toHaveCount(0);
  });

  test('P02 force l’URL /suivi-demandes → redirection SÛRE vers l’accueil (pas le mur serveur)', async ({ page }) => {
    await useProfile(page, 'P02');
    await page.goto('/#/suivi-demandes');
    // Garde de route (US-008) : redirection vers l'accueil, pas l'écran de suivi.
    await expect(page).toHaveURL(/#\/$/);
    await expect(page.getByRole('heading', { name: /Bonjour — Management SG/ })).toBeVisible();
    // Aucune fuite : l'écran « Suivi des demandes » n'est pas rendu.
    await expect(page.getByRole('heading', { name: /^Suivi des demandes$/ })).toHaveCount(0);
  });

  test('Projection serveur GET /api/v1/access/my-routes (P02) exclut /request-centre et /suivi-demandes', async ({ page }) => {
    await useProfile(page, 'P02');
    await page.goto('/#/');
    const routes = await page.evaluate(async () => {
      const res = await fetch('/api/v1/access/my-routes', { credentials: 'include' });
      return (await res.json()) as string[];
    });
    expect(routes).toContain('/invitations');
    expect(routes).not.toContain('/request-centre');
    expect(routes).not.toContain('/suivi-demandes');
    expect(routes).not.toContain('/administration');
  });
});
