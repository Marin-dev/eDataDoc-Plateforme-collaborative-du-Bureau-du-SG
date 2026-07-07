// BC-01 — Écran « Calendrier des missions » (Missions Calendar), lecture (US-010 / US-013).
//
// REFONTE UI (ADR-024) : reconstruit sur la FONDATION reskinnée + classes CSS sémantiques de
// src/index.css (`.card .btn .segmented .crumb .pagehead-row .actions .badge .b-* .dl .empty
// .errorstate .denied .skeleton .select .legend?`) + utilitaires Tailwind là où la maquette diverge
// (grille mois). Il n'utilise PLUS @fluentui/react-components. Cible visuelle :
// livrables/02-ui/prototypes/calendrier-missions.html.
//
// La LOGIQUE et le CÂBLAGE sont conservés : lecture via calendarApi.getCalendar(window) contre le back
// local ; états gérés à l'identique (loading/ready/empty/error/forbidden/unavailable). Les libellés
// d'état et de confidentialité viennent de planningLabels (DEC-0021, R4) : JAMAIS recalculés, JAMAIS
// portés par la couleur seule (R3, toujours doublés d'un libellé FR + terme EN canonique en title/aria).
//
// Cloisonnement (R5) garanti EN AMONT côté serveur : un engagement hors périmètre n'est jamais reçu
// (non-rendu, pas de grisage — R-ENG-03 / SEC-REQ-08). Le titre d'un engagement fortement confidentiel
// est déjà neutralisé côté serveur pour un non-habilité (calendarApi) : le composant l'affiche tel quel
// et ne l'expose jamais au-delà de ce que l'API a autorisé. États (R2, « zéro cul-de-sac ») : chargement
// (skeleton, pas de cadre blanc), vide (guidant, sortie), succès, erreur (reprise), accès refusé (neutre).

import { useCallback, useEffect, useRef, useState, type KeyboardEvent } from 'react';
import {
  ErrorState,
  PermissionDeniedState,
  Skeleton,
  StatusBadge,
  type StatusTone,
} from '../../src/foundation';
import {
  type CalendarApi,
  type CalendarFilters,
  type CalendarWindow,
  type EngagementCalendarItem,
} from './calendarApi';
import {
  confidentialityLabel,
  confidentialityOptions,
  decisionStatusLabel,
  engagementTypeLabel,
  engagementTypeOptions,
} from './planningLabels';

type ViewState = 'loading' | 'ready' | 'empty' | 'error' | 'forbidden' | 'unavailable';

/** Vue courante du calendrier (SegmentedControl mois/semaine/liste — état persistant en session). */
type CalendarViewMode = 'month' | 'week' | 'list';

/** Ton du StatusBadge fondation à partir du ton design-system (info/success/neutral). */
const STATUS_TONE: Record<'info' | 'success' | 'neutral', StatusTone> = {
  info: 'info',
  success: 'success',
  neutral: 'neutral',
};

export interface MissionsCalendarProps {
  api: CalendarApi;
  window: CalendarWindow;
  /** Action de sortie proposée dans les états Vide/Erreur (jamais un cul-de-sac) — ex. changer de période. */
  onChangePeriod?: () => void;
  /** Raccourci « + Créer une mission » (état Vide) — route /missions/nouvelle. */
  onCreateMission?: () => void;
  /**
   * Ouverture d'une ligne (US-021) — patron « ligne = lien » (cf. InvitationsList). Reçoit l'item COMPLET :
   * le wrapper d'écran route par `item.missionId` (espace mission US-021) quand une mission est provisionnée
   * et lisible, sinon par `item.engagementId` (espace engagement US-012) — jamais un cul-de-sac (R2, correctif
   * T-046). Optionnel : sans lui, les lignes restent en lecture seule (rétro-compatibilité, R-G6-RUNBOOK-02).
   */
  onOpenRow?: (item: EngagementCalendarItem) => void;
}

const IconPlus = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M12 5v14M5 12h14" /></svg>
);
const IconChevron = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true" className="h-[18px] w-[18px] text-ink-soft"><path d="M9 6l6 6-6 6" /></svg>
);

/** Ouverture d'une ligne au clavier (Entrée/Espace) — parité clavier/souris (R3). */
function onRowKey(event: KeyboardEvent<Element>, open: () => void) {
  if (event.key === 'Enter' || event.key === ' ') {
    event.preventDefault();
    open();
  }
}

