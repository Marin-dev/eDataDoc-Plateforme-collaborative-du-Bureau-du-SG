// BC-07 — Écran « Recherche » (US-080). Réf. maquette : livrables/02-ui/prototypes/recherche.html ;
// spec : livrables/02-ui/ecrans/recherche.md. DISTINCT du Knowledge Centre (BC-06) : cet écran
// retrouve un élément précis (recherche légère, non-IA, R-SRC-01) ; le KC se parcourt par catégories.
//
// REFONTE UI (ADR-024) : reconstruit en fondation eDataDoc (Tailwind + DaisyUI, thème « edatadoc »).
// Plus AUCUN @fluentui/react-components : la couche partagée (index.css : .searchbig-like, .card, .badge,
// .btn, .empty/.errorstate, .skeleton) + les composants fondation portent le rendu. La LOGIQUE et le
// CÂBLAGE sont conservés : `search()` (BC-07) contre le back local (:5000), débounce, 5 états.
//
// Cloisonnement (R-SRC-02) : le filtrage par droits est fait CÔTÉ SERVEUR — la réponse ne contient QUE
// des entrées autorisées ; un objet hors périmètre n'existe pas dans la liste (aucune fuite d'existence).
// Le filtre « Type » ci-dessous n'est qu'un affinage PRÉSENTATIONNEL des résultats DÉJÀ autorisés
// (jamais une décision d'accès). A11y (R3) : région live du nombre de résultats, clavier, badge de
// confidentialité jamais couleur seule (icône + libellé), libellé FR + canonique EN (R4).

import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { EmptyState, ErrorState, Skeleton, StatusBadge, type StatusTone } from '../../src/foundation';
import { type SearchKindCode, type SearchResultView, type SearchResults, search } from './searchApi';
import { rovingNextIndex, searchConfidentialityLabel, searchKindLabel } from './searchLabels';

type ViewState = 'idle' | 'loading' | 'ready' | 'empty' | 'invalid' | 'unauthorized' | 'unavailable' | 'error';

export interface SearchKnowledgeCentreProps {
  /** Ouvrir un résultat — action DANS la plateforme (mission liée / viewer M365, jamais externe). */
  onOpenResult?: (result: SearchResultView) => void;
  /** Action de sortie proposée dans les états non authentifié (jamais un cul-de-sac). */
  onExit?: () => void;
  /** Terme initial transmis par la TopBar (IM1) — pré-remplit le champ et lance la recherche au montage. */
  initialTerm?: string;
  /**
   * IM6 — Le rôle courant a-t-il accès au Knowledge Centre (BC-06) ? Faux => les affordances « Parcourir /
   * Ouvrir dans le Knowledge Centre » sont MASQUÉES (pas de rebond silencieux vers une route interdite ;
   * R5 masqué≠grisé). Calculé par le wrapper d'écran via `isRouteAllowed(persona, '/knowledge-centre')`.
   */
  canBrowseKnowledgeCentre?: boolean;
}

const DEBOUNCE_MS = 300;

/** Ton du badge de type (jamais couleur seule) : Référence en info, le reste neutre. */
function kindTone(kind: SearchKindCode): StatusTone {
  return kind === 'KnowledgeItem' ? 'info' : 'neutral';
}

const IconSearch = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
    <circle cx="11" cy="11" r="7" />
    <path d="m21 21-4.3-4.3" />
  </svg>
);

