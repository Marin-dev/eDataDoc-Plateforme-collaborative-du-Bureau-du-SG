// BC-03 — Composant « Request Centre » côté Department (US-031), parcours 2.
//
// REFONTE UI (ADR-024, patron du pilote MissionWorkspace) : plus aucun @fluentui/react-components —
// l'écran ASSEMBLE la FONDATION reskinnée (Skeleton/EmptyState/ErrorState/PermissionDeniedState,
// StatusBadge, ConfidentialityBanner) + les classes de la couche partagée (`.card .badge .btn`) et
// des utilitaires Tailwind là où la maquette diverge. Cible visuelle :
// livrables/02-ui/prototypes/request-centre-department.html (cartes groupées par mission).
//
// Cloisonnement déjà appliqué CÔTÉ SERVEUR (R-INP-06) : le front n'affiche QUE ce que l'API a autorisé —
// seules les demandes de la Direction du contributeur sont reçues (non-rendu, pas de grisage — AB-01).
// Couverture d'états (R2, zéro cul-de-sac) : Chargement (skeleton) / Vide (guidant) / Succès / Erreur
// (reprise) / Permission refusée (neutre, sans fuite). A11y (R3) : région live, « En retard » doublé
// d'un libellé + icône (jamais couleur seule), libellé FR + canonique EN en title/aria.

import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  ConfidentialityBanner,
  EmptyState,
  ErrorState,
  Field,
  PermissionDeniedState,
  Select,
  Skeleton,
  StatusBadge,
  type ConfidentialityLevel,
  type StatusTone,
} from '../../src/foundation';
import { type RequestLineView, type RequestsApi } from './requestsApi';
import type { DerivedDraftStatusCode } from './requestsLabels';
import { confidentialityLabel, contributionValidatedForAssemblyLabel, departmentLabel, draftStatusLabel, requestsEntityLabels } from './requestsLabels';

type ViewState = 'loading' | 'ready' | 'empty' | 'forbidden' | 'error';

// US-031 (R-AUDIT-09) — Filtrage CLIENT par statut (les demandes sont déjà cloisonnées serveur, R-INP-06 ;
// commodité de vue, jamais une frontière de sécurité). Logique PURE exportée pour preuve L3.
const REQUEST_STATUS_ORDER: DerivedDraftStatusCode[] = ['Pending', 'Overdue', 'Submitted', 'NoInputsIntended', 'CancelledByDataDoc'];

/** Statuts réellement présents dans le jeu de demandes (ordre stable), pour ne proposer que des filtres utiles. */
export function requestStatusesPresent(rows: readonly RequestLineView[]): DerivedDraftStatusCode[] {
  const present = new Set(rows.map((r) => r.status));
  return REQUEST_STATUS_ORDER.filter((s) => present.has(s));
}

/** Filtre les demandes par statut ('all' = tout). Ne mute pas l'entrée. */
export function filterRequestsByStatus(
  rows: readonly RequestLineView[],
  status: DerivedDraftStatusCode | 'all',
): RequestLineView[] {
  return status === 'all' ? [...rows] : rows.filter((r) => r.status === status);
}

export interface RequestCentreProps {
  api: RequestsApi;
  /** Ouvrir la Draft Zone d'une demande — action DANS la plateforme (jamais un lien externe). */
  onOpenDraft?: (draftId: string) => void;
  onExit?: () => void;
}

