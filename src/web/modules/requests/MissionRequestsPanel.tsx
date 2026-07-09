// BC-03 → UR1/W4 — Liste PILOTABLE des demandes d'inputs d'une mission, embarquée dans l'onglet « Demandes »
// de l'espace mission. Corrige l'anti-pattern « compteur mort » : le workspace n'affichait qu'un nombre et
// renvoyait vers le suivi GLOBAL (`/suivi-demandes`), rompant le contexte mission.
//
// Réutilise le READ MODEL de suivi EXISTANT (`requestsApi.track(missionId)` → RequestTrackingReader serveur,
// cloisonné par droits ET borné à la mission) et le composant `TrackingTable` (mêmes actions Ouvrir/Relancer/
// Renvoyer/Annuler in situ). AUCUN recalcul de statut/libellé côté client (R4) ; le serveur reste l'autorité
// (une mission hors périmètre ne fait apparaître aucune ligne — jamais un contournement du cloisonnement).
// Actions conditionnées état + rôle (R5) : rendues seulement pour un DataDoc et un statut compatible (masquées,
// pas grisées). Couverture d'états (R2) : Chargement / Vide (CTA) / Succès / Erreur (reprise) / Permission neutre.

import { useCallback, useEffect, useRef, useState } from 'react';
import { EmptyState, ErrorState, Skeleton } from '../../src/foundation';
import type { RequestLineView, RequestsApi } from './requestsApi';
import { TrackingTable } from './RequestTrackingDashboard';

type ViewState = 'loading' | 'ready' | 'empty' | 'forbidden' | 'error';

interface PendingAction {
  draftId: string;
  title: string;
  kind: 'return' | 'cancel' | 'remind';
}

export interface MissionRequestsPanelProps {
  api: Pick<RequestsApi, 'track' | 'remind' | 'returnForRevision' | 'cancelDraft'>;
  missionId: string;
  /** Rôle DataDoc/Coordinator (P03/P05) : conditionne les actions de cycle de vie (R5). */
  canManage: boolean;
  /** Ouvrir le détail d'une demande (in-app, jamais un cul-de-sac). */
  onOpen?: (row: RequestLineView) => void;
  /** Ouvrir le suivi COMPLET (écran global filtrable) — conservé comme sortie complémentaire. */
  onOpenFullTracking?: () => void;
}

export function MissionRequestsPanel({ api, missionId, canManage, onOpen, onOpenFullTracking }: MissionRequestsPanelProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [rows, setRows] = useState<RequestLineView[]>([]);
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
    // Borne le suivi À la mission (US-021, R-AUDIT-09) : bornage/validation serveur (jamais un contournement).
    const result = await api.track(missionId, controller.signal);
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
  }, [api, missionId]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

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
    <div className="card">
      <div className="sectionhead">
        <h3 title="Mission requests">Demandes de la mission</h3>
        {onOpenFullTracking ? (
          <button type="button" className="btn" onClick={onOpenFullTracking}>Ouvrir le suivi complet</button>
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
        {state === 'loading' ? <Skeleton lines={3} variant="row" label="Chargement des demandes de la mission" /> : null}
        {state === 'empty' ? (
          <EmptyState
            title="Aucune demande d'inputs"
            description="Aucune demande d'inputs sur cette mission pour le moment."
            action={
              onOpenFullTracking
                ? { label: 'Ouvrir le suivi complet', onClick: onOpenFullTracking }
                : { label: 'Actualiser', onClick: () => void load() }
            }
          />
        ) : null}
        {state === 'forbidden' ? (
          <p className="text-[13px] text-ink-soft" role="status">
            Le pilotage des demandes de cette mission n'est pas disponible avec votre profil.
          </p>
        ) : null}
        {state === 'error' ? (
          <ErrorState
            title="Demandes indisponibles"
            description="Impossible de charger les demandes de la mission."
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        ) : null}
      </div>

      {pending ? (
        <div role="group" aria-label="Confirmer l’action" className="card mb-3 mt-3">
          <h4 className="m-0 mb-1.5 text-[15px]">
            {pending.kind === 'return' ? 'Renvoyer en révision' : pending.kind === 'cancel' ? 'Annuler la demande' : 'Relancer'} — « {pending.title} »
          </h4>
          <p className="hint m-0">
            {pending.kind === 'return'
              ? 'La demande repassera « En attente » ; l’historique de la contribution est conservé.'
              : pending.kind === 'cancel'
                ? 'La demande sera retirée des vues actives (aucune suppression physique — conservée pour l’audit).'
                : 'Une notification de relance (échéance approchante) sera envoyée dans la plateforme aux contributeurs concernés.'}
          </p>
          <div className="mt-2 flex flex-wrap items-end gap-2">
            {pending.kind !== 'remind' ? (
              <div style={{ flex: 1, minWidth: 260 }}>
                <label className="field">
                  <span>{pending.kind === 'return' ? 'Feedback pour le contributeur (requis)' : 'Motif (optionnel)'}</span>
                  <input className="input" value={actionText} disabled={busy} onChange={(e) => setActionText(e.target.value)} aria-label="Message associé à l’action" />
                </label>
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

      {state === 'ready' ? (
        <div className="mt-2" style={{ padding: '2px 0' }}>
          <TrackingTable
            rows={rows}
            canManage={canManage}
            onOpen={onOpen}
            onReturn={(r) => { setPending({ draftId: r.draftId, title: r.title, kind: 'return' }); setActionText(''); }}
            onCancel={(r) => { setPending({ draftId: r.draftId, title: r.title, kind: 'cancel' }); setActionText(''); }}
            onRemind={(r) => { setPending({ draftId: r.draftId, title: r.title, kind: 'remind' }); setActionText(''); }}
          />
        </div>
      ) : null}
    </div>
  );
}
