import type { ReactNode } from 'react';

// StatusBadge — mapping 1:1 avec `.badge` + `.b-*` de ui-kit.css.
// R3/R4 : JAMAIS couleur seule. Le point (`.badge::before`) + le libellé FR portent l'information ;
// le terme canonique EN est exposé en `title` (bilingue) et, si fourni, en `.en` visible.
export type StatusTone = 'info' | 'warning' | 'success' | 'danger' | 'neutral' | 'conf';

const TONE_CLASS: Record<StatusTone, string> = {
  info: 'b-info',
  warning: 'b-warning',
  success: 'b-success',
  danger: 'b-danger',
  neutral: 'b-neutral',
  conf: 'b-conf',
};

export interface StatusBadgeProps {
  tone: StatusTone;
  children: ReactNode;
  /** Terme canonique EN (domaine) — porté en `title` et, si `showEn`, en `.en` visible. */
  en?: string;
  showEn?: boolean;
}

export function StatusBadge({ tone, children, en, showEn = false }: StatusBadgeProps) {
  return (
    <span className={`badge ${TONE_CLASS[tone]}`} title={en}>
      {children}
      {en && showEn ? <span className="en">· {en}</span> : null}
    </span>
  );
}
