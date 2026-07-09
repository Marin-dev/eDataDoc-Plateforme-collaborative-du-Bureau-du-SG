import { useEffect } from 'react';
import { AppShell, activeNavPath } from './app/AppShell';
import { ProfileProvider, useProfile } from './app/ProfileContext';
import { resolveRoute } from './app/routes';
import { navigate, useCurrentPath } from './app/router';
import { isRouteAllowed } from './app/routeAccess';

// Racine applicative — refonte UI achevée (ADR-024) : le thème visuel est porté par la couche
// Tailwind + DaisyUI « edatadoc » (activée via data-theme="edatadoc" sur <html>, index.html) et par
// la fondation eDataDoc pilotée par tokens.css. Plus AUCUN @fluentui/react-components ni FluentProvider :
// les 6 vagues d'écrans sont reconstruites sur la fondation partagée (grep Fluent = 0 sur src/web).
// La vue mobile SG (/m/missions) est volontairement rendue HORS AppShell (plein écran, consultation
// seule, cibles ≥ 44px) conformément à l'écran 9 (RUX5).
export default function App() {
  return (
    <ProfileProvider>
      <RoutedApp />
    </ProfileProvider>
  );
}

// Rendu routé SOUS le ProfileProvider (le rôle courant est requis pour la garde de route US-008).
function RoutedApp() {
  const path = useCurrentPath();
  const { persona } = useProfile();

  // US-008 / ADR-031 — GARDE DE ROUTE (défense en profondeur côté client). Un accès DIRECT (URL forcée)
  // à une route non ouverte au rôle courant NE montre PAS le mur serveur : il redirige vers un écran sûr
  // (l'accueil « / », avec ses actions de sortie). La table rôle → route (routeAccess) est un MIROIR de
  // l'autorité serveur ; l'API sous-jacente renverrait de toute façon 403 (journalisé, US-003/004) — le
  // masquage/redirection UI, lui, n'est jamais journalisé (US-008 §Sécurité). Aucune fuite d'existence.
  const allowed = isRouteAllowed(persona.code, activeNavPath(path));
  useEffect(() => {
    if (!allowed) navigate('/');
  }, [allowed, path]);

  const safePath = allowed ? path : '/';
  const { title, node } = resolveRoute(safePath);
  const isMobileSg = safePath.startsWith('/m/');

  return isMobileSg ? (
    // Vue mobile SG rendue plein écran (colonne unique gérée par l'écran lui-même, cibles >= 44px,
    // topbar mobile pleine largeur) — pas de padding ni de largeur imposés par le shell (ADR-024).
    // IM4 : ce wrapper n'est PAS un <main> (l'écran mobile porte déjà son propre <main id="mmain">) — un
    // seul <main> par page (R3). Un skip link (premier focusable) mène directement à ce contenu principal.
    <div aria-label={title}>
      <a href="#mmain" className="skip">Aller au contenu principal</a>
      {node}
    </div>
  ) : (
    <AppShell>{node}</AppShell>
  );
}
