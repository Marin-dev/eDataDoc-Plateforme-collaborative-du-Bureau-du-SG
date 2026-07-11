import { useEffect, useState } from 'react';

// Routeur interne minimal (hash-based), volontairement SANS librairie de routing externe.
// Justification : la politique librairies n'autorise pas react-router-dom au MVP ; un routeur
// de ~40 lignes suffit pour rendre les 13 écrans cliquables (navigation in-app uniquement,
// aucune sortie externe — SEC-REQ-25). Décision consignée dans agent-io/resolutions.json.

export interface RouteMatch {
  /** Chemin courant sans le préfixe '#', ex. '/missions/abc'. */
  path: string;
  /** Paramètres extraits du pattern (ex. { id: 'abc' }). */
  params: Record<string, string>;
}

/** Compare un pattern ('/missions/:id') à un chemin réel. Retourne les params ou null. */
export function matchPath(pattern: string, path: string): Record<string, string> | null {
  const pSeg = pattern.split('/').filter(Boolean);
  const aSeg = path.split('/').filter(Boolean);
  if (pSeg.length !== aSeg.length) return null;

  const params: Record<string, string> = {};
  for (let i = 0; i < pSeg.length; i += 1) {
    const p = pSeg[i];
    const a = aSeg[i];
    if (p.startsWith(':')) {
      params[p.slice(1)] = decodeURIComponent(a);
    } else if (p !== a) {
      return null;
    }
  }
  return params;
}

/** Normalise le hash courant en chemin ('/' par défaut). SSR-safe (rendu de preuve L3 en node). */
export function currentPath(): string {
  if (typeof window === 'undefined') return '/';
  const raw = window.location.hash.replace(/^#/, '');
  return raw.length === 0 ? '/' : raw;
}

/** Navigation programmatique (met à jour le hash ; déclenche le rendu via l'event hashchange). */
export function navigate(path: string): void {
  const target = path.startsWith('/') ? path : `/${path}`;
  if (currentPath() !== target) {
    window.location.hash = target;
  }
}

/** Hook : re-rend le composant à chaque changement de route. */
export function useCurrentPath(): string {
  const [path, setPath] = useState<string>(currentPath());
  useEffect(() => {
    const onChange = () => setPath(currentPath());
    window.addEventListener('hashchange', onChange);
    return () => window.removeEventListener('hashchange', onChange);
  }, []);
  return path;
}
