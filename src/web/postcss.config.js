// PostCSS — pipeline Tailwind + Autoprefixer (détecté automatiquement par Vite).
// ADR-024 (pilote refonte UI). Aucune valeur en dur : la marque vient de src/theme/tokens.css.
export default {
  plugins: {
    tailwindcss: {},
    autoprefixer: {},
  },
};
