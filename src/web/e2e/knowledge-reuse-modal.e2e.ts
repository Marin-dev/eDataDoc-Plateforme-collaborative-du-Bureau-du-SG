import { test, expect, type Page } from '@playwright/test';

// ─────────────────────────────────────────────────────────────────────────────
// Preuve L3/UI (navigateur réel) — US-082 (R-AUDIT-09) : le sélecteur de mission cible du réemploi
// Knowledge Centre est présenté dans une MODALE ACCESSIBLE (spec knowledge-centre.md l.42/96 :
// focus piégé, Échap = annuler, retour du focus à l'ouvrant). L'écran /knowledge-centre rend de VRAIES
// données du host .NET local (:5000, NonProduction) ; P03 (Advisor/DSG) est habilité au réemploi (canReuse).
//
// Ce que la modale doit démontrer (au-delà du SSR qui prouve déjà role=dialog/aria-modal + le <select>) :
//   1. ouverture depuis le déclencheur (aria-haspopup="dialog") → role="dialog" visible + focus DANS la modale ;
//   2. fermeture par Échap (= annuler) → la modale disparaît et le focus revient au déclencheur.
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

test.describe('US-082 · Modale accessible de choix de mission cible (réemploi) — L3/UI', () => {
  test('P03 : ouvrir la modale (focus piégé) puis Échap = annuler (retour du focus au déclencheur)', async ({ page }) => {
    await useProfile(page, 'P03'); // Advisor / DSG — habilité au réemploi (canReuse)
    const browse = page.waitForResponse(
      (res) => new URL(res.url()).pathname.startsWith('/api/v1/knowledge-centre') && res.request().method() === 'GET',
      { timeout: 15_000 },
    );
    await page.goto('/#/knowledge-centre');
    const res = await browse;
    expect(res.status(), 'le host doit servir le parcours Knowledge Centre').toBeLessThan(500);

    await expect(page.getByRole('heading', { name: 'Knowledge Centre' })).toBeVisible();

    // Sélectionne la première entrée réutilisable (le bouton « Réutiliser » de la carte la sélectionne
    // → aperçu latéral + déclencheur de la modale).
    await page.getByRole('button', { name: /^Réutiliser$/ }).first().click();

    // Déclencheur de la modale dans l'aperçu latéral (aria-haspopup="dialog").
    const trigger = page.getByRole('button', { name: 'Réutiliser dans une mission' }).first();
    await expect(trigger).toBeVisible();
    await trigger.click();

    // 1) La modale est ouverte : role="dialog" visible et le focus est DANS la modale (focus piégé).
    const dialog = page.getByRole('dialog', { name: /Réutiliser dans une mission cible/ });
    await expect(dialog).toBeVisible();
    const focusInsideDialog = await dialog.evaluate((el) => el.contains(document.activeElement));
    expect(focusInsideDialog, 'le focus doit être piégé dans la modale à l’ouverture').toBe(true);

    // 2) Échap = annuler : la modale se ferme et le focus revient au déclencheur.
    await page.keyboard.press('Escape');
    await expect(dialog).toHaveCount(0);
    await expect(trigger).toBeFocused();
  });
});
