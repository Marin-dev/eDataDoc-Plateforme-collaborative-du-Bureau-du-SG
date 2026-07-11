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
import { type EngagementApi, type MeetingView } from './engagementApi';
import {
  confidentialityLabel,
  confidentialityOptions,
  decisionStatusLabel,
  engagementTypeLabel,
  engagementTypeOptions,
  lifecycleOptions,
  planningEntityLabels,
  type LifecycleCode,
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
  /**
   * Détail d'engagement (US-023) — sert au drill-down « mission-chapeau » (ADR-035) : au dépliage d'une
   * ligne mission (`missionId` présent + `meetingCount > 0`), on charge ses réunions enfants via
   * `engagementApi.get(id)` → `EngagementDetail.meetings[]` (visibilité DÉJÀ appliquée serveur, 404 neutre
   * hors périmètre). Optionnel : sans lui, les lignes ne sont pas dépliables (rétro-compatibilité).
   */
  engagementApi?: EngagementApi;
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

/**
 * Prédicat de la facette « Cycle de vie » (ADR-035) — dérivé côté FRONT des champs déjà exposés.
 * PRÉSENTATIONNEL : il masque/affiche des items déjà reçus (déjà dans le périmètre du profil) et n'est
 * JAMAIS une décision d'accès (la confidentialité reste filtrée serveur — R-ACC-02). Sans recouvrement :
 * Mission = engagement provisionné (`missionId`) ; Invitation = « à décider » non provisionnée ; Refusée = Declined.
 */
function matchesLifecycle(item: EngagementCalendarItem, code: LifecycleCode): boolean {
  switch (code) {
    case 'mission':
      return Boolean(item.missionId);
    case 'invitation':
      return !item.missionId && item.decisionStatus === 'Pending';
    case 'declined':
      return item.decisionStatus === 'Declined';
    default:
      return true;
  }
}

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

export function MissionsCalendar({ api, window, engagementApi, onChangePeriod, onCreateMission, onOpenRow }: MissionsCalendarProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [items, setItems] = useState<EngagementCalendarItem[]>([]);
  const [viewMode, setViewMode] = useState<CalendarViewMode>('list');
  // US-010 (R-AUDIT-09) FilterBar : type d'engagement + niveau de confidentialité. Changement → RECHARGE
  // serveur (raffinage post-visibilité) : le front ne filtre jamais localement un objet de sécurité.
  const [filters, setFilters] = useState<CalendarFilters>({});
  // Facette « Cycle de vie » (ADR-035) : affinage PRÉSENTATIONNEL côté client sur les items DÉJÀ chargés
  // (Invitation / Mission). Contrairement à `filters`, il NE recharge PAS le serveur : c'est une dérivation
  // sur des champs non sensibles (decisionStatus + missionId), pas une décision d'accès (R-ACC-02).
  const [lifecycle, setLifecycle] = useState<LifecycleCode | ''>('');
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

  // Affinage front (non sécuritaire) de la facette Cycle de vie sur les items déjà reçus (ADR-035).
  const visibleItems = lifecycle ? items.filter((it) => matchesLifecycle(it, lifecycle)) : items;
  const hasFilters = Boolean(filters.type || filters.confidentiality || lifecycle);

  return (
    <section aria-labelledby="calendar-title" aria-roledescription="Missions Calendar" lang="fr">
      {/* Fil d'ariane + en-tête (patron pilote) */}
      <div className="crumb"><a href="#/">Accueil</a> › Calendrier des missions</div>
      <div className="pagehead-row">
        <div>
          <h1
            id="calendar-title"
            className="m-0 text-[26px] font-semibold text-brand"
            title="Engagement (Missions & Events)"
          >
            Calendrier des missions
          </h1>
          <p className="mt-1 text-[13px] text-ink-soft" title="Engagement / Mission Workspace">
            Planifier et cadrer les engagements dans le temps.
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
          {/* Facette « Cycle de vie » (ADR-035) : affinage PRÉSENTATIONNEL côté client (ne recharge PAS le
              serveur) — Invitation (à décider) vs Mission (provisionnée). Libellés bilingues (planningLabels, R4). */}
          <label className="flex items-center gap-1.5 text-[13px] text-ink-soft">
            <span>Cycle de vie</span>
            <select
              className="select"
              aria-label="Filtrer par cycle de vie de l'engagement (Engagement lifecycle)"
              value={lifecycle}
              onChange={(e) => setLifecycle(e.target.value ? (e.target.value as LifecycleCode) : '')}
            >
              <option value="">Tous les cycles</option>
              {lifecycleOptions.map((opt) => (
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
          {hasFilters ? (
            <button type="button" className="btn" onClick={() => { setFilters({}); setLifecycle(''); }}>Réinitialiser</button>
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
        {state === 'ready' &&
          (visibleItems.length === 0 ? (
            <LifecycleEmptyView onReset={() => setLifecycle('')} />
          ) : (
            <CalendarList items={visibleItems} viewMode={viewMode} onOpenRow={onOpenRow} engagementApi={engagementApi} />
          ))}
      </div>
    </section>
  );
}

// ---- État : le filtre « Cycle de vie » ne laisse aucun item (des engagements existent, mais pas dans ce
// cycle). Jamais un cul-de-sac (R2) : on propose de lever le filtre présentationnel. -----------------
function LifecycleEmptyView({ onReset }: { onReset: () => void }) {
  return (
    <div className="card empty" role="status">
      <span className="ill" aria-hidden="true">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}><circle cx="11" cy="11" r="7" /><path d="M21 21l-4.3-4.3" /></svg>
      </span>
      <h4>Aucun engagement pour ce cycle de vie</h4>
      <p>Des engagements existent dans cette période, mais aucun ne correspond au cycle de vie sélectionné.</p>
      <div className="flex flex-wrap justify-center gap-2.5">
        <button type="button" className="btn" onClick={onReset}>Afficher tous les cycles</button>
      </div>
    </div>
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
export function CalendarList({ items, viewMode = 'list', onOpenRow, engagementApi }: { items: EngagementCalendarItem[]; viewMode?: CalendarViewMode; onOpenRow?: (item: EngagementCalendarItem) => void; engagementApi?: EngagementApi }) {
  if (viewMode === 'month') return <MonthView items={items} onOpenRow={onOpenRow} />;
  if (viewMode === 'week') return <WeekView items={items} onOpenRow={onOpenRow} />;

  const navigable = typeof onOpenRow === 'function';
  // Colonne « déplier » (mission-chapeau) toujours présente pour l'alignement ; + colonne d'ouverture si navigable.
  const colSpan = 6 + (navigable ? 1 : 0);
  return (
    <div className="card !p-1.5">
      <table>
        <caption className="visually-hidden">Missions de la période</caption>
        <thead>
          <tr>
            <th scope="col"><span className="visually-hidden">Déplier les réunions</span></th>
            <th scope="col">Engagement</th>
            <th scope="col">Type</th>
            <th scope="col">Date</th>
            {/* Colonne RENOMMÉE « Décision » : elle rend le STATUT DE DÉCISION d'engagement (Engagée / À
                décider / Refusée), à distinguer de la FACETTE « Cycle de vie » (Invitation / Mission) de
                la barre de filtres — deux axes homonymes auparavant, source de confusion. */}
            <th scope="col" title="Engagement decision status">Décision</th>
            <th scope="col">Confidentialité</th>
            {navigable ? <th scope="col"><span className="visually-hidden">Ouvrir</span></th> : null}
          </tr>
        </thead>
        <tbody>
          {items.map((item) => (
            <CalendarRow
              key={item.engagementId}
              item={item}
              navigable={navigable}
              colSpan={colSpan}
              onOpenRow={onOpenRow}
              engagementApi={engagementApi}
            />
          ))}
        </tbody>
      </table>
    </div>
  );
}

/**
 * Ligne du calendrier (vue Liste) — patron « ligne = lien » (cf. InvitationsList) + vue « mission-chapeau »
 * (ADR-035). Une ligne dont l'engagement est une MISSION (`missionId` présent) et qui porte des réunions
 * (`meetingCount > 0`) devient DÉPLIABLE : au dépliage, ses réunions enfants sont chargées via le détail
 * engagement EXISTANT (`engagementApi.get` → `EngagementDetail.meetings[]`, visibilité déjà appliquée serveur,
 * 404 neutre hors périmètre). États du sous-bloc : Chargement / Vide / Erreur (jamais un cul-de-sac — R2).
 * A11y (R3) : bouton `aria-expanded` + `aria-controls`, région réunions annoncée.
 */
function CalendarRow({ item, navigable, colSpan, onOpenRow, engagementApi }: {
  item: EngagementCalendarItem;
  navigable: boolean;
  colSpan: number;
  onOpenRow?: (item: EngagementCalendarItem) => void;
  engagementApi?: EngagementApi;
}) {
  const dateFmt = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium', timeStyle: 'short' });
  const type = engagementTypeLabel(item.type);
  const status = decisionStatusLabel(item.decisionStatus);
  const conf = confidentialityLabel(item.confidentiality);

  const expandable = Boolean(engagementApi) && Boolean(item.missionId) && item.meetingCount > 0;
  const panelId = `meetings-${item.engagementId}`;
  const [expanded, setExpanded] = useState(false);
  const [meetState, setMeetState] = useState<'idle' | 'loading' | 'ready' | 'empty' | 'error'>('idle');
  const [meetings, setMeetings] = useState<MeetingView[]>([]);

  const loadMeetings = useCallback(async () => {
    if (!engagementApi) return;
    setMeetState('loading');
    const res = await engagementApi.get(item.engagementId);
    switch (res.kind) {
      case 'ok':
        setMeetings(res.value.meetings);
        setMeetState(res.value.meetings.length === 0 ? 'empty' : 'ready');
        break;
      // 404/403 = NEUTRE (non-divulgation R-ENG-03) : aucune réunion visible, pas un état d'erreur.
      case 'notfound':
      case 'forbidden':
        setMeetings([]);
        setMeetState('empty');
        break;
      default:
        setMeetState('error');
        break;
    }
  }, [engagementApi, item.engagementId]);

  const toggle = () => {
    const next = !expanded;
    setExpanded(next);
    if (next && meetState === 'idle') void loadMeetings();
  };

  const open = navigable ? () => onOpenRow!(item) : undefined;
  return (
    <>
      <tr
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
        {/* Cellule de dépliage : neutralise la propagation pour que le bouton n'ouvre PAS la ligne-lien. */}
        <td
          className="w-9 align-middle"
          onClick={expandable ? (e) => e.stopPropagation() : undefined}
        >
          {expandable ? (
            <button
              type="button"
              className="inline-flex h-7 w-7 items-center justify-center rounded-s text-ink-soft hover:bg-surface-alt"
              aria-expanded={expanded}
              aria-controls={panelId}
              aria-label={expanded ? `Masquer les réunions : ${item.title}` : `Afficher les ${item.meetingCount} réunions : ${item.title}`}
              onClick={(e) => { e.stopPropagation(); toggle(); }}
              onKeyDown={(e) => { if (e.key === 'Enter' || e.key === ' ') e.stopPropagation(); }}
            >
              <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true" className={`h-4 w-4 transition-transform ${expanded ? 'rotate-90' : ''}`}><path d="M9 6l6 6-6 6" /></svg>
            </button>
          ) : null}
        </td>
        <td>
          {/* « Mission » côté UI ; canonique EN en title/aria-label (DEC-0021, R4). Le titre
              est déjà neutralisé serveur pour un non-habilité (R-ENG-03) : rendu tel quel. */}
          <span className="font-semibold text-ink" title={`Engagement — ${type.en}`} aria-label={`Mission (Engagement) : ${item.title}`}>
            {item.title}
          </span>
          {item.meetingCount > 0 ? (
            <span className="ml-2 text-[11px] text-ink-soft" title={planningEntityLabels.meeting.en}>· {item.meetingCount} {planningEntityLabels.meeting.fr.toLowerCase()}(s)</span>
          ) : null}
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
      {expandable && expanded ? (
        <tr>
          <td colSpan={colSpan} className="!bg-surface-alt">
            <MeetingsPanel id={panelId} title={item.title} state={meetState} meetings={meetings} onRetry={() => void loadMeetings()} />
          </td>
        </tr>
      ) : null}
    </>
  );
}

/**
 * Sous-bloc « Réunions » du drill-down mission-chapeau (ADR-035). Région annoncée (R3). Réunions =
 * libellé « Réunions » FR + terme canonique « Meeting » EN en tooltip (DEC-0021, R4). États R2 complets :
 * Chargement (skeleton) / Vide / Erreur avec reprise — jamais un cul-de-sac.
 */
function MeetingsPanel({ id, title, state, meetings, onRetry }: {
  id: string;
  title: string;
  state: 'idle' | 'loading' | 'ready' | 'empty' | 'error';
  meetings: MeetingView[];
  onRetry: () => void;
}) {
  const fmt = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium', timeStyle: 'short' });
  return (
    <div id={id} role="region" aria-label={`Réunions de ${title}`} className="px-3 py-3">
      <div className="mb-2 text-[13px] font-semibold text-ink" title={planningEntityLabels.meeting.en}>
        {planningEntityLabels.meeting.fr}s
      </div>
      <div role="status" aria-live="polite">
        {state === 'loading' && <Skeleton lines={2} variant="row" label="Chargement des réunions" />}
        {state === 'empty' && (
          <p className="text-[13px] text-ink-soft">Aucune réunion visible pour cette mission.</p>
        )}
        {state === 'error' && (
          <div className="flex flex-wrap items-center gap-2 text-[13px] text-ink-soft">
            <span>Impossible de charger les réunions.</span>
            <button type="button" className="btn" onClick={onRetry}>Réessayer</button>
          </div>
        )}
        {state === 'ready' && (
          <ul className="dl" aria-label={`Réunions de ${title}`}>
            {meetings.map((m) => (
              <li key={m.meetingId}>
                <div className="who">
                  <div className="t">{m.title}</div>
                  <div className="s">
                    <time dateTime={m.start}>{fmt.format(new Date(m.start))}</time>
                  </div>
                </div>
              </li>
            ))}
          </ul>
        )}
      </div>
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
      <h3 className="mt-0" title="Week">Engagements de la semaine</h3>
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
