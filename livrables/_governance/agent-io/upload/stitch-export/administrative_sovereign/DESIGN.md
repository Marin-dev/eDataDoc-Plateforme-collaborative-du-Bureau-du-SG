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
  secondary: '#785919'
  on-secondary: '#ffffff'
  secondary-container: '#ffd488'
  on-secondary-container: '#795a19'
  tertiary: '#450093'
  on-tertiary: '#ffffff'
  tertiary-container: '#6100cb'
  on-tertiary-container: '#caabff'
  error: '#ba1a1a'
  on-error: '#ffffff'
  error-container: '#ffdad6'
  on-error-container: '#93000a'
  primary-fixed: '#d2e4ff'
  primary-fixed-dim: '#a0c9ff'
  on-primary-fixed: '#001c37'
  on-primary-fixed-variant: '#07497d'
  secondary-fixed: '#ffdea7'
  secondary-fixed-dim: '#eac076'
  on-secondary-fixed: '#271900'
  on-secondary-fixed-variant: '#5e4200'
  tertiary-fixed: '#ebdcff'
  tertiary-fixed-dim: '#d4bbff'
  on-tertiary-fixed: '#270058'
  on-tertiary-fixed-variant: '#5d00c2'
  background: '#fcf9f8'
  on-background: '#1b1b1b'
  surface-variant: '#e5e2e1'
typography:
  display:
    fontFamily: Segoe UI
    fontSize: 44px
    fontWeight: '600'
    lineHeight: 52px
    letterSpacing: -0.02em
  headline-lg:
    fontFamily: Segoe UI
    fontSize: 32px
    fontWeight: '600'
    lineHeight: 40px
  headline-lg-mobile:
    fontFamily: Segoe UI
    fontSize: 28px
    fontWeight: '600'
    lineHeight: 36px
  headline-md:
    fontFamily: Segoe UI
    fontSize: 24px
    fontWeight: '600'
    lineHeight: 32px
  title-lg:
    fontFamily: Segoe UI
    fontSize: 20px
    fontWeight: '600'
    lineHeight: 28px
  title-md:
    fontFamily: Segoe UI
    fontSize: 16px
    fontWeight: '600'
    lineHeight: 22px
  body-lg:
    fontFamily: Segoe UI
    fontSize: 16px
    fontWeight: '400'
    lineHeight: 24px
  body-md:
    fontFamily: Segoe UI
    fontSize: 14px
    fontWeight: '400'
    lineHeight: 20px
  label-md:
    fontFamily: Segoe UI
    fontSize: 12px
    fontWeight: '600'
    lineHeight: 16px
    letterSpacing: 0.05em
  label-sm:
    fontFamily: Segoe UI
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
  unit: 4px
  xs: 4px
  sm: 8px
  md: 16px
  lg: 24px
  xl: 32px
  sidebar-width: 280px
  sidebar-collapsed: 64px
  max-content-width: 1440px
---

## Brand & Style
The design system is engineered for high-stakes governance and administrative precision. It targets a Secretary-General’s office, where clarity, authority, and discretion are paramount. The aesthetic follows a **Corporate / Modern** movement, heavily influenced by Microsoft Fluent 2 principles: layered depth, purposeful motion, and a meticulous attention to alignment.

The emotional response is one of "Institutional Trust." It balances the weight of official duty with the efficiency of modern SaaS. While the palette is grounded in professional blues, the tactical use of Gold provides a "Diplomatic Accent"—reserved for high-level navigation markers and decorative status indicators that signal prestige without compromising functional legibility.

Key visual principles:
- **Clarity over Decoration:** Every line and shadow must serve a structural purpose.
- **Bilingual Accessibility:** UI elements are sized to accommodate French character lengths, with English canonical names embedded in the metadata/hover layer.
- **Strict Hierarchy:** Information is stratified by importance, with confidentiality levels visually distinct to prevent data mishandling.