export function SearchKnowledgeCentre({ onOpenResult, onExit, initialTerm = '', canBrowseKnowledgeCentre = false }: SearchKnowledgeCentreProps) {
  const [term, setTerm] = useState(initialTerm);
  const [state, setState] = useState<ViewState>('idle');
  const [results, setResults] = useState<SearchResults | null>(null);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [typeFilter, setTypeFilter] = useState<SearchKindCode | 'All'>('All');
  const [directionFilter, setDirectionFilter] = useState<string>('All');
  const abortRef = useRef<AbortController | null>(null);
  const timerRef = useRef<ReturnType<typeof setTimeout> | null>(null);

  const runSearch = useCallback(async (raw: string) => {
    const trimmed = raw.trim();
    if (trimmed.length === 0) {
      abortRef.current?.abort();
      setResults(null);
      setSelectedId(null);
      setState('idle');
      return;
    }

    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setState('loading');

    const outcome = await search({ term: trimmed }, controller.signal);
    if (controller.signal.aborted) return;

    switch (outcome.kind) {
      case 'ok':
        setResults(outcome.results);
        setSelectedId(outcome.results.items[0]?.entryId ?? null);
        setState(outcome.results.items.length === 0 ? 'empty' : 'ready');
        break;
      case 'invalid':
        setState('invalid');
        break;
      case 'unauthorized':
        setState('unauthorized');
        break;
      case 'unavailable':
        setState('unavailable');
        break;
      default:
        setState('error');
        break;
    }
  }, []);

  // Débounce côté client : évite une requête par frappe (R-SRC-01, requête légère).
  const onChangeTerm = useCallback(
    (value: string) => {
      setTerm(value);
      if (timerRef.current) clearTimeout(timerRef.current);
      timerRef.current = setTimeout(() => void runSearch(value), DEBOUNCE_MS);
    },
    [runSearch],
  );

  useEffect(
    () => () => {
      abortRef.current?.abort();
      if (timerRef.current) clearTimeout(timerRef.current);
    },
    [],
  );

  // IM1 : terme transmis par la TopBar → lance la recherche UNE fois au montage (pas de re-saisie).
  useEffect(() => {
    if (initialTerm.trim().length > 0) void runSearch(initialTerm);
    // Montage uniquement : `runSearch` est stable, `initialTerm` est un instantané consommé une fois.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  // Facettes DIRECTION (Department affiché « Direction », ADR-023) construites UNIQUEMENT à partir des
  // résultats DÉJÀ autorisés (spec l.39) — jamais une source de nouvelles Directions.
  const directionOptions = useMemo(() => {
    const set = new Set<string>();
    for (const r of results?.items ?? []) if (r.departmentCode) set.add(r.departmentCode);
    return [...set].sort((a, b) => a.localeCompare(b));
  }, [results]);

  // Affinage PRÉSENTATIONNEL (jamais un contrôle d'accès) des résultats DÉJÀ autorisés par le serveur.
  const visibleItems = useMemo(() => {
    const items = results?.items ?? [];
    return items.filter(
      (r) =>
        (typeFilter === 'All' || r.kind === typeFilter) &&
        (directionFilter === 'All' || r.departmentCode === directionFilter),
    );
  }, [results, typeFilter, directionFilter]);

  const resultCountLabel = useMemo(() => {
    if (state !== 'ready' && state !== 'empty') return '';
    const n = results?.totalAuthorized ?? 0;
    return n === 0 ? 'Aucun résultat' : `${n} résultat${n > 1 ? 's' : ''} autorisé${n > 1 ? 's' : ''}`;
  }, [state, results]);

  const selected = visibleItems.find((r) => r.entryId === selectedId) ?? visibleItems[0] ?? null;

  return (
    <section aria-labelledby="search-title" lang="fr">
      <div className="crumb">
        <a href="#/">Connaissance</a> › Recherche
      </div>
      <div className="pagehead">
        <h1 id="search-title">Recherche</h1>
        <div className="sub" title="Search">
          Retrouver un élément précis à travers missions, documents et références — recherche légère, sans IA,
          aucune sortie de données.
        </div>
      </div>

      {/* Champ de recherche proéminent (miroir du champ TopBar) */}
      <div
        className="flex max-w-[760px] items-center gap-2.5 rounded-m border border-stroke bg-surface py-1.5 pl-3.5 pr-2 shadow-card focus-within:border-brand"
        role="search"
      >
        <span className="text-brand [&>svg]:h-5 [&>svg]:w-5">{IconSearch}</span>
        <input
          value={term}
          onChange={(e) => onChangeTerm(e.target.value)}
          onKeyDown={(e) => {
            if (e.key === 'Enter') void runSearch(term);
          }}
          placeholder="Rechercher un document, une mission, une référence…"
          aria-label="Terme de recherche (Search) — documents, missions, personnes, références"
          aria-controls="search-results"
          className="flex-1 border-none bg-transparent text-base text-ink outline-none"
        />
        <button type="button" className="btn primary" onClick={() => void runSearch(term)}>
          Rechercher
        </button>
      </div>

      {/* FilterBar — affinage présentationnel (Type · Direction) des résultats déjà autorisés serveur.
          La facette Date est descopée au MVP (index sans date fiable) — arbitré par ADR-029. */}
      {(state === 'ready' || state === 'empty') && (
        <div className="my-4 flex flex-wrap items-center gap-2.5" role="group" aria-label="Filtres de recherche">
          <span className="text-xs font-semibold uppercase tracking-wide text-ink-soft">Filtrer</span>
          <select
            className="select w-auto min-w-[160px] py-1.5"
            aria-label="Type de résultat"
            value={typeFilter}
            onChange={(e) => setTypeFilter(e.target.value as SearchKindCode | 'All')}
          >
            <option value="All">Tous les types</option>
            <option value="Mission">Mission</option>
            <option value="Document">Document</option>
            <option value="Person">Personne</option>
            <option value="KnowledgeItem">Référence</option>
          </select>
          {/* Facette Direction (Department affiché « Direction », ADR-023) — options depuis les résultats autorisés. */}
          <select
            className="select w-auto min-w-[160px] py-1.5"
            aria-label="Direction (Department)"
            title="Department"
            value={directionFilter}
            onChange={(e) => setDirectionFilter(e.target.value)}
            disabled={directionOptions.length === 0}
          >
            <option value="All">Toutes les Directions</option>
            {directionOptions.map((code) => (
              <option key={code} value={code}>
                {code}
              </option>
            ))}
          </select>
          {(typeFilter !== 'All' || directionFilter !== 'All') && (
            <button
              type="button"
              className="btn ghost"
              onClick={() => {
                setTypeFilter('All');
                setDirectionFilter('All');
              }}
            >
              Réinitialiser
            </button>
          )}
        </div>
      )}

      {/* Région live : annonce le nombre de résultats après chaque requête (R3). */}
      <div id="search-results" role="status" aria-live="polite">
        {resultCountLabel && (
          <p className="my-3 text-[13px] text-ink-soft">
            {resultCountLabel} pour « {results?.normalizedQuery || term} ».{' '}
            <span className="v">Les éléments hors de votre périmètre ne sont pas listés (R-SRC-02).</span>
          </p>
        )}

        {state === 'idle' && <IdleHint />}
        {state === 'loading' && <LoadingState />}
        {state === 'empty' && <EmptyResults canBrowse={canBrowseKnowledgeCentre} onExit={onExit} />}
        {state === 'invalid' && <InvalidState />}
        {state === 'unauthorized' && <UnauthorizedState onExit={onExit} />}
        {(state === 'unavailable' || state === 'error') && <ErrorResults onRetry={() => void runSearch(term)} />}
        {state === 'ready' && (
          <div className="grid grid-cols-1 items-start gap-5 md:grid-cols-[1.3fr_1fr]">
            <ResultsList
              items={visibleItems}
              selectedId={selected?.entryId ?? null}
              onSelect={(r) => setSelectedId(r.entryId)}
              onOpenResult={onOpenResult}
            />
            <PreviewPane result={selected} onOpenResult={onOpenResult} canBrowseKnowledgeCentre={canBrowseKnowledgeCentre} />
          </div>
        )}
      </div>
    </section>
  );
}

function IdleHint() {
  return (
    <div className="card" role="note">
      <p className="m-0 text-ink-soft">
        Saisissez un terme pour rechercher parmi les documents, missions et références auxquels vous avez accès.
      </p>
    </div>
  );
}

function LoadingState() {
  return (
    <div className="grid grid-cols-1 items-start gap-5 md:grid-cols-[1.3fr_1fr]" aria-busy="true">
      <Skeleton lines={4} variant="row" label="Recherche en cours…" />
      <div className="card">
        <Skeleton lines={4} />
      </div>
    </div>
  );
}

function EmptyResults({ canBrowse, onExit }: { canBrowse: boolean; onExit?: () => void }) {
  // Vide guidant, pas un cul-de-sac (R2). Aucune existence d'objet non autorisé n'est suggérée.
  // IM6 : l'action « Parcourir le Knowledge Centre » n'est proposée qu'aux rôles qui y ont accès — sinon
  // on offre une sortie neutre (retour accueil), sans rebond vers une route interdite. Le champ de
  // recherche ci-dessus reste, dans les deux cas, le chemin de reprise principal.
  return (
    <div className="card">
      <EmptyState
        title="Aucun résultat"
        description={
          canBrowse
            ? 'Aucun élément autorisé ne correspond à votre recherche. Essayez un autre terme, ajustez les filtres, ou parcourez le Knowledge Centre.'
            : 'Aucun élément autorisé ne correspond à votre recherche. Essayez un autre terme ou ajustez les filtres.'
        }
        action={
          canBrowse
            ? { label: 'Parcourir le Knowledge Centre', onClick: () => (window.location.hash = '#/knowledge-centre') }
            : { label: "Revenir à l'accueil", onClick: () => onExit?.() }
        }
        glyph="⌕"
      />
    </div>
  );
}

function InvalidState() {
  return (
    <div className="card" role="alert">
      <div className="empty">
        <span className="ill" aria-hidden="true">
          !
        </span>
        <h4>Recherche invalide</h4>
        <p>Votre recherche contient des caractères non autorisés ou est trop longue. Simplifiez le terme.</p>
      </div>
    </div>
  );
}

function UnauthorizedState({ onExit }: { onExit?: () => void }) {
  return (
    <div className="card">
      <EmptyState
        title="Session expirée"
        description="Reconnectez-vous pour effectuer une recherche."
        action={{ label: "Revenir à l'accueil", onClick: () => onExit?.() }}
        glyph="⟳"
      />
    </div>
  );
}

function ErrorResults({ onRetry }: { onRetry: () => void }) {
  return (
    <div className="card">
      <ErrorState
        title="Recherche momentanément indisponible"
        description="Une erreur est survenue. Aucun résultat partiel n’est affiché. Vous pouvez réessayer."
        action={{ label: 'Réessayer', onClick: onRetry }}
      />
    </div>
  );
}

/** Icône de type de résultat (décorative). */
function KindIcon() {
  return (
    <span
      className="flex h-[38px] w-[38px] flex-none items-center justify-center rounded-s bg-brand-subtle text-brand [&>svg]:h-5 [&>svg]:w-5"
      aria-hidden="true"
    >
      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
        <path d="M6 2h9l5 5v15H6z" />
        <path d="M14 2v6h6" />
      </svg>
    </span>
  );
}

export function ResultsList({
  items,
  onOpenResult,
  selectedId,
  onSelect,
}: {
  items: SearchResultView[];
  onOpenResult?: (result: SearchResultView) => void;
  selectedId?: string | null;
  onSelect?: (result: SearchResultView) => void;
}) {
  const activate = (r: SearchResultView) => (onSelect ? onSelect(r) : onOpenResult?.(r));
  const optionRefs = useRef<Record<string, HTMLButtonElement | null>>({});

  const selectedIndex = items.findIndex((r) => r.entryId === selectedId);
  // Roving : la première option est focusable par défaut si aucune n'est sélectionnée.
  const rovingIndex = selectedIndex >= 0 ? selectedIndex : 0;

  // US-080 — Navigation clavier ROVING ↑/↓ (+ Home/End) : déplace la sélection ET le focus entre options.
  const onKeyDown = (e: React.KeyboardEvent<HTMLUListElement>) => {
    const next = rovingNextIndex(e.key, rovingIndex, items.length);
    if (next < 0) return;
    e.preventDefault();
    const target = items[next];
    onSelect?.(target);
    optionRefs.current[target.entryId]?.focus();
  };

  return (
    <ul className="flex flex-col" role="listbox" aria-label="Résultats de recherche" onKeyDown={onKeyDown}>
      {items.map((r, i) => {
        const kind = searchKindLabel(r.kind);
        const conf = searchConfidentialityLabel(r.confidentiality);
        const isSelected = r.entryId === selectedId;
        return (
          <li key={r.entryId} role="option" aria-selected={isSelected}>
            <button
              type="button"
              // Roving tabindex : une seule option tabbable (celle active) ; les flèches déplacent le focus.
              tabIndex={i === rovingIndex ? 0 : -1}
              ref={(el) => {
                optionRefs.current[r.entryId] = el;
              }}
              onClick={() => activate(r)}
              className={`flex w-full items-start gap-3 rounded-m border p-3 text-left ${
                isSelected ? 'border-brand bg-brand-subtle' : 'border-transparent border-b-stroke-soft hover:bg-canvas'
              }`}
            >
              <KindIcon />
              <span className="min-w-0 flex-1">
                <span className="block font-semibold text-ink">{r.title}</span>
                <span className="mt-1 flex flex-wrap items-center gap-2 text-xs text-ink-soft">
                  <StatusBadge tone={kindTone(r.kind)} en={kind.en}>
                    {kind.fr}
                  </StatusBadge>
                  {/* US-080 — Marqueur « Publié / Version faisant foi » sur le résultat autoritaire (RUX3). */}
                  {r.isAuthoritative && (
                    <StatusBadge tone="success" en="Published / Source of truth">
                      <span aria-hidden="true">✓ </span>Publié
                    </StatusBadge>
                  )}
                  {r.departmentCode && (
                    <span aria-label={`Direction : ${r.departmentCode} (Department)`} title="Department">
                      {r.departmentCode}
                    </span>
                  )}
                  {r.missionRef && <span aria-label={`Mission : ${r.missionRef}`}>{r.missionRef}</span>}
                  {/* Pastille de confidentialité : icône + libellé (R3), niveau C0/C1 sans marqueur. */}
                  {conf.tone !== 'none' && (
                    <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>
                      <span aria-hidden="true">🔒 </span>
                      {conf.fr}
                    </StatusBadge>
                  )}
                </span>
              </span>
            </button>
          </li>
        );
      })}
    </ul>
  );
}

/** Aperçu in-app du résultat sélectionné — aucune donnée ne sort (résidence M365/SharePoint). */
function PreviewPane({
  result,
  onOpenResult,
  canBrowseKnowledgeCentre,
}: {
  result: SearchResultView | null;
  onOpenResult?: (result: SearchResultView) => void;
  canBrowseKnowledgeCentre: boolean;
}) {
  if (!result) {
    return (
      <aside className="card" aria-label="Aperçu">
        <p className="m-0 text-ink-soft">Sélectionnez un résultat pour l’aperçu.</p>
      </aside>
    );
  }
  const kind = searchKindLabel(result.kind);
  const conf = searchConfidentialityLabel(result.confidentiality);
  // Le pont vers le Knowledge Centre n'a de sens que pour un rapport/référence ET si le rôle courant y a
  // accès (IM6 : sinon l'affordance est masquée — pas de rebond silencieux vers une route interdite).
  const canOpenInKc = canBrowseKnowledgeCentre && (result.kind === 'Mission' || result.kind === 'KnowledgeItem');
  return (
    <aside className="card sticky top-4" aria-live="polite" aria-label="Aperçu du résultat sélectionné">
      <h3>{result.title}</h3>
      <div className="rounded-m border border-dashed border-stroke bg-surface-alt p-5 text-center text-[13px] text-ink-soft">
        Aperçu rendu <b>dans la plateforme</b> (M365/SharePoint).
        <br />
        Aucun contenu n’est envoyé à un service externe.
      </div>
      <div className="my-3.5">
        <div className="flex items-center justify-between border-b border-stroke-soft py-2 text-[13px]">
          <span className="text-ink-soft">Type</span>
          <StatusBadge tone={kindTone(result.kind)} en={kind.en}>
            {kind.fr}
          </StatusBadge>
        </div>
        {/* US-080 — Statut de publication de l'objet ouvert (RUX3 : la version faisant foi est évidente). */}
        {result.isAuthoritative && (
          <div className="flex items-center justify-between border-b border-stroke-soft py-2 text-[13px]">
            <span className="text-ink-soft">Statut</span>
            <StatusBadge tone="success" en="Published / Source of truth">
              <span aria-hidden="true">✓ </span>Publié · Version faisant foi
            </StatusBadge>
          </div>
        )}
        {result.departmentCode && (
          <div className="flex items-center justify-between border-b border-stroke-soft py-2 text-[13px]">
            <span className="text-ink-soft">Direction</span>
            <span title="Department">{result.departmentCode}</span>
          </div>
        )}
        {conf.tone !== 'none' && (
          <div className="flex items-center justify-between py-2 text-[13px]">
            <span className="text-ink-soft">Confidentialité</span>
            <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>
              {conf.fr}
            </StatusBadge>
          </div>
        )}
      </div>
      <div className="flex flex-col gap-2">
        {onOpenResult && (
          <button
            type="button"
            className="btn primary w-full justify-center"
            onClick={() => onOpenResult(result)}
          >
            Ouvrir {result.missionRef || result.kind === 'Mission' ? 'la mission liée' : 'le résultat'}
          </button>
        )}
        {canOpenInKc && (
          <a className="btn w-full justify-center" href="#/knowledge-centre">
            Ouvrir dans le Knowledge Centre
          </a>
        )}
      </div>
    </aside>
  );
}
