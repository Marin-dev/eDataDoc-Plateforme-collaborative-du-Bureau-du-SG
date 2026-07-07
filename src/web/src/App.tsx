import { AppShell } from './app/AppShell';
import { ProfileProvider } from './app/ProfileContext';
import { resolveRoute } from './app/routes';
import { useCurrentPath } from './app/router';

// Racine applicative — refonte UI achevée (ADR-024) : le thème visuel est porté par la couche
// Tailwind + DaisyUI « edatadoc » (activée via data-theme="edatadoc" sur <html>, index.html) et par
// la fondation eDataDoc pilotée par tokens.css. Plus AUCUN @fluentui/react-components ni FluentProvider :
// les 6 vagues d'écrans sont reconstruites sur la fondation partagée (grep Fluent = 0 sur src/web).
// La vue mobile SG (/m/missions) est volontairement rendue HORS AppShell (plein écran, consultation
// seule, cibles ≥ 44px) conformément à l'écran 9 (RUX5).
export default function App() {
  const path = useCurrentPath();
  const { title, node } = resolveRoute(path);
  const isMobileSg = path.startsWith('/m/');

  return (
    <ProfileProvider>
      {isMobileSg ? (
        // Vue mobile SG rendue plein écran (colonne unique gérée par l'écran lui-même, cibles >= 44px,
        // topbar mobile pleine largeur) — pas de padding ni de largeur imposés par le shell (ADR-024).
        <main id="main" aria-label={title}>
          {node}
        </main>
      ) : (
        <AppShell>{node}</AppShell>
      )}
    </ProfileProvider>
  );
}
