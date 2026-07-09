// BC-03 · US-036 (suivi + filtres/tri) + US-034 (renvoyer en révision) + US-035 (annuler) — DataDoc/Coordinator.
//
// REFONTE UI (ADR-024, patron du pilote MissionWorkspace) : plus aucun @fluentui/react-components —
// l'écran ASSEMBLE la FONDATION reskinnée (Field/Input/Select, Skeleton/EmptyState/ErrorState/
// PermissionDeniedState, StatusBadge) + les classes de la couche partagée (`.grid-kpi .kpi .card .btn
// .badge .pager` + `<table>` nu). Cible visuelle : livrables/02-ui/prototypes/suivi-demandes-tableau-bord.html.
//
// Remplace le suivi Excel : vue temps réel des demandes du périmètre AUTORISÉ (filtrage cloisonné CÔTÉ
// SERVEUR — R-ACC : une demande hors périmètre n'est jamais reçue, pas de fuite). « En retard » (Overdue)
// est un statut DÉRIVÉ SERVEUR. Filtres/tri appliqués CÔTÉ CLIENT sur des lignes déjà autorisées (commodité
// de vue, jamais une frontière de sécurité — cf. trackingView.ts). Actions de cycle de vie (relancer/
// renvoyer/annuler) CONDITIONNÉES état + rôle (R5) : rendues seulement pour un rôle DataDoc et un statut
// compatible (masquées, pas désactivées) — P03 crée / P05 relance. Couverture d'états (R2) : Chargement /
// Vide (CTA créer) / Erreur (reprise) / Permission refusée. A11y (R3) : table sémantique, statut annoncé +
// jamais couleur seule, région live pour les relances (alerte d'échéance active).

import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  EmptyState,
  ErrorState,
  Field,
  Input,
  PermissionDeniedState,
  Select,
  Skeleton,
  StatusBadge,
  type StatusTone,
} from '../../src/foundation';
import type { RequestLineView, RequestsApi } from './requestsApi';
import type { DerivedDraftStatusCode } from './requestsLabels';
import { confidentialityLabel, contributionValidatedForAssemblyLabel, departmentLabel, draftStatusLabel } from './requestsLabels';
import {
  applyTracking,
  computeKpis,
  departmentsPresent,
  emptyTrackingFilters,
  missionsPresent,
  type DeadlineFilter,
  type TrackingFilters,
} from './trackingView';

const DEADLINE_FILTERS: { value: DeadlineFilter; label: string }[] = [
  { value: 'all', label: 'Toutes échéances' },
  { value: 'overdue', label: 'En retard' },
  { value: 'dueSoon', label: 'Bientôt dû (≤ 3 j)' },
  { value: 'later', label: 'Plus tard' },
];

type ViewState = 'loading' | 'ready' | 'empty' | 'forbidden' | 'error';

export interface RequestTrackingDashboardProps {
  api: RequestsApi;
  /** Rôle DataDoc/Coordinator (P03/P05) : conditionne les actions de cycle de vie (R5). */
  canManage: boolean;
  /** Rôle P03 : conditionne le CTA « Créer une demande » (P03 crée / P05 relance). */
  canCreate?: boolean;
  onCreateRequest?: () => void;
  /** US-036 (R-AUDIT-09) : ouvrir le détail d'une demande (vers l'écran demande/détail). */
  onOpen?: (row: RequestLineView) => void;
  onExit?: () => void;
}

interface PendingAction {
  draftId: string;
  title: string;
  kind: 'return' | 'cancel' | 'remind';
}

const STATUS_FILTERS: { value: DerivedDraftStatusCode | 'all'; label: string }[] = [
  { value: 'all', label: 'Tous les statuts' },
  { value: 'Pending', label: 'En attente' },
  { value: 'Submitted', label: 'Soumis' },
  { value: 'Overdue', label: 'En retard' },
  { value: 'NoInputsIntended', label: 'Aucune contribution prévue' },
  { value: 'CancelledByDataDoc', label: 'Annulée' },
];

const IconPlus = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M12 5v14M5 12h14" /></svg>
);

