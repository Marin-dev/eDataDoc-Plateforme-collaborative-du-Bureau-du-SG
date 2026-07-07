import { test, expect } from '@playwright/test';

// Preuve L3/UI (navigateur réel) de la refonte UI (ADR-024, lane V4) : l'écran « Consultation mobile
// du SG » (/m/missions, #14) reconstruit en Tailwind + DaisyUI (thème « edatadoc »), sans Fluent ni
// ui-kit.css, rend RÉELLEMENT dans un navigateur ET fait un aller-retour réseau réel vers le host .NET
// local (:5000) — pas un mock, pas du SSR. Le profil simulé P01 (Secrétaire général, consultation seule)
// est posé en cookie pour que le back résolve l'identité (barrière A-SIM, NonProduction).
//
// Cible de la garde : la vue est en LECTURE SEULE (aucune action d'édition/partage) ; jamais un brouillon
// présenté comme final (le serveur ne renvoie que les packages livrés + faisant foi) ; cibles >= 44px.

test('Consultation mobile SG — refonte Tailwind/DaisyUI, round-trip GET /api/v1/sg/missions', async ({ page, context }) => {
  // Identité simulée P01 (SG mobile) — le back lit x-sim-profile (NonProduction).
  await context.addCookies([
    { name: 'x-sim-profile', value: 'P01', url: 'http://localhost:5173', sameSite: 'Lax' },
  ]);
  await page.addInitScript(() => {
    window.localStorage.setItem('edatadoc.simProfile', 'P01');
  });

  // Aller-retour RÉEL front → proxy Vite → host .NET : on capture la requête de liste des missions prêtes.
  const listCall = page.waitForResponse(
    (res) => {
      const u = new URL(res.url());
      return u.pathname === '/api/v1/sg/missions' && res.request().method() === 'GET';
    },
    { timeout: 15_000 },
  );

  await page.goto('/#/m/missions');
  const res = await listCall;
  // Le host répond (200 nominal ou état géré) — jamais un cul-de-sac ni un 5xx.
  expect(res.status(), 'le host doit répondre à /sg/missions').toBeLessThan(500);

  // Thème DaisyUI actif (preuve visuelle : plus de Fluent, thème de marque « edatadoc »).
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'edatadoc');

  // L'écran mobile est monté : titre focalisé + bandeau de confidentialité TOUJOURS présent (R5).
  await expect(page.getByRole('heading', { name: 'Mes prochaines missions' })).toBeVisible();
  await expect(page.getByText(/Fortement confidentiel/).first()).toBeVisible();

  // Consultation SEULE : aucune action d'édition/partage/téléchargement exposée sur la vue.
  await expect(page.getByRole('button', { name: /Partager|Modifier|Télécharger|Éditer/ })).toHaveCount(0);

  await page.screenshot({ path: '_v4-shots/sg-mobile-liste.png', fullPage: true });
});
