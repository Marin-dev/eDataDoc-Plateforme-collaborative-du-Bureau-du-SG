// BC-05 — Panneau de Sign-off (décision + audit), écran sign-off-approbation (US-050/051/052/053).
//
// REFONTE UI (ADR-024, lane BC-04/BC-05) : reconstruit en Tailwind + DaisyUI (thème « edatadoc »). Il
// n'utilise PLUS @fluentui/react-components. Il assemble la couche FONDATION (Skeleton, Field/Textarea,
// StatusBadge, ErrorState, PermissionDeniedState) + des utilitaires Tailwind. Cible visuelle :
// livrables/02-ui/prototypes/sign-off-approbation.html.
//
// La LOGIQUE et le CÂBLAGE sont conservés (fetchSignOff / submitDecision — BC-05, host :5000). L'historique
// append-only (R-SGN-02 / R-AUD-01) est rendu EN LECTURE SEULE à partir des `ApprovalDecision[]` immuables
// portées par la `SignOffView` (BC-05), sans dépendre du composant AuditTrail d'une autre lane (BC-10) —
// évite tout Fluent résiduel et reste fidèle au contrat de liaison de données de la spec (décisions :
// approbateur / horodatage / verdict / version exacte / motif). Aucune écriture/édition possible (append-only).
//
// Règles UI appliquées :
//   R2 — états complets : Chargement / Vide (aucune décision) / Succès / Erreur (retry) / Permission refusée.
//   R3 — a11y : région live role="status", focus visible, motif requis + erreur liée (aria-describedby),
//        statut jamais porté par la couleur seule (libellé + point), FR affiché + EN en title/aria-label.
//   R5 — le bloc Décision est MASQUÉ (pas grisé) si le contexte n'est pas l'approbateur habilité de
//        l'étape courante (garde serveur faisant foi ; l'UI ne révèle pas d'action non autorisée).

import { useCallback, useEffect, useRef, useState } from 'react';
import {
  ErrorState,
  Field,
  PermissionDeniedState,
  Skeleton,
  StatusBadge,
  Textarea,
  type StatusTone,
} from '../../src/foundation';
import {
  type ApprovalDecisionView,
  type DecisionInput,
  type SignOffResult,
  type SignOffView,
  type VerdictCode,
  fetchSignOff,
  requestNewSignOff,
  submitDecision,
} from './signoffApi';
import { stateLabel, stepIndicator, verdictLabel, type Tone } from './signoffLabels';
import type { DocumentsApi } from '../documents/documentsApi';
import { StructuredContentPreview } from '../documents/StructuredContentPreview';

type ViewState = 'loading' | 'ready' | 'error' | 'forbidden';

/** IM3 — Phrase de conséquence par verdict irréversible, affichée à l'étape de confirmation. */
const CONSEQUENCE: Partial<Record<VerdictCode, string>> = {
  Approve: 'Approuver rend cette version faisant foi et clôt le sign-off — action non réversible.',
  Reject: 'Rejeter clôt le sign-off sur un refus — action non réversible.',
};

/** Ton design-system Sign-off → ton du StatusBadge fondation (jamais couleur seule). */
const TONE: Record<Tone, StatusTone> = {
  informative: 'info',
  brand: 'info',
  success: 'success',
  warning: 'warning',
  danger: 'danger',
};

export interface SignOffPanelProps {
  signOffId: string;
  onExit?: () => void;
  /**
   * US-045 (ADR-030) — Client BC-04 pour l'aperçu STRUCTURÉ de la version figée. Fourni, P02 RELIT le contenu
   * consolidé (sections texte + sources + marqueur) AVANT de décider (spec sign-off-approbation §Aperçu). La
   * garde de lecture reste serveur ; si absent, le panneau reste fonctionnel sans la zone d'aperçu.
   */
  documentsApi?: DocumentsApi;
}

