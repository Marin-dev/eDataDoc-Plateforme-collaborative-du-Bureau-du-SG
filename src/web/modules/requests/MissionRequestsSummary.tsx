// BC-03 → US-021 (R-AUDIT-09) — Widget « Suivi des demandes » de l'onglet Aperçu de l'espace mission.
//
// Réutilise le READ MODEL de suivi EXISTANT (requestsApi.track filtré par mission → RequestTrackingReader
// serveur, cloisonné par droits) : AUCUN recalcul de statut ni de libellé côté client (R4). Rend un
// bandeau de progression « Reçues / En attente / En retard » + la liste « Prochaines échéances » TRIÉE
// par échéance croissante (statut dérivé serveur, dont Overdue — jamais l'horloge client).
//
// Sécurité (R5) : la mission filtre le suivi mais ne contourne jamais le cloisonnement (le serveur ne
// renvoie que le périmètre autorisé). Rôle non habilité au suivi (P04 / contributeur) → le widget se
// retire silencieusement (aucun état d'erreur bruyant, aucune fuite) : il est COMPLÉMENTAIRE de l'Aperçu.

import { useCallback, useEffect, useRef, useState } from 'react';
import { Skeleton, StatusBadge, type StatusTone } from '../../src/foundation';
import type { RequestsApi, RequestLineView } from './requestsApi';
import { draftStatusLabel } from './requestsLabels';

type ViewState = 'loading' | 'ready' | 'empty' | 'hidden' | 'error';

/** Ton design-system (draftStatusLabel) → ton du StatusBadge fondation. */
const STATUS_TONE: Record<'info' | 'success' | 'neutral' | 'danger', StatusTone> = {
  info: 'info',
  success: 'success',
  neutral: 'neutral',
  danger: 'danger',
};

export interface MissionRequestsSummaryProps {
  /** Client BC-03 (seule la lecture `track` est utilisée). */
  api: Pick<RequestsApi, 'track'>;
  missionId: string;
  /** Nombre maximal d'échéances listées (progressive disclosure). */
  maxDeadlines?: number;
}

/** Une ligne « à venir » = demande encore attendue (Pending ou Overdue), triable par échéance. */
function isUpcoming(line: RequestLineView): boolean {
  return line.status === 'Pending' || line.status === 'Overdue';
}

const dateFmt = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium' });

export function MissionRequestsSummary({ api, missionId, maxDeadlines = 5 }: MissionRequestsSummaryProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [lines, setLines] = useState<RequestLineView[]>([]);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setState('loading');

    const result = await api.track(missionId, controller.signal);
    if (controller.signal.aborted) return;

    switch (result.kind) {
      case 'ok':
        setLines(result.value);
        setState(result.value.length === 0 ? 'empty' : 'ready');
        break;
      case 'forbidden':
        // Rôle non habilité au suivi : widget retiré (complémentaire, aucune fuite — R5).
        setState('hidden');
        break;
      default:
        setState('error');
    }
  }, [api, missionId]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  if (state === 'hidden') return null;

  if (state === 'loading') {
    return (
      <div className="card" aria-busy="true" aria-label="Chargement du suivi des demandes">
        <h3 title="Requests">Suivi des demandes</h3>
        <Skeleton lines={3} variant="row" label="Chargement du suivi des demandes" />
      </div>
    );
  }

  if (state === 'error') {
    return (
      <div className="card">
        <h3 title="Requests">Suivi des demandes</h3>
        <p className="text-[13px] text-ink-soft" role="status">
          Le suivi des demandes est momentanément indisponible.{' '}
          <button type="button" className="btn ghost" onClick={() => void load()}>Réessayer</button>
        </p>
      </div>
    );
  }

  return <MissionRequestsBreakdown lines={lines} maxDeadlines={maxDeadlines} isEmpty={state === 'empty'} />;
}

/**
 * Vue PURE (testable en SSR) : bandeau de progression + prochaines échéances, calculés à partir des
 * lignes de suivi DÉJÀ cloisonnées serveur. Aucune requête, aucun recalcul de statut (dérivé serveur).
 */
