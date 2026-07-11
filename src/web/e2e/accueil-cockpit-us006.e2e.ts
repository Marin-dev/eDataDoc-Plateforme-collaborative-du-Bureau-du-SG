import { test, expect, type Page } from '@playwright/test';

// ─────────────────────────────────────────────────────────────────────────────
// US-006 — Preuve L3/UI (navigateur réel) : l'accueil est un COCKPIT rôle-aware.
// Contre le vrai front (Vite :5173) + host .NET (:5000, NonProduction) — pas un mock, pas du SSR.
//
// Pour DEUX profils distincts (P02 décideur, P04 contributeur), on démontre les trois blocs de la revue :
//  (a) « Vous êtes [rôle] » + responsabilités concrètes du rôle (dérivées de personas.md) ;
//  (b) des raccourcis + CTA limités aux SEULES rubriques ouvertes au rôle (zéro cul-de-sac, R5) :
//      AUCUNE entrée vers une route réservée n'est rendue (masquée, pas grisée) ;
//  (c) la file « Mes tâches / demandes » (US-002/US-007) intégrée au cockpit — peuplée (P02, sign-off
//      amorcé) OU vide-mais-utile (onboarding guidant), jamais un mur ni un écran vide.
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

async function myTasksCount(page: Page): Promise<number> {
  const items = await page.evaluate(async () => {
    const res = await fetch('/api/v1/dashboard/my-tasks', { credentials: 'include' });
    return res.status === 200 ? ((await res.json()) as unknown[]) : [];
  });
  return items.length;
}

test.describe('US-006 · Accueil-cockpit rôle-aware — L3/UI contre le back local', () => {
  test('P02 (Management SG) : bloc rôle + responsabilités, raccourcis filtrés, file « Mes tâches » peuplée', async ({ page }) => {
    await useProfile(page, 'P02');
    await page.goto('/#/');
    await expect(page.locator('#app-nav')).toBeVisible(); // shell monté, jamais un cadre blanc

    // (a) Bloc « Vous êtes [rôle] » + responsabilités concrètes du décideur.
    await expect(page.getByRole('heading', { name: /Vous êtes\s+Management SG/ })).toBeVisible();
    await expect(page.getByText('Vos responsabilités')).toBeVisible();
    await expect(page.getByText('Décider de l’engagement sur les invitations')).toBeVisible();
    await expect(page.getByText('Approuver (sign-off) la version finale')).toBeVisible();

    // (b) Raccourcis + CTA FILTRÉS : « Mes approbations » (ouvert à P02) rendu, rien de réservé.
    await expect(page.getByRole('button', { name: /Mes approbations/ })).toBeVisible();
    for (const forbidden of [/Suivi des demandes/, /Request Centre/, /Administration des accès/, /Journal d’audit/]) {
      await expect(page.getByRole('button', { name: forbidden })).toHaveCount(0);
    }

    // (c) File « Mes tâches / demandes » PEUPLÉE (sign-off amorcé sur MIS-DEMO-01 attendant P02).
    expect(await myTasksCount(page)).toBeGreaterThan(0);
    await expect(page.getByRole('heading', { name: /^Mes tâches \/ demandes$/ })).toBeVisible({ timeout: 15_000 });
    await expect(page.getByRole('button', { name: /^Ouvrir\s*:/ }).first()).toBeVisible();

    await page.screenshot({ path: '_pilote-shots/us006-p02-cockpit.png', fullPage: true });
  });

  test('P04 (Contributeur Department) : bloc rôle + responsabilités, raccourcis Request Centre seulement, file intégrée', async ({ page }) => {
    await useProfile(page, 'P04');
    await page.goto('/#/');
    await expect(page.locator('#app-nav')).toBeVisible();

    // (a) Bloc « Vous êtes [rôle] » + responsabilité de contribution.
    await expect(page.getByRole('heading', { name: /Vous êtes\s+Contributeur Department/ })).toBeVisible();
    await expect(page.getByText(/Soumettre votre contribution ou déclarer/)).toBeVisible();

    // (b) Raccourcis + CTA FILTRÉS : Request Centre (sa porte d'entrée) rendu ; AUCUNE rubrique réservée.
    await expect(page.getByRole('button', { name: /Request Centre/ })).toBeVisible();
    for (const forbidden of [/Suivi des demandes/, /Invitations & décisions/, /Administration des accès/, /Mes approbations/]) {
      await expect(page.getByRole('button', { name: forbidden })).toHaveCount(0);
    }

    // (c) File « Mes tâches » intégrée au cockpit : peuplée OU vide-mais-utile (onboarding guidant),
    //     jamais un mur. On branche sur l'état réel du back local (déterministe par run).
    if ((await myTasksCount(page)) > 0) {
      await expect(page.getByRole('heading', { name: /^Mes tâches \/ demandes$/ })).toBeVisible({ timeout: 15_000 });
    } else {
      // État Vide utile : phrase de valeur du rôle + le CTA reste présent (jamais un cul-de-sac).
      await expect(page.getByText('Vos contributions demandées, claires et suivies.')).toBeVisible({ timeout: 15_000 });
      await expect(page.getByRole('button', { name: /Voir mes demandes/ })).toBeVisible();
    }

    await page.screenshot({ path: '_pilote-shots/us006-p04-cockpit.png', fullPage: true });
  });
});