export function SignOffPanel({ signOffId, onExit, documentsApi }: SignOffPanelProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [signOff, setSignOff] = useState<SignOffView | null>(null);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;

    setState('loading');
    const result = await fetchSignOff(signOffId, controller.signal);
    if (controller.signal.aborted) return;
    applyResult(result, setSignOff, setState);
  }, [signOffId]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  return (
    <section aria-label="Panneau de sign-off" aria-roledescription="Sign-off panel" lang="fr">
      <div className="pagehead-row">
        <div>
          <h1 className="m-0 text-[26px] font-semibold text-brand" title="Sign-off">Sign-off (approbation)</h1>
          <p className="mt-1 text-ink-soft" title="Approval of a frozen version">Approbation d'une version figée</p>
        </div>
        {signOff && (
          <div className="actions">
            <SignOffStatus signOff={signOff} />
          </div>
        )}
      </div>

      {/* REFONTE E3 (Stitch « sign_off_approbation ») — DEUX PANNEAUX CÔTE À CÔTE : à gauche (≈60 %) l'aperçu
          figé du document ; à droite (≈40 %, sticky) le bloc Décision (étape k/n en tête + 3 actions) puis la
          timeline immuable. La logique (fetch / decision / append-only) est INCHANGÉE ; seule la disposition
          change. Empilé en une colonne sous le point de rupture (lg). */}
      <div className="mt-4 grid grid-cols-1 gap-6 lg:grid-cols-[minmax(0,3fr)_minmax(320px,2fr)] lg:items-start">
        {/* Colonne GAUCHE — Aperçu STRUCTURÉ de la version figée (US-045, ADR-030). P02 relit le contenu
            consolidé (sections texte + sources + marqueur) AVANT de décider. Garde de lecture serveur ;
            neutralisation au sink (ADR-013). */}
        <div className="min-w-0">
          {signOff && documentsApi ? (
            <StructuredContentPreview
              api={documentsApi}
              missionId={signOff.missionId}
              finalDocId={signOff.targetId}
              versionId={signOff.version}
              onExit={onExit}
            />
          ) : (
            <div className="card">
              <p className="m-0 text-[13px] text-ink-soft" role="status">
                L’aperçu du document figé s’affiche ici une fois la version chargée.
              </p>
            </div>
          )}
        </div>

        {/* Colonne DROITE — Décision (sticky) + historique immuable. */}
        <div className="flex flex-col gap-4 lg:sticky lg:top-4">
          {/* Région live : annonce les changements d'état aux lecteurs d'écran (R3). */}
          <div role="status" aria-live="polite">
            {state === 'loading' && <Skeleton lines={2} variant="row" label="Chargement du sign-off" />}
            {state === 'forbidden' && (
              <PermissionDeniedState
                title="Accès non autorisé"
                description="Vous n'êtes pas habilité à consulter ce sign-off. Le serveur reste l'autorité."
                action={{ label: 'Revenir à l’accueil', onClick: () => onExit?.() }}
              />
            )}
            {state === 'error' && (
              <ErrorState
                title="Impossible de charger le sign-off"
                description="Une erreur est survenue. Vous pouvez réessayer."
                action={{ label: 'Réessayer', onClick: () => void load() }}
              />
            )}
            {state === 'ready' && signOff && (
              <ReadyState signOff={signOff} onDecided={(s) => setSignOff(s)} onReload={load} />
            )}
          </div>

          {/* Historique append-only en lecture seule (R-SGN-02 / R-AUD-01) — rendu depuis les décisions
              immuables de la SignOffView (BC-05). Aucune édition/suppression possible côté UI. */}
          {signOff && <DecisionHistory decisions={signOff.decisions} />}
        </div>
      </div>
    </section>
  );
}

function applyResult(
  result: SignOffResult,
  setSignOff: (s: SignOffView | null) => void,
  setState: (s: ViewState) => void,
) {
  switch (result.kind) {
    case 'ok':
      setSignOff(result.signOff);
      setState('ready');
      break;
    case 'forbidden':
      setSignOff(null);
      setState('forbidden');
      break;
    default:
      setState('error');
      break;
  }
}

export function SignOffStatus({ signOff }: { signOff: SignOffView }) {
  const label = stateLabel(signOff.stateCode);
  // « Étape k/n » visible dès la création, y compris en mono-étape (US-050, R-SGN-04).
  const step = stepIndicator(signOff.currentStep, signOff.depth);
  return (
    <div className="flex items-center gap-2">
      {/* Statut doublé libellé + point (jamais couleur seule) ; nom EN en title (DEC-0021). */}
      <StatusBadge tone={TONE[label.tone]} en={label.en}>{label.fr}</StatusBadge>
      {step && <StatusBadge tone="neutral">{step}</StatusBadge>}
    </div>
  );
}

