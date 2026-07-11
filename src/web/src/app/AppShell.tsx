import { useState, type FormEvent, type ReactNode } from 'react';
import { PERSONAS, useProfile } from './ProfileContext';
import { isRouteAllowed } from './routeAccess';
import { currentPath, navigate, useCurrentPath } from './router';
import { setPendingSearchTerm } from './searchHandoff';
import { ProfileSwitcher } from '../foundation';

// AppShell — assemble la COUCHE PARTAGÉE (ui-kit.css) : topbar marque (bleu #0F4C81) + bannière
// permanente « Mode simulé » (US-093) + SideNav GROUPÉE en 5 sections + contenu max 1440px centré.
// Aucune valeur visuelle en dur : tout vient de tokens.css/ui-kit.css (mapping 1:1).

export interface NavItem {
  path: string;
  label: string;
  /** Terme canonique EN (bilingue) — porté en title/aria. */
  en: string;
  icon: ReactNode;
}

export interface NavGroup {
  /** Titre de section NON cliquable (`.grouplabel`). */
  label: string;
  items: NavItem[];
}

// Icônes de nav (reprises des prototypes — `.gi`, décoratives donc aria-hidden).
const icon = (d: string): ReactNode => (
  <svg className="gi" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
    <path d={d} />
  </svg>
);

// Navigation groupée (handoff-dev §A). Remplace la liste à plat de l'ancien `AppShell.NAV`.
export const NAV_GROUPS: NavGroup[] = [
  {
    label: 'Mon espace',
    items: [{ path: '/', label: 'Accueil', en: 'Home', icon: icon('M3 12l9-9 9 9M5 10v10h14V10') }],
  },
  {
    label: 'Cycle mission',
    items: [
      { path: '/calendrier', label: 'Calendrier des missions', en: 'Missions calendar', icon: icon('M3 9h18M8 2v4M16 2v4M4 5h16v16H4z') },
      { path: '/invitations', label: 'Invitations & décisions', en: 'Invitations & decisions', icon: icon('M4 4h16v12H8l-4 4z') },
      // US-095 — Request Calendar : rendue seulement pour les rôles ouverts (routeAccess : P02/P04/P05/P06),
      // masquée sinon (R-ACC-06 / R5). La garde serveur reste l'autorité.
      { path: '/request-calendar', label: 'Demandes de participation', en: 'Participation requests', icon: icon('M22 2L11 13M22 2l-7 20-4-9-9-4z') },
    ],
  },
  {
    label: 'Collaboration',
    items: [
      { path: '/request-centre', label: 'Request Centre', en: 'Request Centre', icon: icon('M4 4h16v12H8l-4 4z') },
      { path: '/suivi-demandes', label: 'Suivi des demandes', en: 'Requests tracking', icon: icon('M12 8v4l3 2M4 12a8 8 0 1 1 16 0 8 8 0 0 1-16 0z') },
      // US-055 — inbox « Mes approbations » (P02). Rendue seulement si la route est ouverte au rôle
      // (routeAccess : roles{P02}) — masquée, pas grisée, pour tout autre profil (R-ACC-06 / R5).
      { path: '/mes-approbations', label: 'Mes approbations', en: 'My approvals', icon: icon('M9 12l2 2 4-4M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0z') },
    ],
  },
  {
    label: 'Connaissance',
    items: [
      // Séparation nette Recherche (BC-07) ≠ Knowledge Centre (BC-06) — plus de libellé combiné.
      { path: '/recherche', label: 'Recherche', en: 'Search', icon: icon('M3 5a2 2 0 0 1 2-2h6v18H5a2 2 0 0 1-2-2zM13 3h6a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-6z') },
      { path: '/knowledge-centre', label: 'Knowledge Centre', en: 'Knowledge Centre', icon: icon('M4 5a2 2 0 0 1 2-2h9l5 5v11a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2zM14 3v6h6') },
    ],
  },
  {
    label: 'Gouvernance',
    items: [
      // US-008 : la visibilité est portée par la table rôle → route (routeAccess), plus par des drapeaux
      // ad hoc. /audit = roles{P07} (ADR-022) ; /administration = AdministerAccess (R-ACC-06) — non rendus sinon.
      { path: '/audit', label: 'Journal d’audit', en: 'Audit trail', icon: icon('M4 6h16M4 12h16M4 18h10') },
      { path: '/administration', label: 'Administration des accès', en: 'Access administration', icon: icon('M12 3l7 4v5c0 4-3 7-7 8-4-1-7-4-7-8V7z') },
    ],
  },
];

// Hors sections (handoff-dev §A) : vue mobile SG (rendue plein écran hors shell — lien de commodité).
export const NAV_FOOT: NavItem[] = [
  { path: '/m/missions', label: 'Consultation SG (mobile)', en: 'SG mobile consultation', icon: icon('M7 3h10v18H7zM11 18h2') },
];

/** Onglet actif = plus long préfixe de nav correspondant au chemin courant (conservé de l'ancien AppShell). */
export function activeNavPath(path: string): string {
  const all = [...NAV_GROUPS.flatMap((g) => g.items), ...NAV_FOOT];
  const match = all
    .filter((n) => n.path !== '/' && path.startsWith(n.path))
    .sort((a, b) => b.path.length - a.path.length)[0];
  return match?.path ?? '/';
}

