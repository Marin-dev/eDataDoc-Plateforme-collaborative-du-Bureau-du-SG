import { test, expect, type Page } from '@playwright/test';

// ─────────────────────────────────────────────────────────────────────────────
// Smoke E2E navigateur — un smoke par écran visible-utilisateur CRITIQUE (ADR-019).
// Chaque smoke asserte DEUX choses au plus près de l'utilisateur :
//   1. l'écran se rend réellement dans un navigateur (landmark ARIA visible) ;
//   2. AU MOINS un aller-retour réseau RÉEL a lieu vers le host .NET — on capture la
//      requête `/api/v1/…` (verbe + chemin) ET le statut de la réponse.
// C'est exactement le trou de R-G6-E2E-AUTO : la concordance chemin/verbe front↔back,
// verrouillée en navigateur contre le host réel (pas un mock, pas du SSR).
//
// Le profil simulé (US-001) pilote le cloisonnement serveur (cookie `x-sim-profile`,
// borné NonProduction). On le pose AVANT navigation pour tester des rôles précis.
// ─────────────────────────────────────────────────────────────────────────────

const PROFILE_COOKIE = 'x-sim-profile';

/** Pose le profil simulé (cookie non-httpOnly + localStorage lu au 1er rendu). */
async function useProfile(page: Page, code: string): Promise<void> {
  await page.context().addCookies([
    { name: PROFILE_COOKIE, value: code, url: 'http://localhost:5173', sameSite: 'Lax' },
  ]);
  await page.addInitScript(
    ([key, value]) => window.localStorage.setItem(key, value),
    ['edatadoc.simProfile', code],
  );
}

/**
 * Attend la première requête `/api/v1/…` correspondant à (verbe, préfixe de chemin) et
 * renvoie son statut HTTP. Prouve l'aller-retour réel front→proxy→host.
 */
function waitForApi(page: Page, method: string, pathPrefix: string) {
  return page.waitForResponse(
    (res) => {
      const u = new URL(res.url());
      return (
        u.pathname.startsWith(pathPrefix) &&
        res.request().method() === method
      );
    },
    { timeout: 15_000 },
  );
}