export function RequestTrackingDashboard({ api, canManage, canCreate, onCreateRequest, onOpen, onExit }: RequestTrackingDashboardProps) {
  // Par défaut, le CTA « Créer » suit le droit de gestion (compat) ; P05 le masque via canCreate=false.
  const showCreate = canCreate ?? canManage;
  const [state, setState] = useState<ViewState>('loading');
  const [rows, setRows] = useState<RequestLineView[]>([]);
  const [filters, setFilters] = useState<TrackingFilters>(emptyTrackingFilters);
  const [pending, setPending] = useState<PendingAction | null>(null);
  const [actionText, setActionText] = useState('');
  const [busy, setBusy] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setState('loading');
    const result = await api.track(undefined, controller.signal);
    if (controller.signal.aborted) return;
    switch (result.kind) {
      case 'ok':
        setRows(result.value);
        setState(result.value.length === 0 ? 'empty' : 'ready');
        break;
      case 'forbidden':
        setState('forbidden');
        break;
      default:
        setState('error');
    }
  }, [api]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  const kpis = useMemo(() => computeKpis(rows), [rows]);
  const departments = useMemo(() => departmentsPresent(rows), [rows]);
  const missions = useMemo(() => missionsPresent(rows), [rows]);
  const view = useMemo(() => applyTracking(rows, filters), [rows, filters]);
  const filtersActive =
    filters.status !== 'all' ||
    filters.department !== 'all' ||
    filters.mission !== 'all' ||
    filters.deadline !== 'all' ||
    filters.query.trim().length > 0;

  const runAction = async () => {
    if (!pending) return;
    setActionError(null);
    setBusy(true);
    const result =
      pending.kind === 'return'
        ? await api.returnForRevision(pending.draftId, actionText.trim())
        : pending.kind === 'cancel'
          ? await api.cancelDraft(pending.draftId, actionText.trim() || undefined)
          : await api.remind(pending.draftId);
    setBusy(false);
    if (result.kind === 'ok') {
      setNotice(
        pending.kind === 'return'
          ? `Contribution renvoyée en révision : « ${pending.title} ».`
          : pending.kind === 'cancel'
            ? `Demande annulée : « ${pending.title} ».`
            : `Relance envoyée : « ${pending.title} ». Action tracée dans le journal d’audit.`,
      );
      setPending(null);
      setActionText('');
      await load();
      return;
    }
    switch (result.kind) {
      case 'conflict':
        setActionError(result.message ?? 'Transition impossible depuis ce statut.');
        break;
      case 'forbidden':
        setActionError('Action refusée : vous n’êtes pas autorisé.');
        break;
      case 'invalid':
        setActionError(result.message ?? 'Saisie invalide.');
        break;
      default:
        setActionError('L’action a échoué. Vous pouvez réessayer.');
    }
  };

  return (
    <section aria-labelledby="tracking-title" lang="fr">
      <div className="crumb"><a href="#/request-centre">Collaboration</a> › Suivi des demandes</div>

      <div className="pagehead pagehead-row">
        <div>
          <h1 id="tracking-title" title="Input request tracking">
            Suivi des demandes
          </h1>
          <p className="sub">État en temps réel de chaque demande, par Direction. Remplace le suivi Excel.</p>
        </div>
        {/* CTA réservé P03 (masqué, pas grisé, pour P05) — P03 crée / P05 relance. */}
        {showCreate && onCreateRequest ? (
          <div className="actions">
            <button type="button" className="btn primary" onClick={onCreateRequest}>{IconPlus}Créer une demande</button>
          </div>
        ) : null}
      </div>

      {notice ? (
        <div role="status" aria-live="polite" className="mb-3">
          <div className="errorstate !py-3 !text-left flex items-center justify-between gap-3" style={{ padding: '10px 16px', background: 'var(--success-bg)', borderRadius: 'var(--radius-m)' }}>
            <p className="!mb-0" style={{ color: 'var(--success)' }}>{notice}</p>
            <button type="button" className="btn ghost" onClick={() => setNotice(null)}>Fermer</button>
          </div>
        </div>
      ) : null}

      <div role="status" aria-live="polite">
        {state === 'loading' ? <Skeleton lines={4} variant="row" label="Chargement du suivi" /> : null}
        {state === 'empty' ? (
          <EmptyState
            title="Aucune demande en cours"
            description="Aucune demande d’inputs dans votre périmètre pour le moment."
            action={
              showCreate && onCreateRequest
                ? { label: 'Créer une demande', onClick: onCreateRequest }
                : { label: 'Revenir à l’accueil', onClick: () => onExit?.() }
            }
          />
        ) : null}
        {state === 'forbidden' ? (
          <PermissionDeniedState
            title="Suivi réservé aux rôles DataDoc"
            description="Ce tableau de suivi est réservé aux profils DataDoc (P03/P05) et à leur périmètre."
            action={{ label: 'Revenir à l’accueil', onClick: () => onExit?.() }}
          />
        ) : null}
        {state === 'error' ? (
          <ErrorState
            title="Impossible de charger le suivi"
            description="Une erreur est survenue. Vous pouvez réessayer."
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        ) : null}
      </div>

      {state === 'ready' ? (
        <>
          {/* KPI strip — cliquable pour filtrer par statut (US-036). */}
          <div className="grid-kpi my-2" role="group" aria-label="Compteurs de suivi">
            <KpiButton label="En attente" titleEn="Pending" value={kpis.pending} active={filters.status === 'Pending'} onClick={() => setFilters((f) => ({ ...f, status: 'Pending' }))} />
            <KpiButton label="Reçues" titleEn="Submitted" value={kpis.submitted} active={filters.status === 'Submitted'} onClick={() => setFilters((f) => ({ ...f, status: 'Submitted' }))} />
            <KpiButton label="En retard" titleEn="Overdue" value={kpis.overdue} alert active={filters.status === 'Overdue'} onClick={() => setFilters((f) => ({ ...f, status: 'Overdue' }))} />
            <KpiButton label="Sans input prévu" value={kpis.noInputs} active={filters.status === 'NoInputsIntended'} onClick={() => setFilters((f) => ({ ...f, status: 'NoInputsIntended' }))} />
          </div>

          {/* Barre de filtres (US-036 : statut, Direction, mission, échéance, recherche rapide). */}
          <div className="flex flex-wrap items-end gap-3 my-3">
            <div style={{ minWidth: 240, flex: 1 }}>
              <Field label="Recherche rapide">
                {({ controlId }) => (
                  <Input
                    id={controlId}
                    type="search"
                    value={filters.query}
                    placeholder="Titre, livrable, Direction ou mission…"
                    onChange={(e) => setFilters((f) => ({ ...f, query: e.target.value }))}
                    aria-label="Rechercher parmi les demandes (titre, livrable, Direction, mission)"
                  />
                )}
              </Field>
            </div>
            <div style={{ minWidth: 200 }}>
              <Field label="Statut">
                {({ controlId }) => (
                  <Select
                    id={controlId}
                    value={filters.status}
                    onChange={(e) => setFilters((f) => ({ ...f, status: (e.target.value as DerivedDraftStatusCode | 'all') }))}
                    aria-label="Filtrer par statut (canonical: Draft status)"
                  >
                    {STATUS_FILTERS.map((s) => (
                      <option key={s.value} value={s.value}>{s.label}</option>
                    ))}
                  </Select>
                )}
              </Field>
            </div>
            <div style={{ minWidth: 200 }}>
              <Field label="Direction">
                {({ controlId }) => (
                  <Select
                    id={controlId}
                    value={filters.department}
                    onChange={(e) => setFilters((f) => ({ ...f, department: e.target.value }))}
                    aria-label="Filtrer par Direction (canonical: Department)"
                  >
                    <option value="all">Toutes les Directions</option>
                    {departments.map((code) => (
                      <option key={code} value={code}>{departmentLabel(code)}</option>
                    ))}
                  </Select>
                )}
              </Field>
            </div>
            {missions.length > 0 ? (
              <div style={{ minWidth: 200 }}>
                <Field label="Mission">
                  {({ controlId }) => (
                    <Select
                      id={controlId}
                      value={filters.mission}
                      onChange={(e) => setFilters((f) => ({ ...f, mission: e.target.value }))}
                      aria-label="Filtrer par mission (canonical: Mission)"
                    >
                      <option value="all">Toutes les missions</option>
                      {missions.map((id) => (
                        <option key={id} value={id}>{id}</option>
                      ))}
                    </Select>
                  )}
                </Field>
              </div>
            ) : null}
            <div style={{ minWidth: 200 }}>
              <Field label="Échéance">
                {({ controlId }) => (
                  <Select
                    id={controlId}
                    value={filters.deadline}
                    onChange={(e) => setFilters((f) => ({ ...f, deadline: e.target.value as DeadlineFilter }))}
                    aria-label="Filtrer par échéance (canonical: Send by)"
                  >
                    {DEADLINE_FILTERS.map((d) => (
                      <option key={d.value} value={d.value}>{d.label}</option>
                    ))}
                  </Select>
                )}
              </Field>
            </div>
            {filtersActive ? (
              <button type="button" className="btn ghost" onClick={() => setFilters(emptyTrackingFilters)}>
                Réinitialiser les filtres
              </button>
            ) : null}
          </div>

          {pending ? (
            <div role="group" aria-label="Confirmer l’action" className="card mb-3">
              <h3 className="m-0 mb-1.5 text-[15px]">
                {pending.kind === 'return' ? 'Renvoyer en révision' : pending.kind === 'cancel' ? 'Annuler la demande' : 'Relancer'} — « {pending.title} »
              </h3>
              <p className="hint m-0">
                {pending.kind === 'return'
                  ? 'La demande repassera « En attente » ; l’historique de la contribution est conservé.'
                  : pending.kind === 'cancel'
                    ? 'La demande sera retirée des vues actives (aucune suppression physique — conservée pour l’audit).'
                    : 'Une notification de relance (échéance approchante) sera envoyée dans la plateforme aux contributeurs concernés. La demande reste inchangée.'}
              </p>
              <div className="mt-2 flex flex-wrap items-end gap-2">
                {/* La relance ne porte pas de message : signal système, sans donnée sensible (R-NOT-01). */}
                {pending.kind !== 'remind' ? (
                  <div style={{ flex: 1, minWidth: 260 }}>
                    <Field label={pending.kind === 'return' ? 'Feedback pour le contributeur (requis)' : 'Motif (optionnel)'}>
                      {({ controlId }) => (
                        <Input id={controlId} value={actionText} disabled={busy} onChange={(e) => setActionText(e.target.value)} aria-label="Message associé à l’action" />
                      )}
                    </Field>
                  </div>
                ) : null}
                <button
                  type="button"
                  className="btn primary"
                  disabled={busy || (pending.kind === 'return' && actionText.trim().length === 0)}
                  onClick={() => void runAction()}
                >
                  {pending.kind === 'remind' ? 'Envoyer la relance' : 'Confirmer'}
                </button>
                <button type="button" className="btn ghost" disabled={busy} onClick={() => { setPending(null); setActionError(null); }}>Annuler</button>
              </div>
              {actionError ? (
                <div className="errorstate !py-3 !text-left mt-2" role="alert" style={{ padding: '8px 12px' }}>
                  <p className="!mb-0 text-danger">{actionError}</p>
                </div>
              ) : null}
            </div>
          ) : null}

          {view.length === 0 ? (
            <div className="errorstate !py-4" role="status">
              <p className="!mb-0">Aucune demande ne correspond aux filtres actuels.</p>
            </div>
          ) : (
            <div className="card" style={{ padding: '6px 8px' }}>
              <TrackingTable
                rows={view}
                canManage={canManage}
                onOpen={onOpen}
                onReturn={(r) => { setPending({ draftId: r.draftId, title: r.title, kind: 'return' }); setActionText(''); }}
                onCancel={(r) => { setPending({ draftId: r.draftId, title: r.title, kind: 'cancel' }); setActionText(''); }}
                onRemind={(r) => { setPending({ draftId: r.draftId, title: r.title, kind: 'remind' }); setActionText(''); }}
              />
            </div>
          )}
        </>
      ) : null}
    </section>
  );
}

