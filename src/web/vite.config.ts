import { fileURLToPath } from 'node:url';
import { dirname, resolve } from 'node:path';
import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';

// Racine du dépôt (src/web -> ../../) : la couche partagée UI (tokens.css + ui-kit.css) est la
// SOURCE DE VÉRITÉ dans livrables/02-ui/ui-kit/ et est consommée telle quelle (aucune recopie).
const repoRoot = resolve(dirname(fileURLToPath(import.meta.url)), '../../');

// Source de vérité runtime : /livrables/00-contexte/infrastructure-locale.md
// L'API .NET (host EDataDoc.Api) écoute par défaut sur http://localhost:5000.
// Le front n'appelle QUE des URLs relatives (/api/v1/...) : le proxy ci-dessous les
// redirige vers le back en dev, sans jamais coder d'URL en dur dans les composants.
// En production, front et API sont servis sur la même origine (pas de proxy nécessaire).
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '');
  const apiTarget = env.VITE_API_TARGET || 'http://localhost:5000';

  return {
    plugins: [react()],
    server: {
      port: 5173,
      // Autorise le module graph à importer la couche partagée hors racine du front (source de
      // vérité unique dans livrables/02-ui/ui-kit/) — objectif : AUCUN CSS recopié par écran.
      fs: { allow: [repoRoot] },
      proxy: {
        '/api': {
          target: apiTarget,
          changeOrigin: true,
        },
      },
    },
    build: {
      outDir: 'dist',
      sourcemap: true,
    },
    test: {
      globals: true,
      environment: 'node',
      // Inclut les tests logiques (.ts) ET les preuves L3/UI de rendu SSR (.tsx) sous src/ et modules/.
      include: ['src/**/*.test.{ts,tsx}', 'modules/**/*.test.{ts,tsx}'],
    },
  };
});
