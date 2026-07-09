// ConfidentialityBanner — mapping 1:1 avec `.confbar` (+`.high`) de ui-kit.css.
// BC-08 : Confidentiel (violet) / Fortement confidentiel (rouge). `role="status"` annonce le niveau.
// Niveau Public → composant NON rendu (pas de bandeau superflu). R5 : ne divulgue pas d'existence.
export type ConfidentialityLevel = 'public' | 'confidential' | 'highly';

export interface ConfidentialityBannerProps {
  level: ConfidentialityLevel;
  /** Libellé FR affiché (par défaut selon le niveau). */
  label?: string;
  /**
   * Terme canonique EN (domaine). Convention R4 : le libellé FR reste le texte VISIBLE, l'EN est porté
   * par `title` — jamais accolé en clair au libellé.
   */
  en?: string;
}

const DEFAULTS: Record<Exclude<ConfidentialityLevel, 'public'>, { label: string; en: string }> = {
  confidential: { label: 'Confidentiel — accès restreint aux membres habilités', en: 'Confidential' },
  highly: { label: 'Fortement confidentiel — accès strictement restreint', en: 'Highly Confidential' },
};

export function ConfidentialityBanner({ level, label, en }: ConfidentialityBannerProps) {
  if (level === 'public') return null;
  const preset = DEFAULTS[level];
  const isHigh = level === 'highly';
  return (
    <div
      className={isHigh ? 'confbar high' : 'confbar'}
      role="status"
      aria-label={`Niveau de confidentialité : ${label ?? preset.label}`}
      title={en ?? preset.en}
    >
      <span className="dot" aria-hidden="true" />
      {label ?? preset.label}
    </div>
  );
}
