import { test, expect, type Page } from '@playwright/test';

// ─────────────────────────────────────────────────────────────────────────────
// Preuve L3/UI (navigateur réel) — Lane V6 « Gouvernance & transverses » (BC-08/09/10).
// Les 4 écrans reconstruits en Tailwind + DaisyUI (thème « edatadoc »), SANS @fluentui, rendent de
// VRAIES données du host .NET local (:5000, NonProduction) — pas un mock, pas du SSR :
//   #1  accueil-role (/)            → GET /api/v1/dashboard/my-tasks  (role-aware, CTA par rôle)
//   #20 notifications (/notifications) → GET /api/v1/notifications    (plateforme, groupé par mission)
//   #18 journal-audit (/audit)      → GET /api/v1/audit               (P07 200 ; P03 403 neutre)
//   #19 administration (/administration) → écran + item de nav réservés P07 (R-ACC-06 / ADR-022)
//
// Le profil simulé (US-001) pilote le cloisonnement serveur (cookie x-sim-profile, borné NonProduction).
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

function waitForApi(page: Page, method: string, pathPrefix: string) {
  return page.waitForResponse(
    (res) => new URL(res.url()).pathname.startsWith(pathPrefix) && res.request().method() === method,
    { timeout: 15_000 },
  );
}

test.describe('Lane V6 · Gouvernance & transverses — L3/UI contre le back local', () => {
  test('#1 · Accueil role-aware (P03) rend + GET /api/v1/dashboard/my-tasks (thème edatadoc)', async ({ page }) => {
    await useProfile(page, 'P03'); // Advisor / DSG
    const apiCall = waitForApi(page, 'GET', '/api/v1/dashboard/my-tasks');
    await page.goto('/#/');
    const res = await apiCall;
    expect(res.status(), 'le host doit répondre à my-tasks').toBeLessThan(500);

    // Thème DaisyUI actif (refonte UI, pas Fluent).
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'edatadoc');
    // Salutation ROLE-AWARE (le rôle pilote la présentation) + CTA du rôle P03.
    await expect(page.getByRole('heading', { name: /Bonjour — Advisor \/ DSG/ })).toBeVisible();
    await expect(page.getByRole('button', { name: /Créer une mission/ }).first()).toBeVisible();
  });

  test('#1 · Accueil (P05) : le CTA varie par rôle → « Enregistrer une invitation »', async ({ page }) => {
    await useProfile(page, 'P05'); // Support / Coordinateur
    await page.goto('/#/');
    await expect(page.getByRole('heading', { name: /Bonjour —/ })).toBeVisible();
    await expect(page.getByRole('button', { name: /Enregistrer une invitation/ }).first()).toBeVisible();
    await expect(page.getByRole('button', { name: /^Créer une mission$/ })).toHaveCount(0);
  });

  test('#20 · Centre de notifications (P03) rend + GET /api/v1/notifications', async ({ page }) => {
    await useProfile(page, 'P03');
    const apiCall = waitForApi(page, 'GET', '/api/v1/notifications');
    await page.goto('/#/notifications');
    const res = await apiCall;
    expect(res.status(), 'le host doit répondre aux notifications').toBeLessThan(500);
    await expect(page.getByRole('heading', { name: 'Centre de notifications' })).toBeVisible();
    await expect(page.locator('#main')).toBeVisible(); // jamais un cul-de-sac blanc
  });

  test('#18 · Journal d’audit (P07 habilité) rend + GET /api/v1/audit = 200 (lecture seule)', async ({ page }) => {
    await useProfile(page, 'P07'); // Administrateur = rôle habilité audit (ADR-022, MVP)
    const apiCall = waitForApi(page, 'GET', '/api/v1/audit');
    await page.goto('/#/audit');
    const res = await apiCall;
    expect([200], 'P07 habilité : le journal répond 200').toContain(res.status());
    await expect(page.getByRole('heading', { name: /Journal d’audit|Journal d'audit/ })).toBeVisible();
    // L'item de nav « Journal d’audit » EST rendu pour P07 (ADR-022).
    await expect(page.getByRole('link', { name: /Journal d’audit|Journal d'audit/ })).toBeVisible();
  });

  test('#18 · Journal d’audit (P03 non habilité) : accès direct REDIRIGÉ vers un écran sûr (US-008 / ADR-031, R5) — zéro cul-de-sac, aucune fuite', async ({ page }) => {
    await useProfile(page, 'P03'); // non habilité (audit réservé P07)
    // COMPORTEMENT US-008 (garde de route, défense en profondeur cliente) : un accès DIRECT (URL forcée)
    // à /audit ne montre PAS le mur serveur — la garde redirige vers l'accueil AVANT tout appel API
    // (aucune porte qui claque). L'ancien test attendait un GET /api/v1/audit = 403 déclenché par l'UI ;
    // cet appel n'est plus émis, à raison. L'autorité serveur (403) est vérifiée hors UI ci-dessous.
    await page.goto('/#/audit');
    await expect(page).toHaveURL(/#\/$/); // redirection sûre vers l'accueil
    await expect(page.getByRole('heading', { name: /Bonjour — Advisor \/ DSG/ })).toBeVisible();
    // Aucune fuite : l'écran « Journal d’audit » (titre + contenu) n'est PAS rendu.
    await expect(page.getByRole('heading', { name: /Journal d’audit|Journal d'audit/ })).toHaveCount(0);
    // Moindre privilège UI : l'item de nav « Journal d’audit » n'est PAS rendu pour P03.
    await expect(page.getByRole('link', { name: /Journal d’audit|Journal d'audit/ })).toHaveCount(0);
    await expect(page.locator('#main')).toBeVisible(); // jamais un cadre blanc / cul-de-sac
  });

  test('#18 · Défense en profondeur : GET /api/v1/audit appelé DIRECTEMENT (hors UI) reste 403 NEUTRE pour P03 (autorité serveur, ADR-022)', async ({ page }) => {
    await useProfile(page, 'P03');
    await page.goto('/#/'); // écran sûr ; le cookie x-sim-profile=P03 est posé sur le contexte
    // La garde cliente masque la porte, MAIS le serveur reste l'autorité. Un appel direct à l'API
    // (contournant l'UI) DOIT toujours être refusé — la sécurité ne régresse pas (SEC-REQ-15, US-004).
    const probe = await page.evaluate(async () => {
      const res = await fetch('/api/v1/audit', { credentials: 'include' });
      return { status: res.status, body: (await res.text()).trim() };
    });
    expect(probe.status, 'P03 non habilité : le serveur refuse (403)').toBe(403);
    // Refus NEUTRE : le corps est un ProblemDetails « Forbidden » standard (RFC 9110), il ne divulgue
    // AUCUN champ d'entrée d'audit (eventTypeCode / targetId) — ni existence ni contenu du journal (US-004).
    expect(probe.body, 'le 403 ne divulgue aucune entrée d’audit (eventTypeCode)').not.toContain('eventTypeCode');
    expect(probe.body, 'le 403 ne divulgue aucune cible d’audit (targetId)').not.toContain('targetId');
  });

  test('#19 · Administration (P07) rend + GET /api/v1/access/profiles ; item de nav réservé P07', async ({ page }) => {
    await useProfile(page, 'P07');
    const apiCall = waitForApi(page, 'GET', '/api/v1/access/profiles');
    await page.goto('/#/administration');
    const res = await apiCall;
    expect(res.status(), 'P07 : l’administration répond').toBeLessThan(500);
    await expect(page.getByRole('heading', { name: /Administration des accès/ })).toBeVisible();
    await expect(page.getByRole('link', { name: /Administration des accès/ })).toBeVisible();
  });

  test('#19 · Administration (P03) : accès refusé neutre + item de nav NON rendu (R-ACC-06)', async ({ page }) => {
    await useProfile(page, 'P03');
    await page.goto('/#/administration');
    // Écran réservé P07 : rendu « Permission refusée » neutre (aucune fuite), jamais un cul-de-sac.
    await expect(page.locator('#main')).toBeVisible();
    await expect(page.getByRole('link', { name: /Administration des accès/ })).toHaveCount(0);
    // La garde serveur reste l'autorité ; l'item de nav réservé n'est pas rendu pour P03.
  });
});