export function ReadyState({
  signOff,
  onDecided,
  onReload,
}: {
  signOff: SignOffView;
  onDecided: (s: SignOffView) => void;
  onReload: () => void;
}) {
  // IM3 — Accusé « Décision enregistrée » (verdict + version). Porté ICI (et non dans DecisionBlock, qui
  // est démonté dès que la décision fait basculer canDecideCurrentStep) pour rester VISIBLE après coup.
  const [ack, setAck] = useState<{ verdict: VerdictCode; version: string } | null>(null);
  return (
    <div>
      <VersionMeta signOff={signOff} />
      {ack ? (
        <div className="card mt-3" role="status" aria-live="polite">
          <p className="m-0 font-semibold text-ink"><span aria-hidden="true">✓ </span>Décision enregistrée</p>
          <p className="m-0 mt-1 text-ink-soft">
            {verdictLabel(ack.verdict).fr} — version {ack.version}. Cette décision est définitive et tracée dans l&apos;historique.
          </p>
        </div>
      ) : null}
      {/* R5 : bloc Décision rendu UNIQUEMENT pour l'approbateur habilité de l'étape courante. */}
      {signOff.canDecideCurrentStep ? (
        <DecisionBlock
          signOff={signOff}
          onDecided={(s, verdict) => {
            setAck({ verdict, version: signOff.version });
            onDecided(s);
          }}
          onReload={onReload}
        />
      ) : (
        <FollowUpState signOff={signOff} onNewSignOff={onDecided} />
      )}
    </div>
  );
}

function VersionMeta({ signOff }: { signOff: SignOffView }) {
  return (
    <div className="card">
      <p className="m-0 font-semibold text-ink" title="Frozen version">Version figée — {signOff.version}</p>
      <p className="m-0 mt-1 text-ink-soft">
        {signOff.targetKind} {signOff.targetId} — mission {signOff.missionId}
      </p>
    </div>
  );
}

/**
 * Suivi lecture seule pour le non-approbateur de l'étape (dont le pivot P03 demandeur). US-054 (R-AUDIT-06) :
 * après ChangesRequested/Rejected, plus de cul-de-sac — une bannière « Nouveau Sign-off requis pour la
 * nouvelle version » (+ motif reçu) est affichée, et le pivot habilité (serveur : `canRequestNewSignOff`)
 * peut RELANCER un nouveau Sign-off sur la version faisant foi. États dédiés : Chargement (relance en
 * cours), Vide (aucune nouvelle version soumise), Permission refusée.
 */
function FollowUpState({
  signOff,
  onNewSignOff,
}: {
  signOff: SignOffView;
  onNewSignOff: (s: SignOffView) => void;
}) {
  const label = stateLabel(signOff.stateCode);
  const lastChange = [...signOff.decisions].reverse().find((d) => d.verdictCode !== 'Approve');
  const newSignOffRequired = signOff.stateCode === 'ChangesRequested' || signOff.stateCode === 'Rejected';

  const [busy, setBusy] = useState(false);
  const [empty, setEmpty] = useState<string | null>(null); // « aucune nouvelle version encore soumise »
  const [denied, setDenied] = useState(false);
  const [failed, setFailed] = useState(false);

  const relaunch = useCallback(async () => {
    setEmpty(null);
    setDenied(false);
    setFailed(false);
    setBusy(true);
    const result = await requestNewSignOff(signOff.signOffId);
    setBusy(false);
    switch (result.kind) {
      case 'ok':
        // Le nouveau Sign-off (Requested sur la nouvelle version) remplace la vue courante — plus de cul-de-sac.
        onNewSignOff(result.signOff);
        break;
      case 'conflict':
        // 409 : la version courante est toujours celle qui a été renvoyée → aucune nouvelle version soumise.
        setEmpty(result.message);
        break;
      case 'forbidden':
        setDenied(true);
        break;
      default:
        setFailed(true);
    }
  }, [signOff.signOffId, onNewSignOff]);

  if (!newSignOffRequired) {
    return (
      <div className="card mt-3" role="status">
        <p className="m-0 font-semibold text-ink">Suivi — {label.fr}</p>
      </div>
    );
  }

  return (
    <div className="card mt-3" role="status" aria-live="polite">
      {/* Bannière US-054 : la version renvoyée/rejetée exige un NOUVEAU Sign-off (R-SGN-03). */}
      <p className="m-0 font-semibold text-ink">
        <span aria-hidden="true">↻ </span>Nouveau Sign-off requis pour la nouvelle version
      </p>
      <p className="m-0 mt-1 text-ink-soft">Suivi — {label.fr}. L&apos;approbation de cette version ne vaut pas pour une version corrigée.</p>
      {lastChange?.comment && (
        <p className="m-0 mt-1 text-ink-soft">Motif reçu : {lastChange.comment}</p>
      )}

      {/* Action de relance : uniquement pour le pivot habilité (serveur). Masquée (non grisée) sinon (R5). */}
      {signOff.canRequestNewSignOff && (
        <div className="mt-3">
          <button type="button" className="btn primary" disabled={busy} onClick={() => void relaunch()}>
            {busy ? 'Relance en cours…' : 'Demander un nouveau Sign-off'}
          </button>
        </div>
      )}

      {empty && (
        <div className="empty mt-3" role="status" style={{ padding: '14px 16px' }}>
          <h4 className="m-0">Aucune nouvelle version encore soumise</h4>
          <p className="m-0 mt-1 text-ink-soft">{empty} Soumettez d&apos;abord la version corrigée depuis l&apos;espace de production.</p>
        </div>
      )}
      {denied && (
        <div className="mt-3" role="alert">
          <p className="m-0 text-ink-soft">Vous n&apos;êtes pas habilité à relancer ce Sign-off.</p>
        </div>
      )}
      {failed && (
        <div className="errorstate !py-4 !text-left mt-3" role="alert" style={{ padding: '12px 16px' }}>
          <h4 className="!mb-1">Échec de la relance</h4>
          <p className="!mb-0">Aucun nouveau Sign-off n&apos;a été créé. Vous pouvez réessayer.</p>
        </div>
      )}
    </div>
  );
}

