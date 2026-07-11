import { defineConfig, devices } from '@playwright/test';

// E2E navigateur — autorisé par arbitrage humain DEC-0103 / DEC-0105 (« Autoriser Playwright
// maintenant »). Verrouille en NON-RÉGRESSION la concordance chemin/verbe/DTO front↔back au plus
// près de l'utilisateur (le trou décrit par R-G6-E2E-AUTO), en pilotant un vrai navigateur contre
// le host .NET réel — pas un rendu SSR ni un mock.
//
// Source de vérité runtime : /livrables/00-contexte/infrastructure-locale.md
// - Host API (.NET)  : http://localhost:5000  (sonde /health)  — EDATADOC_ENVIRONMENT=NonProduction
// - Front (Vite dev) : http://localhost:5173  (proxy /api → :5000)
// Aucune donnée ne sort de la plateforme (résidence G0 q8) : aucun dashboard/télémétrie tiers.
export default defineConfig({
  testDir: './e2e',
  testMatch: '**/*.e2e.ts',
  // Un smoke doit être déterministe et rapide ; pas de retry qui masquerait un vrai flottement.
  fullyParallel: false,
  forbidOnly: !!process.env.CI,
  retries: 0,
  workers: 1,
  reporter: [['list'], ['html', { open: 'never', outputFolder: 'playwright-report' }]],
  use: {
    baseURL: 'http://localhost:5173',
    trace: 'on-first-retry',
    // Aucune donnée réelle : le mode simulé est borné NonProduction côté host (barrière A-SIM).
    ignoreHTTPSErrors: true,
  },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
  ],
  // Démarre les DEUX serveurs si absents ; réutilise ceux déjà lancés en local.
  webServer: [
    {
      command: 'dotnet run --project ../Host/EDataDoc.Api --urls http://localhost:5000',
      url: 'http://localhost:5000/health',
      reuseExistingServer: !process.env.CI,
      timeout: 180_000,
      env: { EDATADOC_ENVIRONMENT: 'NonProduction' },
    },
    {
      // Front (Vite) : JAMAIS réutiliser un serveur existant — un dev démarré avant un
      // changement de config (Tailwind/PostCSS, proxy) sert un CSS/bundle périmé, ce qui
      // a déjà fait passer un pilote pour « cassé » (utilitaires Tailwind absents en dev).
      // On force un serveur frais aligné sur la config courante. Cf .claude/rules/agent-runtime-safety.md.
      command: 'npm run dev',
      url: 'http://localhost:5173',
      reuseExistingServer: false,
      timeout: 60_000,
    },
  ],
});
