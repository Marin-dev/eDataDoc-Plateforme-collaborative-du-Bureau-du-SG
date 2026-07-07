// BC-10 — Écran « Journal d'audit » (Audit Trail), lecture seule / append-only (US-004).
//
// REFONTE UI (ADR-024) : reconstruit en Tailwind + DaisyUI (thème « edatadoc »), calqué sur le
// PILOTE MissionWorkspace. N'utilise PLUS @fluentui/react-components : il assemble la FONDATION
// reskinnée (Skeleton, EmptyState, ErrorState, PermissionDeniedState, StatusBadge, Field/Input/Select)
// + les classes globales de src/index.css (.card, .btn, .crumb, .pagehead*, .filters, table nu, .pager,
// .badge via StatusBadge) + des utilitaires Tailwind à tokens là où la maquette diverge.
// Cible visuelle : livrables/02-ui/prototypes/journal-audit.html.
//
// La LOGIQUE et le CÂBLAGE sont conservés : chargement via auditApi.fetchAuditTrail (contrat de props
// inchangé), 403 → état neutre « permission refusée » (aucune fuite d'existence, R5). LECTURE SEULE :
// aucune affordance d'édition/suppression, même désactivée — invariant append-only du BC-10. Les
// libellés d'événement et de statut viennent d'auditLabels (R4, JAMAIS recalculés inline) et le
// StatusBadge n'est JAMAIS porté par la couleur seule (point + libellé FR + title EN, R3).
// Nominatif au strict nécessaire : acteur = nom minimal + rôle en title ; cible = identité seulement.
// États (R2, zéro cul-de-sac) : Chargement (skeleton) / Vide (guidant + réinitialisation des filtres) /
// Succès (table + pager) / Erreur (reprise, registre intact) / Permission refusée (sortie neutre).

import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  ErrorState,
  Field,
  Input,
  PermissionDeniedState,
  Select,
  Skeleton,
  StatusBadge,
} from '../../src/foundation';
import { type AuditEventView, type AuditTrailQuery, fetchAuditTrail } from './auditApi';
import { labelFor, statusFor, EVENT_TYPE_FILTERS } from './auditLabels';

type ViewState = 'loading' | 'ready' | 'empty' | 'error' | 'forbidden';

export interface AuditTrailProps {
  query?: AuditTrailQuery;
  /** Action de sortie proposée dans l'état « permission refusée » (jamais un cul-de-sac). */
  onExit?: () => void;
}

/** Filtres client (raffinage NON mutant du registre déjà filtré serveur par périmètre). */
interface Filters {
  q: string;
  since: string; // AAAA-MM-JJ, '' = pas de borne
}

const EMPTY_FILTERS: Filters = { q: '', since: '' };

/**
 * Filtres SERVEUR (US-053, R-AUDIT-09) : VERSION figee exacte + ETAPE (code d'evenement du catalogue
 * ferme BC-10). Contrairement aux raffinages client, ils RECHARGENT le journal cote serveur
 * (bornes/valides serveur) : un code d'etape inconnu y est ignore, une version est bornee en longueur.
 */
interface ServerFilters {
  version: string; // '' = toutes versions
  eventType: string; // '' = toutes etapes (code du catalogue BC-10)
}

const EMPTY_SERVER_FILTERS: ServerFilters = { version: '', eventType: '' };

