---
name: Administrative Sovereign
colors:
  surface: '#fcf9f8'
  surface-dim: '#dcd9d9'
  surface-bright: '#fcf9f8'
  surface-container-lowest: '#ffffff'
  surface-container-low: '#f6f3f2'
  surface-container: '#f0eded'
  surface-container-high: '#eae7e7'
  surface-container-highest: '#e5e2e1'
  on-surface: '#1b1b1b'
  on-surface-variant: '#42474f'
  inverse-surface: '#313030'
  inverse-on-surface: '#f3f0ef'
  outline: '#727780'
  outline-variant: '#c2c7d1'
  surface-tint: '#2d6197'
  primary: '#00355f'
  on-primary: '#ffffff'
  primary-container: '#0f4c81'
  on-primary-container: '#8ebdf9'
  inverse-primary: '#a0c9ff'
  secondary: '#5e5e5e'
  on-secondary: '#ffffff'
  secondary-container: '#e1dfdf'
  on-secondary-container: '#636262'
  tertiary: '#463000'
  on-tertiary: '#ffffff'
  tertiary-container: '#624503'
  on-tertiary-container: '#ddb46b'
  error: '#ba1a1a'
  on-error: '#ffffff'
  error-container: '#ffdad6'
  on-error-container: '#93000a'
  primary-fixed: '#d2e4ff'
  primary-fixed-dim: '#a0c9ff'
  on-primary-fixed: '#001c37'
  on-primary-fixed-variant: '#07497d'
  secondary-fixed: '#e4e2e2'
  secondary-fixed-dim: '#c7c6c6'
  on-secondary-fixed: '#1b1c1c'
  on-secondary-fixed-variant: '#464747'
  tertiary-fixed: '#ffdea7'
  tertiary-fixed-dim: '#eac076'
  on-tertiary-fixed: '#271900'
  on-tertiary-fixed-variant: '#5e4200'
  background: '#fcf9f8'
  on-background: '#1b1b1b'
  surface-variant: '#e5e2e1'
typography:
  display:
    fontFamily: Libre Franklin
    fontSize: 24px
    fontWeight: '600'
    lineHeight: 32px
    letterSpacing: -0.01em
  headline:
    fontFamily: Libre Franklin
    fontSize: 20px
    fontWeight: '600'
    lineHeight: 28px
  title-lg:
    fontFamily: Public Sans
    fontSize: 16px
    fontWeight: '600'
    lineHeight: 24px
  body-default:
    fontFamily: Public Sans
    fontSize: 14px
    fontWeight: '400'
    lineHeight: 20px
  body-sm:
    fontFamily: Public Sans
    fontSize: 12px
    fontWeight: '400'
    lineHeight: 16px
  label-bold:
    fontFamily: Public Sans
    fontSize: 12px
    fontWeight: '700'
    lineHeight: 16px
    letterSpacing: 0.02em
  caption:
    fontFamily: Public Sans
    fontSize: 11px
    fontWeight: '400'
    lineHeight: 14px
rounded:
  sm: 0.125rem
  DEFAULT: 0.25rem
  md: 0.375rem
  lg: 0.5rem
  xl: 0.75rem
  full: 9999px
spacing:
  base_unit: 4px
  top_bar_height: 48px
  sidebar_width: 280px
  gutter: 16px
  margin: 24px
  target_size: 44px
---

## Brand & Style
The design system is engineered for high-stakes institutional environments where clarity, authority, and durability are paramount. It follows a **Corporate / Modern** aesthetic, heavily influenced by Microsoft Fluent 2 principles, prioritized for density and rapid information processing.

The visual language is sober and structured, evoking a sense of state-level reliability. It utilizes a "density-first" approach—minimizing unnecessary whitespace while maintaining strict alignment to ensure the UI remains breathable under heavy data loads. The emotional response is one of calm competence and "Source of Truth" finality.

## Colors
The palette is dominated by **Deep Blue**, representing institutional stability. **Decorative Gold** is reserved strictly for high-level authentication markers or "Sovereign" seals to maintain its impact.

- **Primary Deep Blue**: Used for headers, primary actions, and active navigation states.
- **Source of Truth Green**: A specific semantic color used to denote verified, immutable data records.
- **Confidential Purple**: Used for restricted access flags and data privacy indicators.
- **Borders & Dividers**: Use `#D1D1D1` to create clear containment without visual noise.

## Typography
This design system utilizes **Public Sans** for its institutional clarity and accessibility, with **Libre Franklin** providing a more authoritative serif-like weight for headings.

**Bilingual Strategy:**
- **Primary Language (FR):** Standard display in all UI components.
- **Secondary Language (EN):** Accessible via hover-triggered tooltips or a "ghost-text" toggle in specialized document viewers.
- **Default Size:** 14px is the base for all body content to ensure high information density while meeting AA accessibility standards.

## Layout & Spacing
The layout is governed by a strict **4px grid** system.

- **Global Shell:** A fixed 48px Top Bar for system-level utilities and a 280px Sidebar for deep hierarchical navigation.
- **Content Area:** Uses a fluid grid for the main work surface, allowing the 'Document Viewer' to occupy variable widths.
- **Interactive Targets:** Despite the dense aesthetic, all interactive elements maintain a minimum 44px hit area (visible or via padding) for accessibility.
- **Sticky Bars:** Action bars at the bottom of data grids or editors must be sticky, utilizing a subtle `#D1D1D1` top border and a white background to separate them from scrolling content.

## Elevation & Depth
In line with the institutional nature of this design system, depth is conveyed through **Tonal Layering** and **Low-contrast Outlines** rather than heavy shadows.

- **Level 0 (Surface):** The main background (`#FFFFFF`).
- **Level 1 (Card/Container):** Uses a 1px border (`#D1D1D1`) to define zones.
- **Level 2 (Modals/Popovers):** Uses a sharp 4px or 8px blur shadow with low opacity (10%) and a 1px border.
- **Active State:** The `Soft Highlight` (`#E8EFF6`) is used to indicate selection or focus, replacing physical "lift" with chromatic signaling.

## Shapes
Shapes are **Soft (0.25rem)**. This slight rounding provides a modern touch to an otherwise rigid grid without sacrificing the "serious" tone of the institution.

- **Input Fields/Buttons:** 4px radius.
- **Large Containers/Modals:** 8px radius.
- **Status Chips:** Full pill-shape (only for categorical indicators).

## Components

### Buttons & Inputs
- **Primary:** Deep Blue background with White text.
- **Secondary:** White background with 1px Deep Blue border.
- **Input Fields:** 1px `#D1D1D1` border, 32px height for density, 14px text. Focus state uses a 2px Deep Blue internal ring.

### Document Viewer (New)
- **Docked:** Anchored to the right side of the screen. Occupies 40-60% of the viewport. Features its own internal 40px toolbar for zoom, rotate, and bilingual toggle.
- **Modal:** Centered overlay with a `#1B1B1B` backdrop at 40% opacity. Max-width 1200px.
- **Functionality:** Must support "Source of Truth" green highlighting for verified paragraphs.

### Sticky Action Bars
- Fixed to the bottom of the viewport or container.
- Contains primary actions (Save, Submit, Validate) on the right and secondary/cancel on the left.
- 64px height to accommodate the 44px touch target within the 4px grid.

### Chips & Badges
- **Status Chips:** Use a subtle background (10% opacity of status color) with high-contrast text of the same hue.
- **Confidential Badge:** Gold text on Deep Blue for the highest tier of classification.