export function RequestCentre({ api, onOpenDraft, onExit }: RequestCentreProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [rows, setRows] = useState<RequestLineView[]>([]);
  // US-031 (R-AUDIT-09) : filtre léger par statut dans l'en-tête. Filtrage CLIENT (les demandes sont déjà
  // cloisonnées serveur — R-INP-06 ; ce filtre est une commodité de vue, jamais une frontière de sécurité).
  const [statusFilter, setStatusFilter] = useState<DerivedDraftStatusCode | 'all'>('all');
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;

    setState('loading');
    const result = await api.listMyRequests(controller.signal);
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
        break;
    }
  }, [api]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  // Bandeau de confidentialité si au moins une demande visible porte un niveau > Interne (R5).
  const hasConfidential = useMemo(
    () => rows.some((r) => r.classification === 'Confidential' || r.classification === 'HighlyConfidential'),
    [rows],
  );
  const highest: ConfidentialityLevel = useMemo(
    () => (rows.some((r) => r.classification === 'HighlyConfidential') ? 'highly' : 'confidential'),
    [rows],
  );

  const statusesPresent = useMemo(() => requestStatusesPresent(rows), [rows]);
  const visibleRows = useMemo(() => filterRequestsByStatus(rows, statusFilter), [rows, statusFilter]);

  return (
    <section aria-labelledby="rc-title" lang="fr">
      {state === 'ready' && hasConfidential ? (
        <div className="-mx-7 mb-2">
          <ConfidentialityBanner level={highest} en={highest === 'highly' ? 'Highly confidential' : 'Confidential'} />
        </div>
      ) : null}

      <div className="pagehead pagehead-row">
        <div>
          <h1 id="rc-title" title={requestsEntityLabels.requestCentre.en}>
            {requestsEntityLabels.requestCentre.fr}
          </h1>
          <p className="sub">Les demandes d’inputs adressées à votre Direction. Ouvrez-en une pour contribuer.</p>
        </div>
        {/* US-031 : filtre léger par statut, présent seulement quand il y a au moins 2 statuts à trier. */}
        {state === 'ready' && statusesPresent.length > 1 ? (
          <div className="actions" style={{ minWidth: 220 }}>
            <Field label="Filtrer par statut">
              {({ controlId }) => (
                <Select
                  id={controlId}
                  value={statusFilter}
                  onChange={(e) => setStatusFilter(e.target.value as DerivedDraftStatusCode | 'all')}
                  aria-label="Filtrer mes demandes par statut (canonical: Draft status)"
                >
                  <option value="all">Tous les statuts</option>
                  {statusesPresent.map((s) => (
                    <option key={s} value={s}>{draftStatusLabel(s).fr}</option>
                  ))}
                </Select>
              )}
            </Field>
          </div>
        ) : null}
      </div>

      {/* Région live : annonce le chargement/mises à jour aux lecteurs d'écran (R3). */}
      <div role="status" aria-live="polite">
        {state === 'loading' ? <Skeleton lines={3} variant="row" label="Chargement de mes demandes" /> : null}
        {state === 'empty' ? (
          <EmptyState
            title="Rien à faire pour l’instant"
            description="Aucune demande d’input n’est adressée à votre Direction en ce moment. Vous serez notifié dès qu’une demande arrivera."
            action={{ label: 'Revenir à l’accueil', onClick: () => onExit?.() }}
          />
        ) : null}
        {state === 'forbidden' ? (
          <PermissionDeniedState
            title="Accès non disponible"
            description="Votre profil ne donne pas accès au centre des demandes. Le serveur reste l’autorité."
            action={{ label: 'Revenir à l’accueil', onClick: () => onExit?.() }}
          />
        ) : null}
        {state === 'error' ? (
          <ErrorState
            title="Impossible de charger vos demandes"
            description="Une erreur est survenue. Vous pouvez réessayer."
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        ) : null}
        {state === 'ready' ? (
          visibleRows.length === 0 ? (
            <div className="errorstate !py-4" role="status">
              <p className="!mb-0">Aucune demande ne correspond au statut sélectionné.</p>
              <button type="button" className="btn ghost mt-2" onClick={() => setStatusFilter('all')}>
                Réinitialiser le filtre
              </button>
            </div>
          ) : (
            <RequestList rows={visibleRows} onOpenDraft={onOpenDraft} />
          )
        ) : null}
      </div>
    </section>
  );
}

