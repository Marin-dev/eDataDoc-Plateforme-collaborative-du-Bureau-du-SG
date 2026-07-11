import { test, expect } from '@playwright/test';

// Preuve L3/UI (navigateur réel) — US-045 (ADR-030) : APERÇU STRUCTURÉ de la version consolidée. Contre le
// vrai back local (:5000, NonProduction), l'approbateur P02 (SGM) relit AVANT sign-off le contenu consolidé :
// sections de contenu TEXTE + liste des sources + marqueur « version faisant foi ». La mission de démo
// `MIS-DEMO-01` porte une contribution Finance soumise puis assemblée et soumise au sign-off (amorce host).
// Son contenu porte VOLONTAIREMENT une charge d'injection (<script>…) pour PROUVER la NEUTRALISATION AU SINK
// (ADR-013) : le payload est rendu INERTE (aucune exécution). Cas sécurité complémentaire : un profil non
// habilité (P04, sans capacité ReadDocument) reçoit un refus NEUTRE (404) sur l'aperçu — aucune fuite
// d'existence. Aucune donnée ne sort de la plateforme (résidence G0 q8).

const DEMO_MISSION = 'MIS-DEMO-01';

test('US-045 — P02 relit l\'aperçu structuré au sign-off (contenu + sources + marqueur), injection neutralisée, refus neutre P04', async ({
  page,
  context,
  browser,
}) => {
  // Aucun script injecté ne doit s'exécuter : si un dialogue (alert) surgit, le test échoue.
  let dialogFired = false;
  page.on('dialog', (d) => {
    dialogFired = true;
    void d.dismiss();
  });

  await context.addCookies([{ name: 'x-sim-profile', value: 'P02', domain: 'localhost', path: '/' }]);
  await page.addInitScript(() => window.localStorage.setItem('edatadoc.simProfile', 'P02'));

  // 1) Cible réelle : la file « Mes approbations » (US-055) expose le sign-off en attente de P02 — on récupère
  //    l'identité de la version pour construire l'URL d'aperçu (cas sécurité) et prouver la présence d'un item.
  const pendingRes = await page.request.get('/api/v1/signoffs/pending');
  expect(pendingRes.ok()).toBeTruthy();
  const pending = (await pendingRes.json()) as Array<{ signOffId: string; targetId: string; version: string; missionId: string }>;
  expect(pending.length).toBeGreaterThan(0);
  const target = pending[0];
  const previewUrl = `/api/v1/missions/${encodeURIComponent(target.missionId)}/documents/${encodeURIComponent(
    target.targetId,
  )}/versions/${encodeURIComponent(target.version)}/preview`;

  // 2) P02 autorisé : l'endpoint d'aperçu renvoie 200 avec des sections de contenu texte + sources.
  const okRes = await page.request.get(previewUrl);
  expect(okRes.status()).toBe(200);
  const previewJson = (await okRes.json()) as { sections: unknown[]; sources: unknown[] };
  expect(previewJson.sections.length).toBeGreaterThan(0);
  expect(previewJson.sources.length).toBeGreaterThan(0);

  // 3) Parcours UI RÉEL : P02 ouvre la file → « Décider » → SignOffPanel avec la zone Aperçu montée.
  await page.goto('/#/mes-approbations');
  await expect(page.getByRole('heading', { name: /^Mes approbations$/ })).toBeVisible();
  await page.getByRole('button', { name: /Décider le sign-off/ }).first().click();

  await expect(page.getByRole('heading', { name: /^Sign-off \(approbation\)$/ })).toBeVisible({ timeout: 15_000 });

  // Zone d'aperçu structuré montée + contenu texte de la contribution consolidée lisible (P02 relit).
  await expect(page.getByRole('heading', { name: /Aperçu du contenu consolidé/ })).toBeVisible({ timeout: 15_000 });
  await expect(page.getByText(/éléments budgétaires/).first()).toBeVisible();
  // Liste des sources + marqueur de version présents.
  await expect(page.getByText(/Sources composant cette version/)).toBeVisible();
  await expect(page.getByText(/non faisant foi|Version faisant foi/).first()).toBeVisible();

  // NEUTRALISATION AU SINK : la charge d'injection est rendue en TEXTE INERTE (visible telle quelle), jamais
  // exécutée — aucune balise <script> active, aucun dialogue déclenché.
  await expect(page.getByText(/alert\('xss-preview'\)/).first()).toBeVisible();
  expect(await page.locator('#content-preview-title').count()).toBeGreaterThan(0);
  expect(dialogFired).toBe(false);

  // 4) Cas sécurité — refus NEUTRE : un profil non habilité (P04, sans ReadDocument) reçoit 404 sur l'aperçu,
  //    indistinguable d'une ressource absente (aucune fuite d'existence). Contexte P04 dédié (cookie isolé).
  const p04 = await browser.newContext();
  await p04.addCookies([{ name: 'x-sim-profile', value: 'P04', domain: 'localhost', path: '/' }]);
  const deniedRes = await p04.request.get(previewUrl);
  expect(deniedRes.status()).toBe(404);
  await p04.close();

  await page.screenshot({ path: '_pilote-shots/apercu-structure-us045.png', fullPage: true });
});
