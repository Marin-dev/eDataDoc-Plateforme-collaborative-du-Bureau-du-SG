// BC-05 — Inbox « Mes approbations » (US-055). Point d'entrée manquant : l'approbateur P02 (SGM) découvre
// ici les sign-offs en attente de SA décision SANS connaître l'URL directe, puis atteint le SignOffPanel
// (US-051) où la décision reste régie serveur. La liste est calculée CÔTÉ SERVEUR (garde CanDecide,
// SEC-REQ-05) : un non-approbateur reçoit [] (l'entrée de nav n'est de toute façon pas rendue pour lui,
// R-ACC-06/R5 — table routeAccess). Aucun contenu documentaire n'est exposé (non-divulgation).
//
// Règles UI (ui-frontend-quality) :
//   R2 — états complets, ZÉRO cul-de-sac : Chargement (skeleton) / Vide (« Aucune approbation en attente »
//        + action de sortie) / Succès / Erreur (« Réessayer »).
//   R3 — a11y : région live role="status", table sémantique, statut/étape jamais couleur seule
//        (StatusBadge = libellé + point ; « Étape k/n » libellé explicite), FR affiché + EN en title.
//   R4 — libellés du design-system (stepIndicator, confidentialité) ; jamais recalculés ad hoc.

import { useCallback, useEffect, useRef, useState } from 'react';
import { EmptyState, ErrorState, Skeleton, StatusBadge } from '../../src/foundation';
import { listPendingApprovals, type PendingApproval, type PendingApprovalsResult } from './signoffApi';
import { stepIndicator } from './signoffLabels';

type ViewState = 'loading' | 'ready' | 'empty' | 'error';

/** Confidentialité de la cible → marqueur non-couleur-seule (label + ton). Jamais de titre confidentiel exposé. */
const CONFIDENTIALITY: Record<string, { fr: string; en: string; confidential: boolean }> = {
  PublicInternal: { fr: 'Public / Interne', en: 'Public / Internal', confidential: false },
  Confidential: { fr: 'Confidentiel', en: 'Confidential', confidential: true },
  HighlyConfidential: { fr: 'Fortement confidentiel', en: 'Highly confidential', confidential: true },
};

export interface MesApprobationsProps {
  /** Ouvre le SignOffPanel de la cible (routage vers /missions/:missionId/documents/:signOffId/signoff). */
  onOpen: (item: PendingApproval) => void;
  /** Action de sortie (état Vide / navigation « retour à l'accueil ») — jamais de cul-de-sac. */
  onExit: () => void;
  /** Chargeur injectable (défaut = appel réel BC-05). Permet la preuve L3/UI SSR sans réseau. */
  load?: (signal?: AbortSignal) => Promise<PendingApprovalsResult>;
}

export function MesApprobations({ onOpen, onExit, load = listPendingApprovals }: MesApprobationsProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [items, setItems] = useState<PendingApproval[]>([]);
  const abortRef = useRef<AbortController | null>(null);

  const refresh = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setState('loading');

    const result = await load(controller.signal);
    if (controller.signal.aborted) return;

    if (result.kind === 'ok') {
      setItems(result.items);
      setState(result.items.length === 0 ? 'empty' : 'ready');
    } else {
      setState('error');
    }
  }, [load]);

  useEffect(() => {
    void refresh();
    return () => abortRef.current?.abort();
  }, [refresh]);

  return (
    <section aria-label="Mes approbations" aria-roledescription="Approvals inbox" lang="fr">
      <div className="pagehead-row">
        <div>
          <h1 className="m-0 text-[26px] font-semibold text-brand" title="My approvals">Mes approbations</h1>
          <p className="mt-1 text-ink-soft" title="Sign-offs awaiting your decision">
            Sign-offs en attente de votre décision
          </p>
        </div>
      </div>

      <div role="status" aria-live="polite" className="mt-3">
        {state === 'loading' && (
          <div className="card">
            <Skeleton lines={1} label="Chargement de vos approbations en attente" />
            <Skeleton lines={3} variant="row" label="Chargement de vos approbations en attente" />
          </div>
        )}

        {state === 'error' && (
          <div className="card">
            <ErrorState
              title="Impossible de charger vos approbations"
              description="Le service n’a pas répondu. Vérifiez votre connexion, puis réessayez."
              action={{ label: 'Réessayer', onClick: () => void refresh() }}
            />
          </div>
        )}

        {state === 'empty' && (
          <div className="card">
            <EmptyState
              title="Aucune approbation en attente"
              description="Vous n’avez aucun sign-off à décider pour le moment. Les nouvelles demandes apparaîtront ici."
              action={{ label: 'Revenir à l’accueil', onClick: onExit }}
            />
          </div>
        )}

        {state === 'ready' && (
          <div className="card !overflow-hidden !p-0">
            <header className="flex items-center justify-between border-b border-stroke px-5 py-4">
              <h2 className="m-0 text-[15px] text-brand">
                {items.length} approbation{items.length > 1 ? 's' : ''} en attente
              </h2>
            </header>
            <PendingTable items={items} onOpen={onOpen} />
          </div>
        )}
      </div>
    </section>
  );
}

/** Table des sign-offs en attente (exportée pour la preuve L3/UI). Les plus anciens d'abord (ordre serveur). */
export function PendingTable({
  items,
  onOpen,
}: {
  items: PendingApproval[];
  onOpen: (item: PendingApproval) => void;
}) {
  return (
    <table>
      <caption className="visually-hidden">Sign-offs en attente de votre décision, les plus anciens d’abord</caption>
      <thead>
        <tr>
          <th scope="col">Document / mission</th>
          <th scope="col">Étape</th>
          <th scope="col">Confidentialité</th>
          <th scope="col"><span className="visually-hidden">Actions</span></th>
        </tr>
      </thead>
      <tbody>
        {items.map((item) => {
          const step = stepIndicator(item.currentStep, item.depth);
          const conf = CONFIDENTIALITY[item.confidentialityCode] ?? {
            fr: item.confidentialityCode,
            en: item.confidentialityCode,
            confidential: false,
          };
          return (
            <tr key={item.signOffId}>
              <td>
                <div className="font-semibold text-brand">
                  <button
                    type="button"
                    className="border-none bg-transparent p-0 text-left font-semibold text-brand"
                    style={{ cursor: 'pointer', font: 'inherit' }}
                    onClick={() => onOpen(item)}
                    title="Open sign-off"
                  >
                    Document {item.targetId}
                  </button>
                </div>
                <div className="text-xs text-ink-soft">Mission {item.missionId} · version {item.version}</div>
              </td>
              <td className="v">
                {step ? <StatusBadge tone="neutral">{step}</StatusBadge> : <span className="text-ink-soft">—</span>}
              </td>
              <td className="v">
                <StatusBadge tone={conf.confidential ? 'warning' : 'neutral'} en={conf.en}>
                  {conf.confidential ? <span aria-hidden="true">🔒 </span> : null}
                  {conf.fr}
                </StatusBadge>
              </td>
              <td className="rowcta">
                <button
                  type="button"
                  className="btn primary"
                  aria-label={`Décider le sign-off du document ${item.targetId} (mission ${item.missionId})`}
                  title="Decide"
                  onClick={() => onOpen(item)}
                >
                  Décider
                </button>
              </td>
            </tr>
          );
        })}
      </tbody>
    </table>
  );
}