function NavLink({ item, active, onNavigate }: { item: NavItem; active: boolean; onNavigate: () => void }) {
  return (
    <a
      href={`#${item.path}`}
      className={active ? 'active' : undefined}
      aria-current={active ? 'page' : undefined}
      title={item.en}
      onClick={onNavigate}
    >
      {item.icon}
      {item.label}
    </a>
  );
}

export function AppShell({ children }: { children: ReactNode }) {
  const path = useCurrentPath();
  const active = activeNavPath(path);
  const { persona, setPersona } = useProfile();
  const [navOpen, setNavOpen] = useState(false);

  // Ferme le drawer après navigation (mobile < 900px).
  const closeDrawer = () => setNavOpen(false);

  function onSearch(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    // La TopBar alimente /recherche (BC-07). On transmet le terme saisi via le relais mémoire (le hash
    // ne porte pas de query string) ; l'écran de recherche le consomme au montage et lance la recherche.
    const q = new FormData(e.currentTarget).get('q');
    setPendingSearchTerm(typeof q === 'string' ? q.trim() : '');
    navigate('/recherche');
  }

  return (
    <div className="shell">
      <a className="skip" href="#main">
        Aller au contenu principal
      </a>

      {/* TopBar (couche partagée) : marque + bannière permanente « Mode simulé » (US-093). */}
      <header className="topbar">
        <button
          type="button"
          className="iconbtn navtoggle"
          aria-label="Ouvrir la navigation"
          aria-expanded={navOpen}
          aria-controls="app-nav"
          onClick={() => setNavOpen((v) => !v)}
        >
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true" width={20} height={20}>
            <path d="M4 6h16M4 12h16M4 18h16" />
          </svg>
        </button>

        <button
          type="button"
          className="logo"
          onClick={() => navigate('/')}
          aria-label="eDataDoc — accueil"
          style={{ border: 'none', background: 'none', cursor: 'pointer', color: 'inherit' }}
        >
          <span className="e">e</span>DataDoc
        </button>

        {/* US-093 — garde-fou permanent : jamais confondu avec une authentification réelle. */}
        <span
          className="simbanner"
          role="note"
          aria-label="Mode simulé : connexion par profil, sans authentification réelle (MVP). Les autorisations restent décidées côté serveur."
          title="Connexion par profil, sans authentification réelle (MVP). Les autorisations restent décidées côté serveur."
        >
          <span aria-hidden="true">⚠</span> Mode simulé
        </span>

        <form onSubmit={onSearch} role="search" style={{ flex: 1, maxWidth: 440, display: 'flex' }}>
          <input
            className="search"
            name="q"
            placeholder="Rechercher une mission, un document…"
            aria-label="Recherche globale"
            style={{ width: '100%' }}
          />
        </form>

        <div className="spacer" />

        <button
          type="button"
          className="bell"
          aria-label="Centre de notifications"
          aria-current={currentPath() === '/notifications' ? 'page' : undefined}
          onClick={() => navigate('/notifications')}
        >
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true" width={20} height={20}>
            <path d="M6 8a6 6 0 1 1 12 0c0 7 3 8 3 8H3s3-1 3-8M10 21h4" />
          </svg>
        </button>

        <ProfileSwitcher
          options={PERSONAS.map((p) => ({ code: p.code, label: p.label, role: p.role, short: p.short }))}
          currentCode={persona.code}
          onSelect={(code) => setPersona(code as typeof persona.code)}
        />
      </header>

      <div className="body">
        {/* Scrim de fermeture du drawer (mobile). */}
        {navOpen ? (
          <button type="button" className="navscrim" aria-label="Fermer la navigation" onClick={closeDrawer} />
        ) : null}

        <nav id="app-nav" className={navOpen ? 'nav open' : 'nav'} aria-label="Navigation principale">
          {NAV_GROUPS.map((group) => {
            // US-008 / ADR-031 — Moindre privilège UI généralisé : chaque item de nav est filtré par la
            // table rôle → route (routeAccess). Un item non ouvert au rôle courant est NON rendu (pas grisé,
            // pas cliquable-puis-refusé, R-ACC-06 / R5) — zéro cul-de-sac. Le serveur reste l'autorité.
            const items = group.items.filter((it) => isRouteAllowed(persona.code, it.path));
            if (items.length === 0) return null;
            return (
              <div className="navgroup" key={group.label}>
                <p className="grouplabel">{group.label}</p>
                {items.map((it) => (
                  <NavLink key={it.path} item={it} active={active === it.path} onNavigate={closeDrawer} />
                ))}
              </div>
            );
          })}
          {(() => {
            // Même filtre pour les liens hors sections (vue mobile SG /m/missions — ReadDocument).
            const footItems = NAV_FOOT.filter((it) => isRouteAllowed(persona.code, it.path));
            if (footItems.length === 0) return null;
            return (
              <div className="navgroup navfoot">
                {footItems.map((it) => (
                  <NavLink key={it.path} item={it} active={active === it.path} onNavigate={closeDrawer} />
                ))}
              </div>
            );
          })()}
        </nav>

        <div className="main" id="main" tabIndex={-1}>
          <div className="content">{children}</div>
        </div>
      </div>
    </div>
  );
}