test.describe('Smoke E2E navigateur — concordance front↔back (R-G6-E2E-AUTO)', () => {
  test('US-002 · Accueil ROLE-AWARE rend + GET /api/v1/dashboard/my-tasks (refonte UI #1)', async ({ page }) => {
    await useProfile(page, 'P03'); // DSG (pilote DataDoc)
    const apiCall = waitForApi(page, 'GET', '/api/v1/dashboard/my-tasks');
    await page.goto('/#/');
    const res = await apiCall;
    // Round-trip réel : le host répond (200 nominal, ou état géré). L'écran ne doit pas être un cul-de-sac.
    expect(res.status(), 'le host doit répondre à my-tasks').toBeLessThan(500);
    // L'accueil est désormais role-aware (salutation + CTA du rôle) ; « Mes tâches / demandes » n'est
    // plus le titre H1 mais l'en-tête de la carte de tâches (rendue en état nominal).
    await expect(page.getByRole('heading', { name: /Bonjour —/ })).toBeVisible();
  });

  test('US-013 · Calendrier des missions rend + GET /api/v1/calendar (cloisonnement par profil)', async ({ page }) => {
    await useProfile(page, 'P02'); // SG Management — voit les missions confidentielles
    const apiCall = waitForApi(page, 'GET', '/api/v1/calendar');
    await page.goto('/#/calendrier');
    const res = await apiCall;
    expect(res.status(), 'le host doit répondre au calendrier').toBeLessThan(500);
    await expect(
      page.getByRole('heading', { name: 'Calendrier des missions' }),
    ).toBeVisible();
  });

  test('US-021 · Espace mission rend + GET /api/v1/missions/{id} (mission de démo)', async ({ page }) => {
    await useProfile(page, 'P03');
    const apiCall = waitForApi(page, 'GET', '/api/v1/missions/MIS-DEMO-01');
    await page.goto('/#/missions/MIS-DEMO-01');
    const res = await apiCall;
    expect(res.status(), 'le host doit répondre à la mission de démo').toBeLessThan(500);
    // La section mission est présente (titre chargé) OU un état géré (jamais un cul-de-sac blanc).
    await expect(page.locator('#main')).toBeVisible();
  });

  test('US-036 · Suivi + « Relancer » : GET tracking rend + POST /api/v1/drafts/{id}/remind round-trip (DEC-0101)', async ({ page }) => {
    await useProfile(page, 'P03'); // DSG (pilote DataDoc) — portée transverse, voit les demandes en attente
    const trackingCall = waitForApi(page, 'GET', '/api/v1/requests/tracking');
    await page.goto('/#/suivi-demandes');
    const tracking = await trackingCall;
    expect(tracking.status(), 'le host doit répondre au suivi').toBeLessThan(500);
    await expect(page.getByRole('heading', { name: 'Suivi des demandes' })).toBeVisible();

    // Le bouton « Relancer » est présent sur une demande encore en attente (données de démo seedées).
    const relancer = page.getByRole('button', { name: /^Relancer :/ }).first();
    await expect(relancer).toBeVisible();

    // Câblage sur le back testé (US-037) : la relance déclenche un POST /remind RÉEL vers le host.
    const remindCall = page.waitForResponse(
      (res) => new URL(res.url()).pathname.endsWith('/remind') && res.request().method() === 'POST',
      { timeout: 15_000 },
    );
    await relancer.click();
    await page.getByRole('button', { name: 'Envoyer la relance' }).click();
    const remind = await remindCall;
    expect(remind.status(), 'la relance doit aboutir (200)').toBe(200);
    // Reçu utilisateur : confirmation de relance annoncée (région live), pas de cul-de-sac.
    await expect(page.getByText(/Relance envoyée/)).toBeVisible();
  });

  test('US-020 · Créer une mission : récap en lecture d’un engagement approuvé + GET /api/v1/engagements/{id} (DEC-0102)', async ({ page }) => {
    await useProfile(page, 'P03'); // Advisor (DataDoc) — habilité à provisionner
    const engCall = waitForApi(page, 'GET', '/api/v1/engagements/ENG-0003');
    // ENG-0003 = invitation de démo APPROUVÉE (avec réunion) ; l'engagementId est repris dans l'URL.
    await page.goto('/#/missions/nouvelle/ENG-0003');
    const eng = await engCall;
    expect(eng.status(), 'le host doit répondre au détail de l’engagement').toBeLessThan(500);
    await expect(page.getByRole('heading', { name: 'Créer une mission' })).toBeVisible();
    // Récap en LECTURE : les infos héritées sont reprises + le CTA de création est présent (aucune ressaisie).
    await expect(page.getByText(/informations reprises de l’invitation approuvée/)).toBeVisible();
    const createBtn = page.getByRole('button', { name: 'Créer la mission' });
    await expect(createBtn).toBeVisible();

    // Provisioning réel : POST /api/v1/missions à partir de l'engagementId hérité (round-trip host).
    const provisionCall = waitForApi(page, 'POST', '/api/v1/missions');
    await createBtn.click();
    const provision = await provisionCall;
    expect(provision.status(), 'le provisioning doit aboutir').toBeLessThan(500);
  });

  test('US-051 · Sign-off : round-trip GET /api/v1/signoffs/{id} + 404 neutre géré (pas de fuite)', async ({ page }) => {
    await useProfile(page, 'P02'); // SGM (approbateur)
    const apiCall = waitForApi(page, 'GET', '/api/v1/signoffs/');
    await page.goto('/#/missions/MIS-DEMO-01/documents/DOC-DEMO-01/signoff');
    const res = await apiCall;
    // Contrat neutre : un sign-off inconnu renvoie 404 SANS fuiter d'existence — l'écran gère l'état.
    expect([200, 404]).toContain(res.status());
    await expect(page.locator('#main')).toBeVisible();
  });

  // ─── R-G6-RUNBOOK-02 · dead-end #3 levé : la ligne du calendrier ouvre l'espace mission ───────────
  test('US-013 · Une ligne du calendrier est un lien qui ouvre l’espace mission (R-G6-RUNBOOK-02)', async ({ page }) => {
    await useProfile(page, 'P02'); // voit les engagements de démo (dont confidentiels)
    const apiCall = waitForApi(page, 'GET', '/api/v1/calendar');
    await page.goto('/#/calendrier');
    const res = await apiCall;
    expect(res.status(), 'le host doit répondre au calendrier').toBeLessThan(500);

    // Patron « ligne = lien » (cf. InvitationsList) : chaque ligne est un lien nommé, opérable au clic.
    const row = page.getByRole('link', { name: /^Ouvrir l'espace mission :/ }).first();
    await expect(row).toBeVisible();
    await row.click();

    // La navigation aboutit à l'espace mission (URL /#/missions/:id) et l'écran se rend réellement
    // (état nominal ou état neutre géré si la référence n'a pas de mission provisionnée — jamais un
    // cul-de-sac blanc). Ce n'était PAS atteignable depuis le calendrier avant ce correctif.
    await expect(page).toHaveURL(/#\/missions\//);
    await expect(page.locator('#main')).toBeVisible();
  });

  // ─── R-G6-RUNBOOK-04 · parcours de clôture prouvé SUR MIS-DEMO-01 (mission unique de la démo) ──────
  // MIS-DEMO-01 est désormais provisionnée dans le workspace BC-02 ET pilotée jusqu'à Executed par l'amorce
  // NonProduction (Program.cs) — la MÊME mission habilitée pour la clôture BC-06. Le CTA de clôture, seul
  // point d'entrée UI vers l'écran /cloture, se prouve donc sur UNE seule mission (plus de MIS-000X jetable).
  test('US-070..073 · Le CTA « Clôturer / Archiver » apparaît sur MIS-DEMO-01 (Executed) et ouvre /cloture (R-G6-RUNBOOK-04)', async ({ page }) => {
    await useProfile(page, 'P03'); // Advisor / DSG — pilote DataDoc (canPilot)

    const missionCall = waitForApi(page, 'GET', '/api/v1/missions/MIS-DEMO-01');
    await page.goto('/#/missions/MIS-DEMO-01');
    const res = await missionCall;
    // DoD (1) : le workspace BC-02 de MIS-DEMO-01 existe et est à l'état Executed → 200 (auparavant 404).
    expect(res.status(), 'GET /api/v1/missions/MIS-DEMO-01 doit répondre 200 (workspace Executed seedé)').toBe(200);

    // DoD (2) : l'espace mission rend, et le CTA de clôture (réservé Executed/OutcomesCaptured + canPilot)
    // est désormais présent sur MIS-DEMO-01 — auparavant absent car le workspace BC-02 n'existait pas.
    const cta = page.getByRole('button', { name: 'Clôturer / Archiver' });
    await expect(cta).toBeVisible();

    // Clic → l'écran de clôture/archivage s'ouvre sur MIS-DEMO-01 (URL /#/missions/MIS-DEMO-01/cloture).
    await cta.click();
    await expect(page).toHaveURL(/#\/missions\/MIS-DEMO-01\/cloture$/);
    await expect(page.locator('#main')).toBeVisible();
  });
});