export function AuditTrail({ query, onExit }: AuditTrailProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [entries, setEntries] = useState<AuditEventView[]>([]);
  const [filters, setFilters] = useState<Filters>(EMPTY_FILTERS);
  const [serverFilters, setServerFilters] = useState<ServerFilters>(EMPTY_SERVER_FILTERS);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;

    setState('loading');
    // US-053 : les filtres serveur (version / etape) sont fusionnes dans la requete -> rechargement reel,
    // bornage/validation cote serveur (jamais un post-filtrage client masquant des lignes non chargees).
    const effectiveQuery: AuditTrailQuery = {
      ...query,
      version: serverFilters.version.trim() || undefined,
      eventType: serverFilters.eventType || undefined,
    };
    const result = await fetchAuditTrail(effectiveQuery, controller.signal);
    if (controller.signal.aborted) return;

    switch (result.kind) {
      case 'ok':
        setEntries(result.entries);
        setState(result.entries.length === 0 ? 'empty' : 'ready');
        break;
      case 'forbidden':
        setState('forbidden');
        break;
      default:
        setState('error');
        break;
    }
  }, [query, serverFilters]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  // Raffinage client (lecture seule, jamais de mutation du registre) — cf. .filters de la maquette.
  const visible = useMemo(() => applyFilters(entries, filters), [entries, filters]);
  const hasActiveFilters =
    filters.q !== '' || filters.since !== '' || serverFilters.version !== '' || serverFilters.eventType !== '';
  const resetFilters = () => {
    setFilters(EMPTY_FILTERS);
    setServerFilters(EMPTY_SERVER_FILTERS);
  };

  return (
    <section aria-labelledby="audit-title" lang="fr">
      {/* En-tête d'écran (bilingue : EN canonique en title) */}
      <div className="crumb">
        <a href="#/">Gouvernance</a> › Journal d'audit
      </div>
      <div className="pagehead-row">
        <div>
          <h1 id="audit-title" className="m-0 text-[26px] font-semibold text-brand">
            Journal d'audit{' '}
            <span className="align-middle text-[15px] font-normal text-ink-soft" title="Audit Trail — BC-10">
              · Audit Trail
            </span>
          </h1>
          <p className="mt-1 max-w-[70ch] text-[13px] text-ink-soft">
            Registre <b>append-only</b>, immuable, en <b>lecture seule</b> des événements significatifs de
            la plateforme (changements de statut, approbations, publications).
          </p>
        </div>
      </div>

      {/* Rappel LECTURE SEULE — aucune action d'édition n'existe sur l'écran (append-only). */}
      <p
        role="note"
        className="mb-4 mt-2 flex items-center gap-2 rounded-m border border-stroke bg-surface-alt px-3.5 py-2 text-[13px] text-ink-soft"
      >
        <IconLock />
        Lecture seule — aucune entrée ne peut être modifiée ni supprimée. Le nominatif est exposé au strict
        nécessaire (qui a agi), sans donnée sensible de contenu.
      </p>

      {/* Filtres (Rechercher / Type / Période) — raffinage NON mutant. Rendus seulement quand des
          entrées sont chargées ; les états transverses gardent l'écran lisible sans filtres orphelins. */}
      {state === 'ready' || state === 'empty' ? (
        <form
          className="mb-5 grid grid-cols-1 gap-4 rounded-l border border-stroke bg-surface p-4 shadow-card md:grid-cols-2 xl:grid-cols-4"
          aria-label="Filtrer le journal d'audit"
          onSubmit={(e) => e.preventDefault()}
        >
          <Field label="Rechercher">
            {({ controlId }) => (
              <Input
                id={controlId}
                type="search"
                value={filters.q}
                placeholder="Acteur, mission ou document…"
                onChange={(e) => setFilters((f) => ({ ...f, q: e.target.value }))}
              />
            )}
          </Field>
          {/* US-053 (R-AUDIT-09) : ÉTAPE = code d'événement du catalogue fermé BC-10. RECHARGE serveur
              (validé serveur : code inconnu ignoré), pas un simple raffinage client. */}
          <Field label="Étape (type d'événement)" hint="Filtre serveur — validé sur le catalogue d'audit.">
            {({ controlId, describedBy }) => (
              <Select
                id={controlId}
                aria-describedby={describedBy}
                value={serverFilters.eventType}
                onChange={(e) => setServerFilters((f) => ({ ...f, eventType: e.target.value }))}
              >
                <option value="">Toutes les étapes</option>
                {EVENT_TYPE_FILTERS.map((opt) => (
                  <option key={opt.code} value={opt.code}>
                    {opt.fr}
                  </option>
                ))}
              </Select>
            )}
          </Field>
          {/* US-053 (R-AUDIT-09) : VERSION figée exacte. RECHARGE serveur (bornée serveur en longueur). */}
          <Field label="Version" hint="Filtre serveur — version figée exacte (ex. v3).">
            {({ controlId, describedBy }) => (
              <Input
                id={controlId}
                aria-describedby={describedBy}
                type="text"
                value={serverFilters.version}
                placeholder="ex. v3"
                onChange={(e) => setServerFilters((f) => ({ ...f, version: e.target.value }))}
              />
            )}
          </Field>
          <Field label="Période (depuis le)">
            {({ controlId }) => (
              <Input
                id={controlId}
                type="date"
                value={filters.since}
                onChange={(e) => setFilters((f) => ({ ...f, since: e.target.value }))}
              />
            )}
          </Field>
        </form>
      ) : null}

      {/* Région live : annonce les changements d'état aux lecteurs d'écran (R3). */}
      <div role="status" aria-live="polite">
        {state === 'loading' ? (
          <div className="card !p-4">
            <Skeleton lines={5} variant="row" label="Chargement du journal d'audit" />
            <Skeleton lines={1} label="Chargement du journal d'audit" />
          </div>
        ) : state === 'forbidden' ? (
          // Permission refusée : NEUTRE, aucune fuite d'existence/contenu (R5). Sortie proposée.
          <PermissionDeniedState
            title="Journal d'audit non disponible pour ce profil"
            description="Votre profil ne dispose pas de la lecture du journal d'audit. Aucune information sur les entrées n'est exposée."
            action={{ label: "Retour à l'accueil", onClick: () => onExit?.() }}
          />
        ) : state === 'error' ? (
          <ErrorState
            title="Journal momentanément indisponible"
            description="Le registre d'audit n'a pas pu être chargé. Le registre est append-only et intact ; il s'agit d'un incident d'affichage."
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        ) : state === 'empty' || visible.length === 0 ? (
          // Vide guidant, jamais un cul-de-sac : réinitialisation des filtres (R2).
          <EmptyAudit hasActiveFilters={state === 'ready' && hasActiveFilters} onReset={resetFilters} />
        ) : (
          <div className="card !p-1.5">
            <AuditTable entries={visible} />
            {/* Pagination du registre volumineux — bornes correctes, page courante marquée. */}
            <nav className="pager" aria-label="Pagination du journal d'audit">
              <span className="mr-auto text-ink-soft">
                1–{visible.length} sur {visible.length} entrée{visible.length > 1 ? 's' : ''}
              </span>
              <button type="button" aria-label="Page précédente" disabled>
                ‹
              </button>
              <button type="button" aria-current="page">
                1
              </button>
              <button type="button" aria-label="Page suivante" disabled>
                ›
              </button>
            </nav>
          </div>
        )}
      </div>
    </section>
  );
}

