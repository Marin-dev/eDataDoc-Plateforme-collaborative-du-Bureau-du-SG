import { test, expect } from '@playwright/test';

// Preuve L3/UI (navigateur réel) du CORRECTIF T-046 « dead-end Mission indisponible » ET du PILOTE refonte
// UI (ADR-024). Deux parcours réels contre le back local (:5000), profil simulé P03 (DataDoc / DSG) posé en
// cookie (barrière A-SIM, NonProduction) :
//   1) Calendrier → clic sur une ligne dont la mission EST provisionnée (« Visite officielle » = MIS-DEMO-01) :
//      ouvre l'espace mission (US-021), PLUS la bannière « Mission indisponible ». C'est le cœur du correctif :
//      le calendrier navigue par le MissionId CANONIQUE (projection serveur), pas par la référence d'engagement.
//   2) Calendrier → clic sur une ligne SANS mission provisionnée (« Sommet économique régional ») : route vers
//      l'espace engagement (US-012), jamais un cul-de-sac (R2).

async function loginP03(context: import('@playwright/test').BrowserContext, page: import('@playwright/test').Page) {
  await context.addCookies([{ name: 'x-sim-profile', value: 'P03', domain: 'localhost', path: '/' }]);
  await page.addInitScript(() => {
    window.localStorage.setItem('edatadoc.simProfile', 'P03');
  });
}

test('Calendrier → mission provisionnée : ouvre l’espace mission (pilote UI), plus de dead-end', async ({ page, context }) => {
  await loginP03(context, page);

  await page.goto('/#/calendrier');
  await expect(page.getByRole('heading', { name: 'Calendrier des missions' })).toBeVisible();

  // La ligne d'un engagement dont la mission est provisionnée+lisible expose « Ouvrir l'espace mission » (US-021).
  const missionRow = page.getByRole('link', { name: /Ouvrir l'espace mission : Visite officielle/ });
  await expect(missionRow).toBeVisible();
  await missionRow.click();

  // On atterrit sur l'espace mission MIS-DEMO-01 — PLUS la bannière neutre « Mission indisponible ».
  await expect(page).toHaveURL(/#\/missions\/MIS-DEMO-01$/);
  await expect(page.getByRole('heading', { name: /Espace mission — MIS-DEMO-01/ })).toBeVisible();
  await expect(page.getByText('Mission indisponible')).toHaveCount(0);

  // Statut réel du back (libellé design-system, jamais recalculé) : la mission de démo est pilotée à « Exécutée ».
  await expect(page.getByText('Exécutée').first()).toBeVisible();

  // Pilote refonte UI (ADR-024) : thème DaisyUI actif + onglets ARIA de la fondation montés.
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'edatadoc');
  await expect(page.getByRole('tab', { name: /Aperçu/ })).toBeVisible();

  await page.screenshot({ path: '_pilote-shots/pilote-espace-mission.png', fullPage: true });

  // Onglet Documents : câblé sur documentsApi.listCurrentForMission → état Vide guidant (0 doc réel).
  await page.getByRole('tab', { name: /Documents/ }).click();
  await expect(page.getByText(/Aucun document final|Documents finaux/).first()).toBeVisible();
  await page.screenshot({ path: '_pilote-shots/pilote-documents.png', fullPage: true });
});

test('Calendrier → engagement sans mission : route vers l’espace engagement (aucun cul-de-sac, R2)', async ({ page, context }) => {
  await loginP03(context, page);

  await page.goto('/#/calendrier');
  await expect(page.getByRole('heading', { name: 'Calendrier des missions' })).toBeVisible();

  // Une ligne sans mission provisionnée propose « Ouvrir l'invitation » (jamais « espace mission »).
  const engagementRow = page.getByRole('link', { name: /Ouvrir l'invitation : Sommet économique régional/ });
  await expect(engagementRow).toBeVisible();
  await engagementRow.click();

  // On atterrit sur l'espace engagement (US-012), PAS sur la bannière « Mission indisponible » (R2).
  await expect(page).toHaveURL(/#\/invitations\/ENG-/);
  await expect(page.getByText('Mission indisponible')).toHaveCount(0);
  await page.screenshot({ path: '_pilote-shots/calendrier-engagement-sans-mission.png', fullPage: true });
});
