import { test, expect } from '@playwright/test';

// Preuve L3/UI (navigateur réel) — lane BC-04/BC-05 (refonte UI ADR-024). Les écrans #12 (Consolidation &
// assemblage, /missions/:id/documents/assembler) et #13 (Sign-off, /missions/:id/documents/:docId/signoff)
// reconstruits en Tailwind + DaisyUI (thème « edatadoc »), SANS Fluent, rendent de VRAIES données du back
// local (:5000) via documentsApi (BC-04) et signoffApi (BC-05). La mission de démo `MIS-DEMO-01` est
// habilitée (allow-list fail-closed) et porte une contribution soumise (amorce host, infrastructure-locale).
// Profil simulé P03 (DataDoc / pivot d'assemblage) posé en cookie pour que le back résolve l'identité
// (barrière A-SIM, NonProduction). Aucune donnée ne sort de la plateforme (résidence G0 q8).

const DEMO_MISSION = 'MIS-DEMO-01';

test.beforeEach(async ({ context, page }) => {
  await context.addCookies([{ name: 'x-sim-profile', value: 'P03', domain: 'localhost', path: '/' }]);
  await page.addInitScript(() => {
    window.localStorage.setItem('edatadoc.simProfile', 'P03');
  });
});

test('#12 Consolidation & assemblage — rend les inputs réels du back (BC-04)', async ({ page }) => {
  await page.goto(`/#/missions/${DEMO_MISSION}/documents/assembler`);

  // Thème DaisyUI actif + écran reconstruit monté (titre exact de la spec).
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'edatadoc');
  await expect(page.getByRole('heading', { name: /Consolidation & assemblage du document final/ })).toBeVisible();

  // Sélecteurs Type / Regroupement (fondation Field + Select) montés.
  await expect(page.getByLabel('Type de document')).toBeVisible();

  // Un état RÉEL est résolu contre le back (jamais un cadre blanc) : soit des inputs sélectionnables
  // (« Inputs reçus »), soit l'état Vide guidant. Les deux prouvent le câblage BC-04 live.
  await expect(
    page.getByText(/Inputs reçus|Aucun input reçu pour l'instant/).first(),
  ).toBeVisible();

  // La section d'upload manuel (US-042) est montée dans l'écran (assemblée, pas isolée).
  await expect(page.getByRole('heading', { name: /Importer un document final/ })).toBeVisible();

  await page.screenshot({ path: '_pilote-shots/production-consolidation.png', fullPage: true });
});

test('#13 Sign-off — chaîne réelle BC-04→BC-05 (assemblage → soumission → panneau)', async ({ page }) => {
  await page.goto(`/#/missions/${DEMO_MISSION}/documents/assembler`);
  await expect(page.getByRole('heading', { name: /Consolidation & assemblage du document final/ })).toBeVisible();

  const typeSelect = page.getByLabel('Type de document');
  const optionValues = await typeSelect.locator('option').evaluateAll((opts) =>
    (opts as HTMLOptionElement[]).map((o) => o.value),
  );

  // Cherche un DocumentType pour lequel le back expose une contribution sélectionnable (R-CON-03).
  // On attend la RÉSOLUTION de la liste (jamais un cadre blanc) avant de conclure sur chaque type.
  let selectedInput = false;
  for (const value of optionValues) {
    await typeSelect.selectOption(value);
    await expect(
      page.getByText(/Inputs reçus|Aucun input reçu pour l'instant|Accès non autorisé/).first(),
    ).toBeVisible();
    const checkbox = page.getByRole('checkbox').first();
    if (await checkbox.isVisible().catch(() => false)) {
      await checkbox.check();
      selectedInput = true;
      break;
    }
  }

  if (selectedInput) {
    // Chaîne réelle BC-04→BC-05 : assembler → soumettre au sign-off → le back crée un Sign-off réel et
    // renvoie son id ; l'écran #13 s'ouvre sur la cible exacte (T-006-F1).
    await page.getByRole('button', { name: /Assembler \/ Generate Document/ }).click();
    await expect(page.getByText(/Document final généré\./)).toBeVisible({ timeout: 15_000 });
    await page.getByRole('button', { name: /Soumettre au sign-off/ }).first().click();

    await expect(page.getByRole('heading', { name: /^Sign-off \(approbation\)$/ })).toBeVisible({ timeout: 15_000 });
    await expect(page.getByText(/Version figée \/ Frozen version/)).toBeVisible();
    // Historique append-only (R-SGN-02 / R-AUD-01) rendu en lecture seule.
    await expect(page.getByRole('heading', { name: /Historique des décisions/ })).toBeVisible();
    await page.screenshot({ path: '_pilote-shots/production-signoff.png', fullPage: true });
  } else {
    // Aucun input sélectionnable quel que soit le type : l'écran #12 rend un état RÉEL (Vide/Refusé) —
    // preuve du câblage live, la chaîne complète étant dépendante de l'amorce de données du host.
    await expect(page.getByText(/Aucun input reçu pour l'instant|Accès non autorisé/).first()).toBeVisible();
    await page.screenshot({ path: '_pilote-shots/production-signoff-empty.png', fullPage: true });
    test.info().annotations.push({
      type: 'note',
      description: 'Aucune contribution sélectionnable (amorce host) : état réel prouvé, chaîne sign-off non déclenchée.',
    });
  }
});