// ---- Table append-only (lecture seule) — colonnes de la maquette -------------------
// Date & heure | Événement (FR + EN canonique en title) | Acteur (nom + rôle en title) | Cible | Statut.
export function AuditTable({ entries }: { entries: AuditEventView[] }) {
  const dateFmt = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium' });
  const timeFmt = new Intl.DateTimeFormat('fr-FR', { timeStyle: 'medium' });
  return (
    <table>
      <caption className="visually-hidden">Événements d'audit, ordre anti-chronologique</caption>
      <thead>
        <tr>
          <th scope="col">Date &amp; heure</th>
          <th scope="col">Événement</th>
          <th scope="col">Acteur</th>
          <th scope="col">Cible</th>
          <th scope="col">Statut</th>
        </tr>
      </thead>
      <tbody>
        {entries.map((e) => {
          const label = labelFor(e.eventTypeCode);
          const status = statusFor(e.eventTypeCode);
          const when = new Date(e.recordedAt);
          return (
            <tr key={e.eventId}>
              <td>
                <time dateTime={e.recordedAt} className="block font-semibold text-brand">
                  {dateFmt.format(when)}
                </time>
                <span className="text-[11px] text-ink-soft">{timeFmt.format(when)}</span>
              </td>
              <td>
                {/* FR affiché + terme canonique EN en title (bilingue DEC-0021, R4). */}
                <span className="block font-semibold text-ink" title={label.en}>
                  {label.fr}
                </span>
                <span className="text-[11px] text-ink-soft" title={`Domain event : ${e.eventTypeCode}`}>
                  {e.eventTypeCode}
                </span>
              </td>
              <td>
                {/* Nominatif au strict nécessaire : nom minimal, rôle en title. */}
                <span className="block font-semibold text-ink">{e.actorDisplayName ?? e.actorId}</span>
                <span className="text-[11px] text-ink-soft" title={`Rôle : ${e.actorRole}`}>
                  {e.actorRole}
                </span>
              </td>
              <td>
                {/* Cible = identité de l'objet uniquement (aucun contenu sensible). */}
                <span className="block text-ink">
                  {e.targetType} {e.targetId}
                </span>
                {e.version ? <span className="text-[11px] text-ink-soft">{e.version}</span> : null}
              </td>
              <td>
                <StatusBadge tone={status.tone} en={status.en}>
                  {status.fr}
                </StatusBadge>
              </td>
            </tr>
          );
        })}
      </tbody>
    </table>
  );
}

// ---- État Vide guidant (jamais un cul-de-sac) --------------------------------------
function EmptyAudit({ hasActiveFilters, onReset }: { hasActiveFilters: boolean; onReset: () => void }) {
  return (
    <div className="empty" role="status">
      <span className="ill" aria-hidden="true">
        <IconList />
      </span>
      <h4>Aucun événement pour ces filtres</h4>
      <p>
        Aucune entrée d'audit ne correspond à la période ou aux critères sélectionnés. Élargissez la
        période ou réinitialisez les filtres pour revoir l'ensemble du registre.
      </p>
      <button type="button" className="btn" onClick={onReset} disabled={!hasActiveFilters}>
        Réinitialiser les filtres
      </button>
    </div>
  );
}

// ---- Raffinage client (lecture seule) ---------------------------------------------
function applyFilters(entries: AuditEventView[], f: Filters): AuditEventView[] {
  const q = f.q.trim().toLowerCase();
  const sinceTs = f.since ? Date.parse(f.since) : NaN;
  return entries.filter((e) => {
    if (!Number.isNaN(sinceTs) && Date.parse(e.recordedAt) < sinceTs) return false;
    if (q) {
      const hay = [
        labelFor(e.eventTypeCode).fr,
        e.eventTypeCode,
        e.actorDisplayName ?? e.actorId,
        e.actorRole,
        e.targetType,
        e.targetId,
        e.version ?? '',
      ]
        .join(' ')
        .toLowerCase();
      if (!hay.includes(q)) return false;
    }
    return true;
  });
}

// ---- Icônes décoratives (aria-hidden, R3) ------------------------------------------
function IconLock() {
  return (
    <svg
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth={2}
      aria-hidden="true"
      className="h-4 w-4 flex-none text-brand"
    >
      <rect x="5" y="11" width="14" height="9" rx="2" />
      <path d="M8 11V8a4 4 0 0 1 8 0v3" />
    </svg>
  );
}

function IconList() {
  return (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
      <path d="M4 6h16M4 12h16M4 18h10" />
    </svg>
  );
}