function KpiButton({ label, titleEn, value, active, alert, onClick }: { label: string; titleEn?: string; value: number; active: boolean; alert?: boolean; onClick: () => void }) {
  return (
    <button
      type="button"
      onClick={onClick}
      aria-pressed={active}
      title={titleEn}
      className={alert ? 'kpi alert text-left' : 'kpi text-left'}
      style={{ cursor: 'pointer', outline: active ? '2px solid var(--brand)' : undefined, outlineOffset: 2 }}
    >
      <div className="num">{value}</div>
      {/* R4 : libellé FR visible ; terme canonique EN en `title` (jamais accolé en clair). */}
      <div className="label">{label}</div>
    </button>
  );
}

export function TrackingTable({
  rows,
  canManage,
  onOpen,
  onReturn,
  onCancel,
  onRemind,
}: {
  rows: RequestLineView[];
  canManage: boolean;
  onOpen?: (r: RequestLineView) => void;
  onReturn: (r: RequestLineView) => void;
  onCancel: (r: RequestLineView) => void;
  onRemind?: (r: RequestLineView) => void;
}) {
  const dateFmt = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium' });
  return (
    <table>
      <caption className="visually-hidden">Demandes d’inputs — statut du draft par Direction</caption>
      <thead>
        <tr>
          <th scope="col">Demande</th>
          <th scope="col">Mission</th>
          <th scope="col">Direction</th>
          <th scope="col">Progression</th>
          <th scope="col">Échéance</th>
          <th scope="col">Statut</th>
          <th scope="col">Actions</th>
        </tr>
      </thead>
      <tbody>
        {rows.map((r) => {
          const status = draftStatusLabel(r.status);
          const conf = confidentialityLabel(r.classification);
          const overdue = r.status === 'Overdue';
          // US-039 : une contribution soumise PUIS validée (retenue pour l'assemblage) est VISIBLEMENT
          // acceptée (badge distinct). Le read model peut ne pas encore projeter `reviewStatus` (dépendance
          // back) : tant qu'il est absent, on retombe sur l'affichage « Soumis » habituel.
          const validated = r.status === 'Submitted' && r.reviewStatus === 'Validated';
          // On ne propose plus « Renvoyer en révision » sur une contribution DÉJÀ validée/retenue (sans objet).
          const canReturn = canManage && r.status === 'Submitted' && !validated;
          const canCancel = canManage && (r.status === 'Pending' || r.status === 'Submitted' || r.status === 'Overdue');
          // « Relancer » n'a de sens que sur un Draft encore en attente d'une contribution (Pending/Overdue).
          const canRemind = canManage && Boolean(onRemind) && (r.status === 'Pending' || r.status === 'Overdue');
          return (
            <tr key={r.draftId}>
              <td>
                <b>{r.title}</b>
                {conf.tone !== 'none' ? (
                  <span className="ml-2 align-middle">
                    <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>{conf.fr}</StatusBadge>
                  </span>
                ) : null}
              </td>
              <td className="v">{r.missionId ?? '—'}</td>
              <td>
                <span title={r.departmentCode}>{departmentLabel(r.departmentCode)}</span>
              </td>
              <td>
                {/* US-036 : progression « n reçus / N ciblés » (comptes serveur, cloisonnés au périmètre). */}
                {typeof r.received === 'number' && typeof r.target === 'number' && r.target > 0 ? (
                  <span
                    className="v"
                    aria-label={`${r.received} reçus sur ${r.target} Directions ciblées`}
                    title={`${r.received} / ${r.target} reçus`}
                  >
                    {r.received} / {r.target}
                  </span>
                ) : (
                  <span className="v" aria-hidden="true">—</span>
                )}
              </td>
              <td className={overdue ? 'v' : 'v'} style={overdue ? { color: 'var(--danger)' } : undefined}>
                <time dateTime={r.sendBy}>{dateFmt.format(new Date(r.sendBy))}</time>
              </td>
              {/* W5 : la cellule Statut ne se comprime pas et son badge ne retourne pas à la ligne — plus
                  de chevauchement possible avec les actions voisines (qui, elles, savent s'empiler). */}
              <td className="whitespace-nowrap">
                {validated ? (
                  <StatusBadge tone="success" en={contributionValidatedForAssemblyLabel.en}>
                    {contributionValidatedForAssemblyLabel.fr}
                  </StatusBadge>
                ) : (
                  <StatusBadge tone={status.tone as StatusTone} en={status.en}>
                    {overdue ? <span aria-hidden="true">⚠ </span> : null}{status.fr}
                  </StatusBadge>
                )}
              </td>
              <td>
                <div className="rowcta">
                  {/* US-036 : « Ouvrir » le détail de la demande — action DANS la plateforme (jamais un lien externe). */}
                  {onOpen ? (
                    <button type="button" className="btn" onClick={() => onOpen(r)} aria-label={`Ouvrir la demande : ${r.title}`}>
                      Ouvrir
                    </button>
                  ) : null}
                  {/* R5 : actions rendues seulement si rôle + statut compatibles (masquées, pas désactivées). */}
                  {canRemind ? (
                    <button type="button" className={overdue ? 'btn primary' : 'btn'} onClick={() => onRemind?.(r)} aria-label={`Relancer : ${r.title}`}>
                      Relancer
                    </button>
                  ) : null}
                  {canReturn ? (
                    <button type="button" className="btn" onClick={() => onReturn(r)} aria-label={`Renvoyer en révision : ${r.title}`}>
                      Renvoyer en révision
                    </button>
                  ) : null}
                  {canCancel ? (
                    <button type="button" className="btn" onClick={() => onCancel(r)} aria-label={`Annuler la demande : ${r.title}`}>
                      Annuler
                    </button>
                  ) : null}
                  {!onOpen && !canReturn && !canCancel && !canRemind ? <span className="v">—</span> : null}
                </div>
              </td>
            </tr>
          );
        })}
      </tbody>
    </table>
  );
}