/** Nom accessible + intention de la ligne selon qu'une mission est provisionnée (US-021) ou non (US-012). */
function rowAccessibleName(item: EngagementCalendarItem): string {
  return item.missionId
    ? `Ouvrir l'espace mission : ${item.title}`
    : `Ouvrir l'invitation : ${item.title}`;
}

export function MissionsCalendar({ api, window, onChangePeriod, onCreateMission, onOpenRow }: MissionsCalendarProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [items, setItems] = useState<EngagementCalendarItem[]>([]);
  const [viewMode, setViewMode] = useState<CalendarViewMode>('list');
  // US-010 (R-AUDIT-09) FilterBar : type d'engagement + niveau de confidentialité. Changement → RECHARGE
  // serveur (raffinage post-visibilité) : le front ne filtre jamais localement un objet de sécurité.
  const [filters, setFilters] = useState<CalendarFilters>({});
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;

    setState('loading');
    const result = await api.getCalendar(window, filters, controller.signal);
    if (controller.signal.aborted) return;

    switch (result.kind) {
      case 'ok':
        setItems(result.items);
        setState(result.items.length === 0 ? 'empty' : 'ready');
        break;
      case 'forbidden':
        setState('forbidden');
        break;
      case 'unavailable':
        setState('unavailable');
        break;
      default:
        setState('error');
        break;
    }
  }, [api, window, filters]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  return (
    <section aria-labelledby="calendar-title" aria-roledescription="Missions Calendar" lang="fr">
      {/* Fil d'ariane + en-tête (patron pilote) */}
      <div className="crumb"><a href="#/accueil">Accueil</a> › Calendrier des missions</div>
      <div className="pagehead-row">
        <div>
          <h1
            id="calendar-title"
            className="m-0 text-[26px] font-semibold text-brand"
            title="Engagement (Missions & Events)"
          >
            Calendrier des missions
          </h1>
          <p className="mt-1 text-[13px] text-ink-soft">
            Planifier et cadrer les engagements{' '}
            <span lang="en" title="Engagement / Mission Workspace" className="italic">(Engagement)</span>{' '}
            dans le temps.
          </p>
        </div>
        {onCreateMission ? (
          <div className="actions">
            <button type="button" className="btn primary" onClick={onCreateMission}>
              {IconPlus}Créer une mission
            </button>
          </div>
        ) : null}
      </div>

      {/* Barre d'outils : bascule de vue (SegmentedControl) + FilterBar (type + confidentialité). */}
      <div className="mt-3.5 mb-4 flex flex-wrap items-center gap-3 rounded-l border border-stroke bg-surface px-4 py-3">
        <div className="segmented" role="group" aria-label="Choisir la vue du calendrier">
          {(['month', 'week', 'list'] as const).map((mode) => (
            <button
              key={mode}
              type="button"
              aria-pressed={viewMode === mode}
              onClick={() => setViewMode(mode)}
            >
              {mode === 'month' ? 'Mois' : mode === 'week' ? 'Semaine' : 'Liste'}
            </button>
          ))}
        </div>

        {/* FilterBar (US-010) : recharge serveur au changement. Options = ensembles fermés du design-system. */}
        <div className="ml-auto flex flex-wrap items-center gap-2" role="group" aria-label="Filtrer le calendrier">
          <label className="flex items-center gap-1.5 text-[13px] text-ink-soft">
            <span>Type</span>
            <select
              className="select"
              aria-label="Filtrer par type d'engagement (Engagement type)"
              value={filters.type ?? ''}
              onChange={(e) => setFilters((f) => ({ ...f, type: e.target.value ? (e.target.value as CalendarFilters['type']) : undefined }))}
            >
              <option value="">Tous les types</option>
              {engagementTypeOptions.map((opt) => (
                <option key={opt.code} value={opt.code} title={opt.en}>{opt.fr}</option>
              ))}
            </select>
          </label>
          <label className="flex items-center gap-1.5 text-[13px] text-ink-soft">
            <span>Confidentialité</span>
            <select
              className="select"
              aria-label="Filtrer par niveau de confidentialité (Confidentiality level)"
              value={filters.confidentiality ?? ''}
              onChange={(e) => setFilters((f) => ({ ...f, confidentiality: e.target.value ? (e.target.value as CalendarFilters['confidentiality']) : undefined }))}
            >
              <option value="">Tous les niveaux</option>
              {confidentialityOptions.map((opt) => (
                <option key={opt.code} value={opt.code} title={opt.en}>{opt.fr}</option>
              ))}
            </select>
          </label>
          {(filters.type || filters.confidentiality) ? (
            <button type="button" className="btn" onClick={() => setFilters({})}>Réinitialiser</button>
          ) : null}
        </div>
      </div>

      {/* Région live : annonce les changements d'état aux lecteurs d'écran (R3). */}
      <div role="status" aria-live="polite">
        {state === 'loading' && <LoadingState />}
        {state === 'empty' && <EmptyView onCreate={onCreateMission} onChangePeriod={onChangePeriod} />}
        {state === 'forbidden' && (
          <PermissionDeniedState
            title="Accès non autorisé"
            description="Vous n'êtes pas habilité à consulter ce périmètre. Le serveur reste l'autorité."
            action={{ label: 'Revenir', onClick: () => onChangePeriod?.() }}
          />
        )}
        {(state === 'error' || state === 'unavailable') && (
          <ErrorState
            title="Impossible de charger le calendrier"
            description={
              state === 'unavailable'
                ? "Le service n'a pas répondu. Réessayez dans un instant."
                : 'Une erreur est survenue. Vous pouvez réessayer.'
            }
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        )}
        {state === 'ready' && <CalendarList items={items} viewMode={viewMode} onOpenRow={onOpenRow} />}
      </div>
    </section>
  );
}

