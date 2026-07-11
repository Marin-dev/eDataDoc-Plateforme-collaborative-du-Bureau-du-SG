import { test, expect, type Page } from '@playwright/test';

// ─────────────────────────────────────────────────────────────────────────────
// US-007 — Preuve L3/UI (navigateur réel) : la file « Mes tâches » de l'accueil est ALIMENTÉE par la
// source de tâches RÉELLE (HostNotificationTaskSource), et le clic route vers le bon écran SANS cul-de-sac.
// Contre le vrai front (Vite :5173) + host .NET (:5000, NonProduction) — pas un mock, pas du SSR.
//
//  1. P02 (approbateur SGM) : GET /api/v1/dashboard/my-tasks renvoie une file NON vide portant au moins
//     une tâche « SignOffPending » (le seam vide est comblé). L'accueil rend la file « Mes tâches /
//     demandes » ; un clic sur la tâche de sign-off mène au SignOffPanel de la cible EXACTE (zéro cul-de-sac).
//  2. P06 (staff logistique, ni suivi ni approbateur ni décideur) : la garde relâchée renvoie 200 [] (plus
//     de 403), et l'accueil affiche un état VIDE guidant (onboarding), jamais un mur ni un dead-end.
//
// Le profil simulé (US-001) pilote le rôle (cookie x-sim-profile + localStorage, borné NonProduction).
// Amorce host (Program.cs) : un sign-off réel sur MIS-DEMO-01 attend la décision de P02 (assemblage +
// soumission de la contribution Finance) → il DOIT apparaître dans « Mes tâches » de P02.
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

interface MyTask {
  sourceId: string;
  kind?: string;
  missionId?: string;
  origin: string;
}

test.describe('US-007 · File « Mes tâches » alimentée — L3/UI contre le back local', () => {
  test('P02 : file NON vide (sign-off réel) → clic → SignOffPanel de la cible exacte, sans cul-de-sac', async ({ page }) => {
    await useProfile(page, 'P02'); // Management SG (approbateur)
    await page.goto('/#/');
    await expect(page.locator('#app-nav')).toBeVisible();

    // 1. Le serveur alimente réellement la file : au moins une tâche « SignOffPending » (fin du seam vide).
    const tasks = await page.evaluate(async () => {
      const res = await fetch('/api/v1/dashboard/my-tasks', { credentials: 'include' });
      return { status: res.status, items: (await res.json()) as MyTask[] };
    });
    expect(tasks.status).toBe(200);
    const signIndex = tasks.items.findIndex((t) => t.kind === 'SignOffPending');
    expect(signIndex).toBeGreaterThanOrEqual(0);
    expect(tasks.items[signIndex].missionId).toBeTruthy(); // porte de quoi router vers le SignOffPanel

    // 2. L'accueil rend la file « Mes tâches / demandes » (état Succès, liste non vide).
    await expect(page.getByRole('heading', { name: /^Mes tâches \/ demandes$/ })).toBeVisible({ timeout: 15_000 });
    const actions = page.getByRole('button', { name: /^Ouvrir\s*:/ });
    await expect(actions.first()).toBeVisible();

    // 3. Clic sur la tâche de sign-off (même ordre serveur que le DOM) → SignOffPanel de la cible exacte.
    await actions.nth(signIndex).click();
    await expect(page.getByRole('heading', { name: /^Sign-off \(approbation\)$/ })).toBeVisible({ timeout: 15_000 });
    await expect(page.getByText(/Version figée \/ Frozen version/)).toBeVisible();
    // R5 — le bloc décision (motif + Approuver) n'est rendu QUE pour l'approbateur habilité (P02) : zéro cul-de-sac.
    await expect(page.getByRole('button', { name: /Approuver \(Approve\)/ })).toBeVisible();
    await page.screenshot({ path: '_pilote-shots/us007-p02-mes-taches-signoff.png', fullPage: true });
  });

  test('P06 (sans tâche) : garde relâchée → 200 [] (plus de 403) et accueil VIDE guidant, pas un mur', async ({ page }) => {
    await useProfile(page, 'P06'); // staff logistique : ni suivi, ni approbateur, ni décideur
    await page.goto('/#/');
    await expect(page.locator('#app-nav')).toBeVisible();

    // 1. La garde relâchée renvoie une liste VIDE (200), jamais un 403 (la file d'accueil est ouverte à tous).
    const tasks = await page.evaluate(async () => {
      const res = await fetch('/api/v1/dashboard/my-tasks', { credentials: 'include' });
      return { status: res.status, items: (await res.json()) as MyTask[] };
    });
    expect(tasks.status).toBe(200);
    expect(tasks.items).toHaveLength(0);

    // 2. État VIDE guidant (onboarding), zéro cul-de-sac : la table « Mes tâches » n'est pas rendue, mais
    //    le cockpit reste utile — bloc rôle + une sortie AUTORISÉE au rôle. Corrigé par US-006 (R5) : la
    //    sortie n'est plus le Knowledge Centre en dur (route REFUSÉE à P06 = cul-de-sac) mais le CTA/raccourci
    //    filtré du rôle (le calendrier, ouvert à P06). Jamais un écran mort ni un mur d'erreur.
    await expect(page.getByRole('heading', { name: /Vous êtes\s+Staff Mission/ })).toBeVisible({ timeout: 15_000 });
    await expect(page.getByText('Votre logistique de mission, cloisonnée par domaine.')).toBeVisible();
    await expect(page.getByRole('button', { name: /Voir le calendrier/ })).toBeVisible();
    await expect(page.getByRole('button', { name: /^Ouvrir\s*:/ })).toHaveCount(0);
    await page.screenshot({ path: '_pilote-shots/us007-p06-file-vide.png', fullPage: true });
  });
});
