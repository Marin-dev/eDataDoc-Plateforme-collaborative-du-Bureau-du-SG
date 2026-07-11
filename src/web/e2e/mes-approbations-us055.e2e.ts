import { test, expect, type Page } from '@playwright/test';

// ─────────────────────────────────────────────────────────────────────────────
// US-055 — Preuve L3/UI (navigateur réel) : inbox « Mes approbations », le point d'entrée manquant.
// Contre le vrai front (Vite :5173) + host .NET (:5000, NonProduction) — pas un mock, pas du SSR.
//
//  1. P02 (approbateur SGM) VOIT l'entrée « Mes approbations » dans la nav ; l'ouvre → la liste charge
//     (GET /api/v1/signoffs/pending) et rend au moins un sign-off en attente ; un clic « Décider » mène
//     au SignOffPanel de la cible EXACTE, où le bloc de décision (Motif + Approuver) est rendu — P02 peut
//     décider SANS avoir connu l'URL directe (chaînon manquant comblé).
//  2. Non-approbateur (P03) : l'entrée « Mes approbations » N'EST PAS rendue (R5) ; l'accès direct à
//     /mes-approbations REDIRIGE vers l'accueil (garde de route US-008) ; GET /signoffs/pending → []
//     (liste vide, aucune fuite d'existence — non-divulgation, US-055 §Sécurité).
//
// Le profil simulé (US-001) pilote le rôle (cookie x-sim-profile + localStorage, borné NonProduction).
// Aucune donnée ne sort de la plateforme (résidence G0 q8). Amorce host : un sign-off en attente réel
// sur MIS-DEMO-01 (assemblage + soumission de la contribution Finance) attend la décision de P02.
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

test.describe('US-055 · Inbox « Mes approbations » — L3/UI contre le back local', () => {
  test('P02 : entrée « Mes approbations » → liste réelle (GET pending) → SignOffPanel où il peut décider', async ({ page }) => {
    await useProfile(page, 'P02'); // Management SG (approbateur)
    await page.goto('/#/');
    await expect(page.locator('#app-nav')).toBeVisible();

    // 1. L'entrée « Mes approbations » est visible dans la nav (masquée pour les autres rôles).
    const navEntry = page.getByRole('link', { name: /Mes approbations/ });
    await expect(navEntry).toBeVisible();

    // 2. Le serveur renvoie une liste NON vide pour P02 (chaîne réelle BC-05 pending).
    const pending = await page.evaluate(async () => {
      const res = await fetch('/api/v1/signoffs/pending', { credentials: 'include' });
      return (await res.json()) as Array<{ signOffId: string; missionId: string }>;
    });
    expect(pending.length).toBeGreaterThan(0);

    // 3. Ouvrir l'inbox → la liste charge et rend au moins une action « Décider ».
    await navEntry.click();
    await expect(page.getByRole('heading', { name: /^Mes approbations$/ })).toBeVisible();
    await expect(page.getByRole('heading', { name: /approbation.* en attente/ })).toBeVisible({ timeout: 15_000 });
    const decideBtn = page.getByRole('button', { name: /Décider le sign-off/ }).first();
    await expect(decideBtn).toBeVisible();

    // 4. Cliquer un item → atterrit sur le SignOffPanel de la cible, avec le BLOC DE DÉCISION (P02 habilité).
    await decideBtn.click();
    await expect(page.getByRole('heading', { name: /^Sign-off \(approbation\)$/ })).toBeVisible({ timeout: 15_000 });
    await expect(page.getByText(/Version figée \/ Frozen version/)).toBeVisible();
    // R5 — le bloc décision (motif + Approuver) n'est rendu QUE pour l'approbateur habilité de l'étape.
    await expect(page.getByRole('button', { name: /Approuver \(Approve\)/ })).toBeVisible();
    await page.screenshot({ path: '_pilote-shots/us055-p02-signoff.png', fullPage: true });
  });

  test('P03 (non-approbateur) : pas d’entrée « Mes approbations », accès direct redirigé, liste vide sans fuite', async ({ page }) => {
    await useProfile(page, 'P03'); // pivot DataDoc — non approbateur au MVP (mono-étape SGM)
    await page.goto('/#/');
    await expect(page.locator('#app-nav')).toBeVisible();

    // 1. Entrée non rendue (masquée, pas grisée — R5).
    await expect(page.getByRole('link', { name: /Mes approbations/ })).toHaveCount(0);

    // 2. Accès DIRECT à /mes-approbations → redirection SÛRE vers l'accueil (garde de route US-008).
    await page.goto('/#/mes-approbations');
    await expect(page).toHaveURL(/#\/$/);
    await expect(page.getByRole('heading', { name: /^Mes approbations$/ })).toHaveCount(0);

    // 3. Non-divulgation : l'endpoint renvoie [] (jamais un 403 révélateur), aucune existence dévoilée.
    const pending = await page.evaluate(async () => {
      const res = await fetch('/api/v1/signoffs/pending', { credentials: 'include' });
      return { status: res.status, items: (await res.json()) as unknown[] };
    });
    expect(pending.status).toBe(200);
    expect(pending.items).toHaveLength(0);
  });
});