// ---- État : chargement (skeleton, jamais un cadre blanc — R2) ------------------
function LoadingState() {
  return (
    <div className="card" aria-busy="true" aria-label="Chargement du calendrier">
      <Skeleton lines={1} label="Chargement du calendrier" />
      <div className="mt-2">
        <Skeleton lines={4} variant="row" label="Chargement des engagements" />
      </div>
    </div>
  );
}

// ---- État : vide (guidant, action de sortie — R2) ------------------------------
function EmptyView({ onCreate, onChangePeriod }: { onCreate?: () => void; onChangePeriod?: () => void }) {
  return (
    <div className="card empty" role="status">
      <span className="ill" aria-hidden="true">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}><rect x="3" y="4" width="18" height="17" rx="2" /><path d="M3 9h18M8 2v4M16 2v4" /></svg>
      </span>
      <h4>Aucune mission planifiée</h4>
      <p>
        Aucun engagement dans votre périmètre pour cette période. Créez votre première mission
        ou changez la période affichée.
      </p>
      <div className="flex flex-wrap justify-center gap-2.5">
        {onCreate ? (
          <button type="button" className="btn primary" onClick={onCreate}>
            {IconPlus}Créer votre première mission
          </button>
        ) : null}
        {onChangePeriod ? (
          <button type="button" className="btn" onClick={onChangePeriod}>Changer de période</button>
        ) : null}
      </div>
    </div>
  );
}

/**
 * Liste/vue des engagements visibles (export public préservé — screens.tsx/tests en dépendent).
 * `viewMode` optionnel : par défaut « list » (rendu dense lisible, cible mobile). Les vues Mois/Semaine
 * réutilisent la même source d'items filtrée serveur (aucun objet hors périmètre — R-ACC-06).
 */