function DecisionBlock({
  signOff,
  onDecided,
  onReload,
}: {
  signOff: SignOffView;
  onDecided: (s: SignOffView, verdict: VerdictCode) => void;
  onReload: () => void;
}) {
  const [comment, setComment] = useState('');
  const [pending, setPending] = useState<VerdictCode | null>(null);
  const [reasonError, setReasonError] = useState<string | null>(null);
  const [conflict, setConflict] = useState<string | null>(null);
  const [failed, setFailed] = useState(false);
  // Dernier verdict effectivement tenté : sert au bouton « Réessayer » pour resoumettre CE verdict
  // (jamais un fallback silencieux vers 'Approve', qui changerait la décision de l'approbateur).
  const [lastAttempt, setLastAttempt] = useState<VerdictCode | null>(null);
  // IM3 — Étape de CONFIRMATION pour les verdicts irréversibles (Approuver / Rejeter). Tant qu'un verdict
  // est en attente de confirmation, l'exécution N'A PAS lieu (patron inline Confirmer/Annuler de DraftZone).
  const [confirming, setConfirming] = useState<VerdictCode | null>(null);

  const decide = useCallback(
    async (verdict: VerdictCode) => {
      setReasonError(null);
      setConflict(null);
      setFailed(false);
      setLastAttempt(verdict);

      // Motif obligatoire côté client pour renvoi/rejet (le serveur revalide — bloquant).
      const requiresReason = verdict === 'RequestChanges' || verdict === 'Reject';
      if (requiresReason && comment.trim().length === 0) {
        setReasonError('Indiquez le motif du renvoi pour correction / A reason is required');
        return;
      }

      // Décision confirmée : on referme l'étape de confirmation avant d'émettre.
      setConfirming(null);

      const input: DecisionInput = {
        signOffId: signOff.signOffId,
        verdict,
        comment: comment.trim() || undefined,
        expectedVersion: signOff.version,
      };

      setPending(verdict);
      const result = await submitDecision(input);
      setPending(null);

      switch (result.kind) {
        case 'ok':
          onDecided(result.signOff, verdict);
          break;
        case 'conflict':
          // Version obsolète / motif manquant : message dédié, aucune décision partielle (atomicité).
          setConflict(result.message);
          onReload();
          break;
        default:
          setFailed(true);
          break;
      }
    },
    [comment, signOff, onDecided, onReload],
  );

  return (
    <div className="mt-3 flex flex-col gap-3">
      <Field
        label="Motif (obligatoire pour un renvoi ou un rejet)"
        required
        error={reasonError ?? undefined}
      >
        {({ controlId, describedBy }) => (
          <Textarea
            id={controlId}
            aria-describedby={describedBy}
            aria-required="true"
            value={comment}
            onChange={(e) => setComment(e.target.value)}
            placeholder="Précisez le motif…"
          />
        )}
      </Field>

      {/* IM3 — Conséquence explicite : Approuver/Rejeter clôturent le sign-off et sont définitifs. */}
      <p className="m-0 text-[13px] text-ink-soft" role="note">
        <span aria-hidden="true">⚠ </span>
        Approuver rend cette version faisant foi et clôt le sign-off ; rejeter le clôt sur un refus. Ces
        deux décisions sont <b>définitives et non réversibles</b>. « Demander des changements » renvoie la
        version pour correction.
      </p>

      {confirming ? (
        // IM3 — Étape de confirmation inline (patron DraftZone) pour Approuver / Rejeter.
        <div
          role="group"
          aria-label="Confirmer la décision"
          className="errorstate !text-left"
          style={{ padding: '12px 16px', border: '1px solid var(--stroke)', borderRadius: 'var(--radius-m)' }}
        >
          <p className="m-0 font-semibold text-ink">{CONSEQUENCE[confirming]}</p>
          <p className="m-0 mt-1 text-ink-soft">
            Confirmer « {verdictLabel(confirming).fr} » sur la version {signOff.version} ? Cette action ne peut pas être annulée.
          </p>
          <div className="mt-2 flex flex-wrap gap-2">
            <button
              type="button"
              className={confirming === 'Reject' ? 'btn danger' : 'btn primary'}
              disabled={pending !== null}
              onClick={() => void decide(confirming)}
            >
              {pending !== null ? 'Envoi…' : `Confirmer — ${verdictLabel(confirming).fr}`}
            </button>
            <button type="button" className="btn ghost" disabled={pending !== null} onClick={() => setConfirming(null)}>
              Annuler
            </button>
          </div>
        </div>
      ) : (
        <div className="flex flex-wrap gap-2">
          {/* Approuver / Rejeter passent par la confirmation (setConfirming) ; « Demander des
              changements » garde son flux direct (il porte déjà un motif — IM3). */}
          <DecisionButton verdict="Approve" primary pending={pending} onClick={(v) => setConfirming(v)} />
          <DecisionButton verdict="RequestChanges" pending={pending} onClick={decide} />
          <DecisionButton verdict="Reject" pending={pending} onClick={(v) => setConfirming(v)} />
        </div>
      )}

      {conflict && (
        <div role="alert" className="errorstate !py-4 !text-left" style={{ padding: '12px 16px' }}>
          <h4 className="!mb-1">Cette version n&apos;est plus la version soumise</h4>
          <p className="!mb-0">{conflict}</p>
        </div>
      )}
      {failed && (
        <div role="alert" className="errorstate !py-4 !text-left" style={{ padding: '12px 16px' }}>
          <h4 className="!mb-1">Échec de l&apos;enregistrement de la décision</h4>
          <p className="!mb-3">Aucune décision n&apos;a été enregistrée. Vous pouvez réessayer.</p>
          <button
            type="button"
            className="btn primary"
            disabled={lastAttempt === null}
            onClick={() => {
              if (lastAttempt !== null) void decide(lastAttempt);
            }}
          >
            Réessayer
          </button>
        </div>
      )}
    </div>
  );
}

