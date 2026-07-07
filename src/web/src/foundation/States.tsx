import type { ReactNode } from 'react';

// États transverses obligatoires (R2, « zéro cul-de-sac ») — mapping 1:1 avec ui-kit.css :
//   Skeleton (.skeleton)  ·  EmptyState (.empty)  ·  ErrorState (.errorstate)  ·  PermissionDeniedState (.denied)
// Chaque état porteur d'un cul-de-sac potentiel expose une ACTION DE SORTIE.

// ---- Chargement --------------------------------------------------------------
export interface SkeletonProps {
  /** Nombre de lignes de squelette. */
  lines?: number;
  variant?: 'line' | 'row';
  /** Message lu par les lecteurs d'écran pendant le chargement (région live). */
  label?: string;
}

export function Skeleton({ lines = 3, variant = 'line', label = 'Chargement en cours…' }: SkeletonProps) {
  return (
    <div role="status" aria-live="polite" aria-busy="true">
      <span className="visually-hidden">{label}</span>
      {Array.from({ length: lines }).map((_, i) => (
        <div key={i} className={`skeleton ${variant}`} aria-hidden="true" />
      ))}
    </div>
  );
}

// ---- Action de sortie partagée ----------------------------------------------
export interface StateAction {
  label: string;
  onClick: () => void;
}

interface BaseStateProps {
  title: string;
  description?: ReactNode;
  /** Action de sortie principale (obligatoire pour ne jamais laisser de cul-de-sac). */
  action: StateAction;
  /** Icône décorative (aria-hidden) — un glyphe court par défaut. */
  glyph?: ReactNode;
}

// ---- Vide (guidant) ----------------------------------------------------------
export function EmptyState({ title, description, action, glyph = '∅' }: BaseStateProps) {
  return (
    <div className="empty" role="status">
      <span className="ill" aria-hidden="true">{glyph}</span>
      <h4>{title}</h4>
      {description ? <p>{description}</p> : null}
      <button type="button" className="btn primary" onClick={action.onClick}>{action.label}</button>
    </div>
  );
}

// ---- Erreur (reprise) --------------------------------------------------------
export function ErrorState({ title, description, action, glyph = '!' }: BaseStateProps) {
  return (
    <div className="errorstate" role="alert">
      <span className="ill" aria-hidden="true">{glyph}</span>
      <h4>{title}</h4>
      {description ? <p>{description}</p> : null}
      <button type="button" className="btn" onClick={action.onClick}>{action.label}</button>
    </div>
  );
}

// ---- Accès refusé ------------------------------------------------------------
// R5 : message NEUTRE — ne divulgue jamais l'existence ni le contenu de la ressource protégée.
export function PermissionDeniedState({
  title = 'Accès non autorisé',
  description = 'Vous n’avez pas les droits nécessaires pour cette action. Le serveur reste l’autorité.',
  action,
  glyph = '⦸',
}: Partial<Pick<BaseStateProps, 'title' | 'description' | 'glyph'>> & Pick<BaseStateProps, 'action'>) {
  return (
    <div className="denied" role="status">
      <span className="ill" aria-hidden="true">{glyph}</span>
      <h4>{title}</h4>
      {description ? <p>{description}</p> : null}
      <button type="button" className="btn" onClick={action.onClick}>{action.label}</button>
    </div>
  );
}
