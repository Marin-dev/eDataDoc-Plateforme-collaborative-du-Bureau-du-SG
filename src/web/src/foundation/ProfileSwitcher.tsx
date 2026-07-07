import { useEffect, useRef, useState, type KeyboardEvent } from 'react';

// ProfileSwitcher — mapping 1:1 avec `.profile` / `.avatar` de ui-kit.css. Composant PUR (aucun
// contexte) : l'AppShell le câble à la connexion simulée. Rappel sécurité : ce sélecteur est une
// commodité d'UI ; l'identité et TOUTES les décisions d'autorisation restent CÔTÉ SERVEUR.
// R3 : menu ARIA (`aria-haspopup`/`aria-expanded`), Échap ferme + rend le focus, flèches ↑/↓.
export interface ProfileOption {
  code: string;
  /** Libellé FR affiché. */
  label: string;
  /** Rôle canonique (contexte). */
  role: string;
  /** Forme courte affichée dans la barre. */
  short: string;
}

export interface ProfileSwitcherProps {
  options: ProfileOption[];
  currentCode: string;
  onSelect: (code: string) => void;
}

function initials(label: string): string {
  const parts = label.split(/[\s.]+/).filter(Boolean);
  return ((parts[0]?.[0] ?? '') + (parts[1]?.[0] ?? '')).toUpperCase() || label.slice(0, 2).toUpperCase();
}

export function ProfileSwitcher({ options, currentCode, onSelect }: ProfileSwitcherProps) {
  const [open, setOpen] = useState(false);
  const btnRef = useRef<HTMLButtonElement>(null);
  const menuRef = useRef<HTMLUListElement>(null);
  const current = options.find((o) => o.code === currentCode) ?? options[0];

  useEffect(() => {
    if (!open) return;
    const first = menuRef.current?.querySelector<HTMLElement>('[role="menuitemradio"]');
    first?.focus();
    function onDocClick(e: MouseEvent) {
      if (!menuRef.current?.contains(e.target as Node) && !btnRef.current?.contains(e.target as Node)) {
        setOpen(false);
      }
    }
    document.addEventListener('mousedown', onDocClick);
    return () => document.removeEventListener('mousedown', onDocClick);
  }, [open]);

  function close(returnFocus = true) {
    setOpen(false);
    if (returnFocus) btnRef.current?.focus();
  }

  function onMenuKeyDown(e: KeyboardEvent<HTMLUListElement>) {
    const items = Array.from(menuRef.current?.querySelectorAll<HTMLElement>('[role="menuitemradio"]') ?? []);
    const idx = items.indexOf(document.activeElement as HTMLElement);
    if (e.key === 'Escape') {
      e.preventDefault();
      close();
    } else if (e.key === 'ArrowDown') {
      e.preventDefault();
      items[(idx + 1) % items.length]?.focus();
    } else if (e.key === 'ArrowUp') {
      e.preventDefault();
      items[(idx - 1 + items.length) % items.length]?.focus();
    } else if (e.key === 'Home') {
      e.preventDefault();
      items[0]?.focus();
    } else if (e.key === 'End') {
      e.preventDefault();
      items[items.length - 1]?.focus();
    }
  }

  return (
    <div style={{ position: 'relative' }}>
      <button
        type="button"
        className="profile"
        ref={btnRef}
        aria-haspopup="menu"
        aria-expanded={open}
        // R4 (bilingue) : libellé FR affiché + terme canonique EN « Access Profile » en aria.
        aria-label={`Profil actif (Access Profile) : ${current.label} — ${current.role}. Changer de profil.`}
        onClick={() => setOpen((v) => !v)}
      >
        <span className="avatar" aria-hidden="true">{initials(current.label)}</span>
        {current.short}
      </button>
      {open ? (
        <ul
          ref={menuRef}
          role="menu"
          aria-label="Choisir un profil simulé"
          onKeyDown={onMenuKeyDown}
          style={{
            position: 'absolute',
            right: 0,
            top: 'calc(100% + 6px)',
            zIndex: 6,
            minWidth: 260,
            listStyle: 'none',
            margin: 0,
            padding: 6,
            background: 'var(--bg)',
            color: 'var(--fg)',
            border: '1px solid var(--stroke)',
            borderRadius: 'var(--radius-m)',
            boxShadow: 'var(--shadow-over)',
          }}
        >
          {options.map((o) => (
            <li key={o.code} role="none">
              <button
                type="button"
                role="menuitemradio"
                aria-checked={o.code === currentCode}
                onClick={() => {
                  onSelect(o.code);
                  close();
                }}
                style={{
                  display: 'flex',
                  flexDirection: 'column',
                  gap: 2,
                  width: '100%',
                  textAlign: 'left',
                  border: 'none',
                  background: o.code === currentCode ? 'var(--subtle)' : 'transparent',
                  color: 'inherit',
                  padding: '8px 12px',
                  borderRadius: 'var(--radius-s)',
                  cursor: 'pointer',
                  minHeight: 44,
                }}
              >
                <span style={{ fontWeight: 600 }}>
                  {o.code === currentCode ? '✓ ' : ''}
                  {o.label}
                </span>
                <span style={{ fontSize: 12, color: 'var(--fg2)' }}>{o.code} · {o.role}</span>
              </button>
            </li>
          ))}
        </ul>
      ) : null}
    </div>
  );
}
