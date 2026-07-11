import { useRef, useState, type KeyboardEvent, type ReactNode } from 'react';

// Tabs — mapping 1:1 avec `.tabs .tab[aria-selected] .panel[hidden]` de ui-kit.css.
// R3 : patron ARIA tablist/tab/tabpanel complet — roving tabindex, flèches ←/→, Home/End.
export interface TabItem {
  id: string;
  label: ReactNode;
  /**
   * Terme canonique EN (bilingue). Convention R4 : le libellé FR reste le texte VISIBLE (et le nom
   * accessible), l'EN est porté par `title` de l'onglet — jamais accolé en clair au libellé.
   */
  en?: string;
  panel: ReactNode;
}

export interface TabsProps {
  tabs: TabItem[];
  /** Onglet initial (id) — non contrôlé ; sinon `value` + `onChange` pour le mode contrôlé. */
  defaultTabId?: string;
  value?: string;
  onChange?: (id: string) => void;
  /** Libellé accessible du tablist. */
  label: string;
}

export function Tabs({ tabs, defaultTabId, value, onChange, label }: TabsProps) {
  const [internal, setInternal] = useState(defaultTabId ?? tabs[0]?.id);
  const selected = value ?? internal;
  const refs = useRef<Record<string, HTMLButtonElement | null>>({});

  function select(id: string) {
    if (value === undefined) setInternal(id);
    onChange?.(id);
  }

  function onKeyDown(e: KeyboardEvent<HTMLDivElement>) {
    const idx = tabs.findIndex((t) => t.id === selected);
    if (idx < 0) return;
    let next = -1;
    if (e.key === 'ArrowRight') next = (idx + 1) % tabs.length;
    else if (e.key === 'ArrowLeft') next = (idx - 1 + tabs.length) % tabs.length;
    else if (e.key === 'Home') next = 0;
    else if (e.key === 'End') next = tabs.length - 1;
    if (next >= 0) {
      e.preventDefault();
      const id = tabs[next].id;
      select(id);
      refs.current[id]?.focus();
    }
  }

  return (
    <>
      <div className="tabs" role="tablist" aria-label={label} onKeyDown={onKeyDown}>
        {tabs.map((t) => {
          const active = t.id === selected;
          return (
            <button
              key={t.id}
              type="button"
              className="tab"
              role="tab"
              id={`tab-${t.id}`}
              aria-controls={`panel-${t.id}`}
              aria-selected={active}
              tabIndex={active ? 0 : -1}
              title={t.en}
              ref={(el) => {
                refs.current[t.id] = el;
              }}
              onClick={() => select(t.id)}
            >
              {t.label}
            </button>
          );
        })}
      </div>
      {tabs.map((t) => (
        <section
          key={t.id}
          className="panel"
          role="tabpanel"
          id={`panel-${t.id}`}
          aria-labelledby={`tab-${t.id}`}
          tabIndex={0}
          hidden={t.id !== selected}
        >
          {t.panel}
        </section>
      ))}
    </>
  );
}