/** Regroupe les demandes par mission (préserve l'ordre serveur), pour un rendu en cartes (maquette). */
function groupByMission(rows: RequestLineView[]): { key: string; label: string; rows: RequestLineView[] }[] {
  const groups: { key: string; label: string; rows: RequestLineView[] }[] = [];
  const index = new Map<string, number>();
  for (const r of rows) {
    const key = r.missionId ?? '__none__';
    let i = index.get(key);
    if (i === undefined) {
      i = groups.length;
      index.set(key, i);
      groups.push({ key, label: r.missionId ?? 'Hors mission', rows: [] });
    }
    groups[i].rows.push(r);
  }
  return groups;
}

export function RequestList({
  rows,
  onOpenDraft,
}: {
  rows: RequestLineView[];
  onOpenDraft?: (draftId: string) => void;
}) {
  const dateFmt = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium' });
  const groups = groupByMission(rows);

  return (
    <div aria-label="Liste de mes demandes">
      {groups.map((g) => (
        <div key={g.key}>
          <h2 className="missgroup mt-6 mb-2.5 text-xs font-bold uppercase tracking-wide text-ink-soft">{g.label}</h2>
          <div className="grid gap-4" style={{ gridTemplateColumns: 'repeat(auto-fill, minmax(320px, 1fr))' }}>
            {g.rows.map((r) => {
              const status = draftStatusLabel(r.status);
              const conf = confidentialityLabel(r.classification);
              const overdue = r.status === 'Overdue';
              // US-039 : contribution soumise PUIS validée (retenue pour l'assemblage) → badge d'acceptation
              // distinct côté contributeur (plus « seulement Soumis »). `reviewStatus` optionnel : tant que
              // le read model ne le projette pas (dépendance back), on retombe sur « Soumis ».
              const validated = r.status === 'Submitted' && r.reviewStatus === 'Validated';
              return (
                <article
                  key={r.draftId}
                  className="card flex flex-col gap-3"
                  style={overdue ? { borderColor: 'var(--danger)', background: 'var(--danger-bg)' } : undefined}
                >
                  <div className="flex items-start justify-between gap-2.5">
                    <div>
                      <h3 className="m-0 text-base font-semibold text-ink">
                        {r.title}
                        {conf.tone !== 'none' ? (
                          <span className="ml-2 align-middle">
                            <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>{conf.fr}</StatusBadge>
                          </span>
                        ) : null}
                      </h3>
                      <div className="text-xs text-ink-soft">{departmentLabel(r.departmentCode)} · {r.deliverable}</div>
                    </div>
                    {validated ? (
                      <StatusBadge tone="success" en={contributionValidatedForAssemblyLabel.en}>
                        {contributionValidatedForAssemblyLabel.fr}
                      </StatusBadge>
                    ) : (
                      <StatusBadge tone={status.tone as StatusTone} en={status.en}>
                        {overdue ? <span aria-hidden="true">⚠ </span> : null}{status.fr}
                      </StatusBadge>
                    )}
                  </div>

                  <div className="mt-0.5 flex items-center justify-between border-t pt-3" style={{ borderColor: 'var(--stroke-soft)' }}>
                    <span
                      className={overdue ? 'text-[13px] font-semibold text-danger' : 'text-[13px] text-ink-soft'}
                      aria-label={`${requestsEntityLabels.deadline.fr} (${requestsEntityLabels.deadline.en})`}
                    >
                      Échéance : <time dateTime={r.sendBy}>{dateFmt.format(new Date(r.sendBy))}</time>
                    </span>
                    {onOpenDraft ? (
                      <button
                        type="button"
                        className="btn primary"
                        onClick={() => onOpenDraft(r.draftId)}
                        aria-label={`Ouvrir la zone de travail (Draft Zone) pour « ${r.title} »`}
                      >
                        Contribuer
                      </button>
                    ) : null}
                  </div>
                </article>
              );
            })}
          </div>
        </div>
      ))}
    </div>
  );
}