export function CalendarList({ items, viewMode = 'list', onOpenRow }: { items: EngagementCalendarItem[]; viewMode?: CalendarViewMode; onOpenRow?: (item: EngagementCalendarItem) => void }) {
  if (viewMode === 'month') return <MonthView items={items} onOpenRow={onOpenRow} />;
  if (viewMode === 'week') return <WeekView items={items} onOpenRow={onOpenRow} />;

  const dateFmt = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium', timeStyle: 'short' });
  const navigable = typeof onOpenRow === 'function';
  return (
    <div className="card !p-1.5">
      <table>
        <caption className="visually-hidden">Missions de la période</caption>
        <thead>
          <tr>
            <th scope="col">Engagement</th>
            <th scope="col">Type</th>
            <th scope="col">Date</th>
            <th scope="col">Cycle de vie</th>
            <th scope="col">Confidentialité</th>
            {navigable ? <th scope="col"><span className="visually-hidden">Ouvrir</span></th> : null}
          </tr>
        </thead>
        <tbody>
          {items.map((item) => {
            const type = engagementTypeLabel(item.type);
            const status = decisionStatusLabel(item.decisionStatus);
            const conf = confidentialityLabel(item.confidentiality);
            // Patron « ligne = lien » (cf. InvitationsList) : la ligne ouvre l'espace mission (US-021) quand
            // une mission est provisionnée+lisible (item.missionId), sinon l'espace engagement (US-012) —
            // jamais un cul-de-sac (R2). Clavier (Enter/Espace) + focus visible (:focus-visible global) +
            // aria-label explicite (R3). RENDU navigable seulement si onOpenRow est fourni (rétro-compat).
            const open = navigable ? () => onOpenRow!(item) : undefined;
            return (
              <tr
                key={item.engagementId}
                {...(navigable
                  ? {
                      className: 'cursor-pointer',
                      role: 'link',
                      tabIndex: 0,
                      'aria-label': rowAccessibleName(item),
                      onClick: open,
                      onKeyDown: (event: KeyboardEvent<HTMLTableRowElement>) => onRowKey(event, open!),
                    }
                  : {})}
              >
                <td>
                  {/* « Mission » côté UI ; canonique EN en title/aria-label (DEC-0021, R4). Le titre
                      est déjà neutralisé serveur pour un non-habilité (R-ENG-03) : rendu tel quel. */}
                  <span className="font-semibold text-ink" title={`Engagement — ${type.en}`} aria-label={`Mission (Engagement) : ${item.title}`}>
                    {item.title}
                  </span>
                </td>
                <td className="v" title={type.en}>{type.fr}</td>
                <td className="v">
                  <time dateTime={item.start}>{dateFmt.format(new Date(item.start))}</time>
                </td>
                <td>
                  {/* StatusBadge : libellé FR + title EN ; le ton ne porte jamais l'info seul (R3). */}
                  <StatusBadge tone={STATUS_TONE[status.tone] ?? 'neutral'} en={status.en}>{status.fr}</StatusBadge>
                </td>
                <td>
                  <ConfidentialityMarker conf={conf} />
                </td>
                {navigable ? <td className="rowcta" aria-hidden="true">{IconChevron}</td> : null}
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}

/** Vue Semaine : liste datée (patron `.dl` du design-system). */
function WeekView({ items, onOpenRow }: { items: EngagementCalendarItem[]; onOpenRow?: (item: EngagementCalendarItem) => void }) {
  const dayFmt = new Intl.DateTimeFormat('fr-FR', { day: '2-digit' });
  const monthFmt = new Intl.DateTimeFormat('fr-FR', { month: 'short' });
  const navigable = typeof onOpenRow === 'function';
  return (
    <div className="card">
      <h3 className="mt-0">Engagements de la semaine <span className="font-normal text-ink-soft">· Week</span></h3>
      <ul className="dl" aria-label="Missions de la semaine">
        {items.map((item) => {
          const type = engagementTypeLabel(item.type);
          const status = decisionStatusLabel(item.decisionStatus);
          const conf = confidentialityLabel(item.confidentiality);
          const start = new Date(item.start);
          const open = navigable ? () => onOpenRow!(item) : undefined;
          return (
            <li
              key={item.engagementId}
              {...(navigable
                ? {
                    className: 'cursor-pointer',
                    role: 'link',
                    tabIndex: 0,
                    'aria-label': rowAccessibleName(item),
                    onClick: open,
                    onKeyDown: (event: KeyboardEvent<HTMLLIElement>) => onRowKey(event, open!),
                  }
                : {})}
            >
              <div className="date" aria-hidden="true">
                <div className="d">{dayFmt.format(start)}</div>
                <div className="m">{monthFmt.format(start).replace('.', '')}</div>
              </div>
              <div className="who">
                <div className="t" title={`Engagement — ${type.en}`} aria-label={`Mission (Engagement) : ${item.title}`}>{item.title}</div>
                <div className="s">
                  {type.fr}
                  {item.meetingCount > 0 ? ` · ${item.meetingCount} réunion(s)` : ''}
                </div>
              </div>
              <StatusBadge tone={STATUS_TONE[status.tone] ?? 'neutral'} en={status.en}>{status.fr}</StatusBadge>
              <ConfidentialityMarker conf={conf} />
            </li>
          );
        })}
      </ul>
    </div>
  );
}

/** Vue Mois : grille 7 colonnes. Structure spécifique écran → utilitaires Tailwind (aucune classe ad hoc). */
function MonthView({ items, onOpenRow }: { items: EngagementCalendarItem[]; onOpenRow?: (item: EngagementCalendarItem) => void }) {
  const navigable = typeof onOpenRow === 'function';
  // Ancre le mois sur le premier engagement (à défaut, mois courant).
  const anchor = items.length > 0 ? new Date(items[0].start) : new Date();
  const year = anchor.getFullYear();
  const month = anchor.getMonth();
  const first = new Date(year, month, 1);
  const daysInMonth = new Date(year, month + 1, 0).getDate();
  // Lundi = 0 … Dimanche = 6.
  const offset = (first.getDay() + 6) % 7;
  const monthLabel = new Intl.DateTimeFormat('fr-FR', { month: 'long', year: 'numeric' }).format(first);

  const byDay = new Map<number, EngagementCalendarItem[]>();
  for (const it of items) {
    const d = new Date(it.start);
    if (d.getFullYear() === year && d.getMonth() === month) {
      const day = d.getDate();
      byDay.set(day, [...(byDay.get(day) ?? []), it]);
    }
  }

  const dows = ['Lun', 'Mar', 'Mer', 'Jeu', 'Ven', 'Sam', 'Dim'];
  const cells: React.ReactNode[] = [];
  for (let i = 0; i < offset; i++) {
    cells.push(<div key={`pad-${i}`} className="border-b border-r border-stroke-soft p-1.5" aria-hidden="true" />);
  }
  for (let day = 1; day <= daysInMonth; day++) {
    const dayItems = byDay.get(day) ?? [];
    cells.push(
      <div
        key={`d-${day}`}
        role="gridcell"
        className="min-h-[108px] border-b border-r border-stroke-soft p-1.5"
        aria-label={`${day} ${monthLabel}${dayItems.length ? `, ${dayItems.length} engagement(s)` : ''}`}
      >
        <span className="text-xs font-semibold text-ink-soft">{day}</span>
        {dayItems.map((item) => {
          const type = engagementTypeLabel(item.type);
          const conf = confidentialityLabel(item.confidentiality);
          const dotColor =
            conf.tone === 'highly' ? 'bg-highly-confidential'
              : conf.tone === 'confidential' ? 'bg-confidential'
                : 'bg-info';
          const open = navigable ? () => onOpenRow!(item) : undefined;
          return (
            <div
              key={item.engagementId}
              className={`mt-1 flex items-center gap-1.5 rounded-s bg-brand-subtle px-1.5 py-1 text-[11px] leading-tight text-brand${navigable ? ' cursor-pointer' : ''}`}
              title={`${conf.fr} — ${type.fr}`}
              {...(navigable
                ? {
                    role: 'link',
                    tabIndex: 0,
                    'aria-label': `${rowAccessibleName(item)} — ${conf.fr}`,
                    onClick: open,
                    onKeyDown: (event: KeyboardEvent<HTMLDivElement>) => onRowKey(event, open!),
                  }
                : { 'aria-label': `Mission (Engagement) : ${item.title} — ${conf.fr}` })}
            >
              <span className={`h-2 w-2 shrink-0 rounded-full ${dotColor}`} aria-hidden="true" />
              <span className="truncate">{item.title}</span>
            </div>
          );
        })}
      </div>,
    );
  }

  return (
    <div>
      <div className="mb-2 text-[15px] font-semibold text-ink">{monthLabel}</div>
      <div className="overflow-hidden rounded-l border border-stroke bg-surface">
        <div className="grid grid-cols-7 border-b border-stroke bg-surface-alt">
          {dows.map((d) => (
            <span key={d} className="px-2.5 py-2 text-xs font-bold uppercase tracking-wide text-ink-soft">{d}</span>
          ))}
        </div>
        <div className="grid grid-cols-7" role="grid" aria-label={`Grille du mois de ${monthLabel}`}>
          {cells}
        </div>
      </div>

      {/* Légende de confidentialité : jamais couleur seule — point + libellé (R3). */}
      <div className="mt-3 flex flex-wrap gap-4 text-xs text-ink-soft">
        <span className="inline-flex items-center gap-1.5"><span className="h-2.5 w-2.5 rounded-full bg-info" aria-hidden="true" /> Interne</span>
        <span className="inline-flex items-center gap-1.5"><span className="h-2.5 w-2.5 rounded-full bg-confidential" aria-hidden="true" /> Confidentiel</span>
        <span className="inline-flex items-center gap-1.5"><span className="h-2.5 w-2.5 rounded-full bg-highly-confidential" aria-hidden="true" /> Fortement confidentiel</span>
      </div>
      <p className="mt-2 text-xs text-ink-soft">
        Les engagements confidentiels hors de votre périmètre ne sont pas affichés (aucune fuite
        d'existence — R-ENG-03).
      </p>
    </div>
  );
}

/**
 * Marqueur de confidentialité (US-013). Interne → aucun marqueur superflu. Confidentiel/Fortement
 * confidentiel → badge doublé d'un libellé FR + terme EN en title (jamais couleur seule — R3/R5).
 */
function ConfidentialityMarker({ conf }: { conf: { fr: string; en: string; tone: 'none' | 'confidential' | 'highly' } }) {
  if (conf.tone === 'none') return null;
  return (
    <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>{conf.fr}</StatusBadge>
  );
}
