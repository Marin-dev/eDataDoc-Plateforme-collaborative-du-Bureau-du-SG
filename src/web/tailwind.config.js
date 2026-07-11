import daisyui from 'daisyui';

/**
 * eDataDoc — configuration Tailwind + DaisyUI (ADR-024, pilote refonte UI).
 *
 * Source de vérité des valeurs = `livrables/02-ui/ui-kit/tokens.css` (marque approuvée G2).
 * Ici on N'INTRODUIT AUCUNE valeur en dur : chaque couleur/rayon/typo pointe vers une variable CSS
 * `--token` déclarée dans `src/theme/tokens.css` (copie locale des tokens). Ainsi les utilitaires
 * Tailwind (`text-brand`, `bg-canvas`, `text-confidential`, …) et le thème DaisyUI « edatadoc »
 * partagent la même source. Le thème DaisyUI est activé via `data-theme="edatadoc"` (index.html).
 *
 * @type {import('tailwindcss').Config}
 */
export default {
  // Couvre l'app (src/) ET les modules d'écran (modules/) — purge des classes non utilisées.
  content: ['./index.html', './src/**/*.{ts,tsx}', './modules/**/*.{ts,tsx}'],
  theme: {
    extend: {
      colors: {
        // --- Marque (seed #0F4C81) ---
        brand: {
          DEFAULT: 'var(--brand)',
          hover: 'var(--brand-hover)',
          pressed: 'var(--brand-pressed)',
          subtle: 'var(--subtle)',
        },
        // Or eDataDoc — DÉCORATIF uniquement (point du logo, filet de nav actif). Jamais un statut.
        accent: 'var(--accent)',
        // --- Neutres ---
        ink: { DEFAULT: 'var(--fg)', soft: 'var(--fg2)' },
        stroke: { DEFAULT: 'var(--stroke)', soft: 'var(--stroke-soft)' },
        canvas: 'var(--canvas)',
        // `subtle` = surface légèrement enfoncée (aperçus imbriqués dans une carte blanche) → token canvas.
        surface: { DEFAULT: 'var(--bg)', alt: 'var(--surface-alt)', subtle: 'var(--canvas)' },
        // --- Sémantiques (toujours doublées d'un libellé/icône, jamais couleur seule — R3) ---
        info: { DEFAULT: 'var(--info)', bg: 'var(--info-bg)' },
        success: { DEFAULT: 'var(--success)', bg: 'var(--success-bg)' },
        warning: { DEFAULT: 'var(--warning)', bg: 'var(--warning-bg)' },
        danger: { DEFAULT: 'var(--danger)', bg: 'var(--danger-bg)' },
        // --- Confidentialité (BC-08) — tokens custom ---
        confidential: {
          DEFAULT: 'var(--confidential)',
          fg: 'var(--confidential-fg)',
          bg: 'var(--confidential-bg)',
        },
        'highly-confidential': {
          DEFAULT: 'var(--highly-confidential)',
          bg: 'var(--highly-bg)',
        },
        // --- Version faisant foi (distincte de success) ---
        sot: { DEFAULT: 'var(--sot)', fg: 'var(--sot-fg)' },
      },
      fontFamily: {
        sans: ['Segoe UI', 'system-ui', 'Helvetica Neue', 'Arial', 'sans-serif'],
      },
      borderRadius: {
        s: 'var(--radius-s)',
        m: 'var(--radius-m)',
        l: 'var(--radius-l)',
        pill: 'var(--radius-pill)',
      },
      boxShadow: {
        card: 'var(--shadow-card)',
        raised: 'var(--shadow-raised)',
        over: 'var(--shadow-over)',
      },
      maxWidth: { content: 'var(--content-max)' },
      spacing: {
        topbar: 'var(--topbar-h)',
        sidebar: 'var(--sidebar-w)',
      },
    },
  },
  plugins: [daisyui],
  daisyui: {
    // Thème de marque unique « edatadoc » — mappe les rôles sémantiques DaisyUI sur la marque approuvée.
    // Valeurs alignées sur tokens.css ; l'or reste `accent` (décoratif). Les couleurs de confidentialité
    // vivent hors palette DaisyUI (tokens `--confidential*`) car ce ne sont pas des rôles Material.
    themes: [
      {
        edatadoc: {
          primary: '#0F4C81',
          'primary-content': '#FFFFFF',
          secondary: '#5C5C5C',
          'secondary-content': '#FFFFFF',
          accent: '#C8A15A',
          'accent-content': '#3A2C07',
          neutral: '#1B1B1B',
          'neutral-content': '#FFFFFF',
          'base-100': '#FFFFFF',
          'base-200': '#F5F6F8',
          'base-300': '#E8EFF6',
          'base-content': '#1B1B1B',
          info: '#0F6CBD',
          'info-content': '#FFFFFF',
          success: '#0E7A0D',
          'success-content': '#FFFFFF',
          warning: '#8A6D00',
          'warning-content': '#FFFFFF',
          error: '#B10E1C',
          'error-content': '#FFFFFF',
          '--rounded-box': '12px',
          '--rounded-btn': '4px',
          '--rounded-badge': '9999px',
          '--animation-btn': '0.1s',
          '--border-btn': '1px',
          '--tab-radius': '4px',
        },
      },
    ],
    // Pas de préfixe ; le thème est appliqué explicitement via data-theme (aucune bascule dark auto).
    darkTheme: false,
    logs: false,
  },
};