function DecisionButton({
  verdict,
  pending,
  primary,
  onClick,
}: {
  verdict: VerdictCode;
  pending: VerdictCode | null;
  primary?: boolean;
  onClick: (v: VerdictCode) => void;
}) {
  const label = verdictLabel(verdict);
  const isPending = pending === verdict;
  return (
    <button
      type="button"
      className={primary ? 'btn primary' : 'btn'}
      disabled={pending !== null}
      title={label.en}
      aria-label={`${label.fr} (${label.en})`}
      onClick={() => onClick(verdict)}
    >
      {isPending ? 'Envoi…' : label.fr}
    </button>
  );
}

/** Formate un horodatage ISO serveur en libellé lisible (aucune décision de fuseau côté métier). */
function formatDecidedAt(iso: string): string {
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleString('fr-FR');
}

// Historique append-only, LECTURE SEULE (R-SGN-02 / R-AUD-01). Rendu depuis les ApprovalDecision immuables.
function DecisionHistory({ decisions }: { decisions: ApprovalDecisionView[] }) {
  return (
    <section aria-labelledby="signoff-history-title" className="mt-6">
      <div className="card">
        <h2 id="signoff-history-title" className="m-0 text-[15px] font-semibold text-ink" title="Approval audit trail (append-only)">
          Historique des décisions
        </h2>
        {decisions.length === 0 ? (
          <p className="mt-2 text-ink-soft" role="status" title="No decision yet">Aucune décision enregistrée</p>
        ) : (
          <ul className="dl mt-2" aria-label="Décisions d'approbation (lecture seule, append-only)">
            {decisions.map((d, i) => {
              const v = verdictLabel(d.verdictCode);
              return (
                <li key={`${d.decidedAt}-${i}`}>
                  <div className="who">
                    <div className="t">{v.fr} — version {d.targetVersion}</div>
                    <div className="s">
                      {d.approverRole} · {d.approverId} · {formatDecidedAt(d.decidedAt)}
                      {d.comment ? ` · ${d.comment}` : ''}
                    </div>
                  </div>
                  <StatusBadge tone={TONE[v.tone]} en={v.en}>{v.fr}</StatusBadge>
                </li>
              );
            })}
          </ul>
        )}
      </div>
    </section>
  );
}