## Colors
The palette is dominated by **Brand Blue (#0F4C81)**, conveying stability and institutional depth. **Gold (#C8A15A)** is used strictly as a decorative flourish—specifically for navigation active states and empty-state iconography—to evoke the prestige of a Secretary-General’s office.

### Status & Confidentiality
- **Functional Status:** Success, Warning, and Danger colors must always be accompanied by a label and an icon. They are never used for decorative purposes.
- **Confidentiality Tiers:** 
  - **Confidential:** Violet (#8A3FFC) represents restricted access.
  - **Highly Confidential:** Red (#B10E1C) represents critical security, used for document tagging and high-alert banners.

### Neutral System
- **Text Primary:** #1B1B1B (High contrast for readability).
- **Text Secondary:** #5C5C5C (Metadata and labels).
- **Borders:** #D1D1D1 (Subtle containment).
- **Background:** #F5F6F8 (Cool-toned grey to reduce eye strain).

## Typography
This design system utilizes a system-centric typeface approach to ensure maximum performance and familiarity. **Segoe UI** is the primary driver, providing a clean, humanist sans-serif feel that scales perfectly from dense data tables to high-level dashboard titles.

### Implementation Notes:
- **Bilingual Context:** Ensure line-heights (minimum 1.4x) are generous enough to handle French descenders and accented capitals (e.g., É, Ç).
- **Tooltips:** All French labels in the UI must have a corresponding English canonical name accessible via `aria-label` or system tooltips using the `label-sm` style.
- **Case:** Use Sentence case for all headers and labels. Avoid All-Caps except for small `label-md` identifiers (e.g., sidebar group headers).

## Layout & Spacing
The layout follows a **Fixed Grid** philosophy for the main content area, centered within a 1440px container to ensure readability on ultra-wide monitors. 

### Structure
1.  **TopBar:** Fixed height (64px), containing the permanent "MODE SIMULÉ" warning banner in center-top.
2.  **SideNav:** A 280px persistent sidebar. It can collapse to 64px (icon-only mode). It uses a semantic grouping model with 5 sections: *Mon Espace, Cycle Mission, Collaboration, Connaissance, Gouvernance*.
3.  **Main Content:** Centered, 1440px max-width.

### Spacing Rhythm
The system uses an 8px base grid.
- **Gutters:** 16px between grid columns.
- **Margins:** 24px minimum page padding.
- **Component Gap:** 8px or 12px for internal element grouping.

## Elevation & Depth
In accordance with Fluent 2, depth is used to communicate interaction layers. 

- **Level 0 (App Background):** #F5F6F8. Flat.
- **Level 1 (Cards/Content):** White surface with a 1px border (#D1D1D1) or a very subtle soft shadow (0px 2px 4px rgba(0,0,0,0.05)).
- **Level 2 (Dropdowns/Popovers):** White surface with a more pronounced ambient shadow (0px 8px 16px rgba(0,0,0,0.14)).
- **TopBar:** Uses a subtle bottom border (#D1D1D1) rather than a shadow to maintain a clean connection with the sidebar.

## Shapes
The shape language is professional and disciplined. 
- **Standard Radius:** 4px (Soft) for buttons, inputs, and small components.
- **Container Radius:** 8px for standard cards and data containers.
- **Large Radius:** 12px for major modal windows or featured dashboard widgets.
- **Pill:** Reserved exclusively for **Status Badges** and **Chips** to differentiate them from interactive buttons.

## Components

### Navigation Sidebar
- **Group Labels:** Non-clickable, `label-md` style, uppercase, secondary text color.
- **Nav Items:** 8px horizontal padding, 4px radius on hover. 
- **Active State:** Background #E8EFF6, Primary Blue text, and a **3px Gold (#C8A15A)** vertical border on the far left.

### Buttons
- **Primary:** Background #0F4C81, White text. Hover: #0B3A63.
- **Subtle:** Transparent background, #5C5C5C text. Hover: #E8EFF6.
- **Danger:** White background, Red (#B10E1C) border and text. Reserved for destructive collaboration actions.

### Status Badges
- **Style:** Pill-shaped, light tinted background (10% opacity of status color).
- **Requirement:** Must include a 14px icon + label. Never rely on color alone.

### Data Tables
- **Header:** Light gray background (#F5F6F8), `label-md` typography.
- **Rows:** 48px height, subtle bottom border (#D1D1D1).
- **Cells:** Segoe UI `body-md`, default alignment to the left except for numerical data.

### Input Fields
- **Border:** 1px #D1D1D1. 
- **Focus:** 2px solid #0F4C81.
- **Labels:** Always visible above the field, never placeholder-only.

### Special Banner
- **Simulated Mode:** Permanent TopBar banner. Gold text on a very light gold tint, centered, with a warning icon to ensure the user knows they are not in the production environment.