export function MissionRequestsBreakdown({
  lines,
  maxDeadlines = 5,
  isEmpty = false,
}: {
  lines: RequestLineView[];
  maxDeadlines?: number;
  isEmpty?: boolean;
}) {
  // Bandeau de progression (Reçues / En attente / En retard) — dérivé du read model serveur.
  const received = lines.filter((l) => l.status === 'Submitted' || l.status === 'NoInputsIntended').length;
  const pending = lines.filter((l) => l.status === 'Pending').length;
  const overdue = lines.filter((l) => l.status === 'Overdue').length;

  // « Prochaines échéances » : demandes encore attendues, triées par échéance croissante.
  const upcoming = lines
    .filter(isUpcoming)
    .slice()
    .sort((a, b) => new Date(a.sendBy).getTime() - new Date(b.sendBy).getTime())
    .slice(0, maxDeadlines);

  const total = received + pending + overdue;

  return (
    <div className="card">
      <h3 title="Requests">Suivi des demandes</h3>

      {/* Désambiguïsation (BC-02 vs BC-03) : ce bloc décompte les CONTRIBUTIONS attendues PAR DIRECTION
          (une ligne = une Direction sollicitée), tandis que le compteur « Demandes d'inputs » de l'Aperçu
          décompte les DEMANDES émises. Une même demande pouvant viser plusieurs Directions, les deux totaux
          diffèrent sans se contredire. Mention explicite ci-dessous (R4/R5, jamais de recalcul de statut). */}
      <p className="mb-3 text-[12px] text-ink-soft" title="Contributions expected per Department (one line per Department)">
        {total} contribution{total > 1 ? 's' : ''} attendue{total > 1 ? 's' : ''} par Direction.{' '}
        Une demande d'inputs peut viser plusieurs Directions.
      </p>

      {/* Bandeau breakdown : jamais couleur seule — chaque compteur porte un libellé (R3). */}
      <div className="mb-4 flex flex-wrap gap-2.5" role="group" aria-label="Contributions attendues par Direction pour la mission">
        <Stat n={received} label="Reçues" tone="success" />
        <Stat n={pending} label="En attente" tone="info" />
        <Stat n={overdue} label="En retard" tone={overdue > 0 ? 'danger' : 'muted'} />
      </div>

      <h4 className="mb-2 mt-0 text-[13px] font-semibold text-ink">Prochaines échéances</h4>
      {isEmpty ? (
        <p className="text-[13px] text-ink-soft" role="status">
          Aucune demande d'inputs rattachée à cette mission pour l'instant.
        </p>
      ) : upcoming.length === 0 ? (
        <p className="text-[13px] text-ink-soft" role="status">
          Toutes les demandes attendues ont été reçues.
        </p>
      ) : (
        <ul className="dl" aria-label="Prochaines échéances des demandes">
          {upcoming.map((line) => {
            const status = draftStatusLabel(line.status);
            return (
              <li key={line.draftId}>
                <div className="who">
                  <div className="t">{line.deliverable || line.title}</div>
                  <div className="s">
                    {line.departmentCode} · échéance le{' '}
                    <time dateTime={line.sendBy}>{dateFmt.format(new Date(line.sendBy))}</time>
                  </div>
                </div>
                <StatusBadge tone={STATUS_TONE[status.tone] ?? 'neutral'} en={status.en}>{status.fr}</StatusBadge>
              </li>
            );
          })}
        </ul>
      )}
    </div>
  );
}

/** Compteur du bandeau (libellé toujours présent — jamais la couleur seule, R3). */
function Stat({ n, label, tone }: { n: number; label: string; tone: 'success' | 'info' | 'danger' | 'muted' }) {
  const toneClass =
    tone === 'success' ? 'text-success'
      : tone === 'danger' ? 'text-danger'
        : tone === 'info' ? 'text-brand'
          : 'text-ink-soft';
  return (
    <div className="flex min-w-[92px] flex-col rounded-m border border-stroke bg-surface-alt px-3 py-2">
      <span className={`text-[20px] font-semibold leading-none ${toneClass}`}>{n}</span>
      <span className="mt-1 text-[12px] text-ink-soft">{label}</span>
    </div>
  );
}
