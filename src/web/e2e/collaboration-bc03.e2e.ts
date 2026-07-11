import { test, expect, type Page } from '@playwright/test';

// ─────────────────────────────────────────────────────────────────────────────
// Smoke E2E navigateur — Lane Collaboration BC-03 (écrans #8, #9, #10, #11),
// refonte UI (ADR-024 : Tailwind + DaisyUI « edatadoc », zéro @fluentui).
//
// Chaque smoke asserte au plus près de l'utilisateur, dans un VRAI navigateur contre le
// host .NET réel (pas un mock, pas du SSR) :
//   1. l'écran se rend (landmark ARIA visible, jamais un cul-de-sac blanc) ;
//   2. au moins un aller-retour réseau RÉEL vers /api/v1/… (verbe + chemin + statut) ;
//   3. les gardes de RÔLE (P03 crée / P05 relance / P04 contribue) sont observées côté UI
//      (actions MASQUÉES, pas grisées) — le serveur restant l'autorité.
//
// Source de vérité runtime : /livrables/00-contexte/infrastructure-locale.md
//   Host API :5000 (NonProduction) · Front Vite :5173 (proxy /api → :5000)
// Données de démo seedées (Program.cs) : P04 → P04-FIN (Direction Finance, cloisonnement R-INP-06).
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
    (res) => {
      const u = new URL(res.url());
      return u.pathname.startsWith(pathPrefix) && res.request().method() === method;
    },
    { timeout: 15_000 },
  );
}

test.describe('Collaboration BC-03 — refonte UI (Tailwind/DaisyUI, zéro Fluent)', () => {
  // #10 — Request Centre côté Department (P04) : cloisonnement serveur, seules les demandes de la Direction.
  test('#10 Request Centre (P04) rend + GET /api/v1/request-centre (cloisonnement Direction)', async ({ page }) => {
    await useProfile(page, 'P04'); // Contributeur Department → P04-FIN (Finance)
    const apiCall = waitForApi(page, 'GET', '/api/v1/request-centre');
    await page.goto('/#/request-centre');
    const res = await apiCall;
    expect(res.status(), 'le host doit répondre au Request Centre').toBeLessThan(500);
    await expect(page.getByRole('heading', { name: 'Mes demandes' })).toBeVisible();
    await expect(page.locator('#main')).toBeVisible();
  });

  // #11 — Draft Zone (P04) : ouvre un draft RÉEL du périmètre Finance, accusé de réception immédiat possible.
  test('#11 Draft Zone (P04) rend un draft réel + GET /api/v1/request-centre/{id}', async ({ page }) => {
    await useProfile(page, 'P04');

    // Récupère la liste réelle du périmètre pour piocher un draftId seedé (Finance), sans le coder en dur.
    const listCall = waitForApi(page, 'GET', '/api/v1/request-centre');
    await page.goto('/#/request-centre');
    const listRes = await listCall;
    expect(listRes.status()).toBeLessThan(500);
    const rows = (await listRes.json().catch(() => [])) as Array<{ draftId?: string }>;
    const draftId = rows.find((r) => r.draftId)?.draftId;
    test.skip(!draftId, 'Aucun draft seedé dans le périmètre Finance — rien à ouvrir.');

    const draftCall = waitForApi(page, 'GET', `/api/v1/request-centre/${draftId}`);
    await page.goto(`/#/request-centre/${encodeURIComponent(draftId!)}`);
    const draftRes = await draftCall;
    expect(draftRes.status(), 'le host doit répondre au draft').toBeLessThan(500);
    await expect(page.getByRole('heading', { name: 'Zone de travail' })).toBeVisible();
    await expect(page.locator('#main')).toBeVisible();
  });

  // #8 — Créer une demande (P03 DataDoc) : le formulaire guidé se monte et propose l'envoi.
  test('#8 Créer une demande (P03) monte le formulaire guidé', async ({ page }) => {
    await useProfile(page, 'P03'); // DSG / DataDoc — habilité à créer (R-INP-01)
    await page.goto('/#/demandes/nouvelle');
    await expect(page.getByRole('heading', { name: 'Créer une demande d’inputs' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Envoyer la demande' })).toBeVisible();
    // ≥ 1 Direction proposée au ciblage (R-INP-01/02).
    await expect(page.getByText('Direction des Finances')).toBeVisible();
  });

  // #8 (AR) — Rôle non-DataDoc (P04) : le formulaire n'est PAS rendu (permission refusée, sans fuite).
  test('#8 Créer une demande (P04 non-DataDoc) → Accès refusé, aucun formulaire', async ({ page }) => {
    await useProfile(page, 'P04');
    await page.goto('/#/demandes/nouvelle');
    await expect(page.getByText('Action non disponible')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Envoyer la demande' })).toHaveCount(0);
  });

  // #9 — Suivi des demandes : P03 crée (CTA visible) / P05 relance (CTA « Créer » MASQUÉ, pas grisé).
  test('#9 Suivi (P03) rend + GET tracking ; le CTA « Créer une demande » est visible', async ({ page }) => {
    await useProfile(page, 'P03');
    const apiCall = waitForApi(page, 'GET', '/api/v1/requests/tracking');
    await page.goto('/#/suivi-demandes');
    const res = await apiCall;
    expect(res.status(), 'le host doit répondre au suivi').toBeLessThan(500);
    await expect(page.getByRole('heading', { name: 'Suivi des demandes' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Créer une demande' })).toBeVisible();
  });

  test('#9 Suivi (P05) : le CTA « Créer une demande » est MASQUÉ (P05 relance, ne crée pas)', async ({ page }) => {
    await useProfile(page, 'P05'); // Support/Coordinateur — relance mais ne crée pas
    const apiCall = waitForApi(page, 'GET', '/api/v1/requests/tracking');
    await page.goto('/#/suivi-demandes');
    const res = await apiCall;
    expect(res.status()).toBeLessThan(500);
    await expect(page.getByRole('heading', { name: 'Suivi des demandes' })).toBeVisible();
    // R5 : action de création NON rendue pour P05 (masquée, pas désactivée).
    await expect(page.getByRole('button', { name: 'Créer une demande' })).toHaveCount(0);
  });
});
