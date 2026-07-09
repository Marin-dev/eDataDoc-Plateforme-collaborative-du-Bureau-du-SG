// BC-01 · US-012 (décision) + US-023 (réunions) — Écran « Décision d'engagement & réunions ».
//
// REFONTE UI (ADR-024, lane BC-01/BC-02) : reconstruit sur la FONDATION reskinnée (ConfidentialityBanner,
// StatusBadge, ErrorState, PermissionDeniedState, Skeleton, Field/Input/Textarea) + le vocabulaire de
// classes sémantiques de src/index.css (.card .btn .btn.danger .btn.ghost .badge .dl .who .date .empty
// .denied .errorstate .sectionhead .crumb .pagehead-row .actions .hint) + utilitaires Tailwind là où la
// maquette diverge. Plus AUCUN @fluentui/react-components. Cible visuelle :
// livrables/02-ui/prototypes/invitation-decision-engagement.html.
//
// La LOGIQUE et le CÂBLAGE sont conservés : détail chargé contre le back réel via engagementApi
// (get / decide / addMeeting / updateMeeting / removeMeeting). Machine à états EngagementDecision
// (Pending -> Approved/Declined). Couverture d'états (R2, zéro cul-de-sac) : Chargement (skeleton) /
// Vide+Permission (404 neutre, aucune fuite — R-ENG-03) / Succès / Erreur (reprise) / Accès refusé.
//
// Règles métier & confidentialité (R5) :
//  - décision réservée au décideur habilité (P02) : les actions ne sont PAS rendues pour un autre rôle ;
//  - CTA « Créer la mission » rendu UNIQUEMENT si la décision = Approved (garde R-ENG-04) ;
//  - gestion des réunions réservée à P03/P05 (garde serveur en plus) ;
//  - motif OBLIGATOIRE pour Refuser (US-012), validé aussi côté serveur.
// A11y (R3) : StatusBadge doublé du libellé (jamais la couleur seule), régions live, focus, aria-labels
// FR + terme canonique EN. Convention UI : « Mission » exposé, « Engagement » en tooltip/aria-label.

import { useCallback, useEffect, useState } from 'react';
import {
  ConfidentialityBanner,
  ErrorState,
  Field,
  Input,
  PermissionDeniedState,
  Skeleton,
  StatusBadge,
  Textarea,
  type ConfidentialityLevel,
  type StatusTone,
} from '../../src/foundation';
import type { EngagementApi, EngagementDetail } from './engagementApi';
import {
  confidentialityLabel,
  decisionStatusLabel,
  engagementTypeLabel,
  planningEntityLabels,
} from './planningLabels';

export interface EngagementWorkspaceProps {
  api: EngagementApi;
  engagementId: string;
  /** Rôle habilité à décider (SGM P02). Faux => actions de décision non rendues (R5). */
  canDecide: boolean;
  /** Rôle habilité à gérer les réunions (P03/P05). Faux => actions réunions non rendues (R5). */
  canManageMeetings: boolean;
  /** Enchaînement post-approbation (garde R-ENG-04) — création de la mission. */
  onCreateMission?: (engagementId: string) => void;
  /**
   * B.3 — ouvrir l'espace de la mission DÉJÀ provisionnée pour cet engagement. Quand le détail porte un
   * `missionId` (mission existante lisible), l'écran propose CECI au lieu de « Créer une mission » : plus
   * de création d'une 2e mission.
   */
  onOpenMission?: (missionId: string) => void;
  onExit?: () => void;
}

type LoadState = 'loading' | 'ready' | 'notfound' | 'unavailable' | 'error';

/** Ton du design-system (info/success/neutral) → ton du StatusBadge fondation. */
const STATUS_TONE: Record<'info' | 'success' | 'neutral', StatusTone> = {
  info: 'info',
  success: 'success',
  neutral: 'neutral',
};

/** Niveau de confidentialité design-system → niveau du bandeau fondation. */
const CONF_LEVEL: Record<'none' | 'confidential' | 'highly', ConfidentialityLevel> = {
  none: 'public',
  confidential: 'confidential',
  highly: 'highly',
};

/** Formate un ISO en date + heure locales lisibles (affichage seulement). */
function fmt(iso: string): string {
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleString('fr-FR', { dateStyle: 'medium', timeStyle: 'short' });
}
function fmtDay(iso: string): string {
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleDateString('fr-FR', { dateStyle: 'medium' });
}
/** ISO -> valeur d'un input datetime-local (yyyy-MM-ddThh:mm), en heure locale. */
function toLocalInput(iso: string): string {
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return '';
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

const IconCheck = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M20 6L9 17l-5-5" /></svg>
);
const IconCross = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M18 6 6 18M6 6l12 12" /></svg>
);
const IconPlus = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M12 5v14M5 12h14" /></svg>
);
const IconMission = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M14 3v4a1 1 0 0 0 1 1h4M5 3h9l5 5v11a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2zM12 11v6M9 14h6" /></svg>
);

export function EngagementWorkspace({
  api,
  engagementId,
  canDecide,
  canManageMeetings,
  onCreateMission,
  onOpenMission,
  onExit,
}: EngagementWorkspaceProps) {
  const [loadState, setLoadState] = useState<LoadState>('loading');
  const [detail, setDetail] = useState<EngagementDetail | null>(null);

  const load = useCallback(
    async (signal?: AbortSignal) => {
      setLoadState('loading');
      const res = await api.get(engagementId, signal);
      if (signal?.aborted) return;
      switch (res.kind) {
        case 'ok':
          setDetail(res.value);
          setLoadState('ready');
          return;
        case 'notfound':
        case 'forbidden':
          // Non-divulgation R-ENG-03 : 404/403 traités identiquement — aucune fuite d'existence.
          setLoadState('notfound');
          return;
        case 'unavailable':
          setLoadState('unavailable');
          return;
        default:
          setLoadState('error');
      }
    },
    [api, engagementId],
  );

  useEffect(() => {
    const ctrl = new AbortController();
    void load(ctrl.signal);
    return () => ctrl.abort();
  }, [load]);

  // --- Chargement (skeleton, jamais un cadre blanc — R2) ---
  if (loadState === 'loading') {
    return (
      <section aria-labelledby="eng-title" aria-busy="true" lang="fr">
        <div className="crumb"><a href="#/invitations">Invitations &amp; décisions</a> › Détail de l'engagement</div>
        <h1 id="eng-title" className="m-0 text-[26px] font-semibold text-brand">Décision d'engagement</h1>
        <div className="mt-4 grid gap-5 md:grid-cols-[1.6fr_1fr]">
          <Skeleton lines={4} label="Chargement de la mission…" />
          <Skeleton lines={3} />
        </div>
      </section>
    );
  }

  // --- Vide / Permission refusée (neutre, sans fuite — R-ENG-03) ---
  if (loadState === 'notfound') {
    return (
      <section aria-labelledby="eng-title" lang="fr">
        <div className="crumb"><a href="#/invitations">Invitations &amp; décisions</a> › Détail de l'engagement</div>
        <h1 id="eng-title" className="m-0 mb-4 text-[26px] font-semibold text-brand">Invitations &amp; décisions</h1>
        <div className="card">
          <PermissionDeniedState
            title="Aucune invitation à décider"
            description="Cette mission n'est pas disponible ou n'existe pas dans votre périmètre. Consultez le calendrier."
            action={{ label: 'Voir le calendrier', onClick: () => onExit?.() }}
          />
        </div>
      </section>
    );
  }

  // --- Erreur / indisponible (reprise — R2) ---
  if (loadState === 'unavailable' || loadState === 'error' || !detail) {
    return (
      <section aria-labelledby="eng-title" lang="fr">
        <div className="crumb"><a href="#/invitations">Invitations &amp; décisions</a> › Détail de l'engagement</div>
        <h1 id="eng-title" className="m-0 mb-4 text-[26px] font-semibold text-brand">Détail de l'engagement</h1>
        <div className="card">
          <ErrorState
            title={loadState === 'unavailable' ? 'Service momentanément indisponible' : "Impossible de charger l'engagement"}
            description="Aucune donnée saisie n'est perdue — vous pouvez réessayer pour afficher la mission."
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        </div>
      </section>
    );
  }

  return (
    <EngagementReady
      api={api}
      detail={detail}
      canDecide={canDecide}
      canManageMeetings={canManageMeetings}
      onCreateMission={onCreateMission}
      onOpenMission={onOpenMission}
      onExit={onExit}
      reload={load}
    />
  );
}

// ================================================================================================
//  Vue « détail chargé » : détail + décision (US-012) + réunions (US-023).
// ================================================================================================

interface ReadyProps extends Omit<EngagementWorkspaceProps, 'engagementId'> {
  detail: EngagementDetail;
  reload: (signal?: AbortSignal) => Promise<void>;
}

export function EngagementReady({ api, detail, canDecide, canManageMeetings, onCreateMission, onOpenMission, onExit, reload }: ReadyProps) {
  const status = decisionStatusLabel(detail.decision.status);
  const conf = confidentialityLabel(detail.confidentiality);
  const typ = engagementTypeLabel(detail.type);
  const isPending = detail.decision.status === 'Pending';
  const isApproved = detail.decision.status === 'Approved';

  return (
    <section aria-labelledby="eng-title" lang="fr">
      {/* Bandeau de confidentialité (violet C2 / rouge C3) — masqué si Interne (R5) */}
      <div className="-mx-7 mb-2">
        <ConfidentialityBanner level={CONF_LEVEL[conf.tone] ?? 'public'} en={conf.en} />
      </div>

      <div className="crumb"><a href="#/invitations">Invitations &amp; décisions</a> › Détail de l'engagement</div>

      {/* En-tête d'engagement */}
      <div className="pagehead-row border-b border-stroke pb-3">
        <div>
          <h1
            id="eng-title"
            className="m-0 text-[26px] font-semibold text-brand"
            title={planningEntityLabels.engagement.en}
            aria-label={`${detail.title} — ${planningEntityLabels.engagement.en}`}
          >
            {detail.title}
          </h1>
          <p className="mt-1 text-[13px] text-ink-soft">
            {detail.country} — {detail.location} · {fmtDay(detail.start)} → {fmtDay(detail.end)}
          </p>
        </div>
        <div className="actions">
          <StatusBadge
            tone={STATUS_TONE[status.tone] ?? 'neutral'}
            en={status.en}
          >
            <span aria-label={`État de la décision : ${status.fr} (${status.en})`}>{status.fr}</span>
          </StatusBadge>
          {conf.tone !== 'none' ? (
            <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>
              {conf.fr}
            </StatusBadge>
          ) : null}
        </div>
      </div>

      <div className="mt-5 grid gap-5 md:grid-cols-[1.6fr_1fr]">
        {/* Colonne principale : détail + décision */}
        <div className="flex flex-col gap-5">
          <div className="card">
            <h3 title="Invitation detail">Détail de l'invitation</h3>
            <dl className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <div>
                <dt className="text-[11px] font-semibold text-ink-soft">Type</dt>
                <dd className="mt-1 font-semibold text-ink" aria-label={`${typ.fr} (${typ.en})`}>{typ.fr}</dd>
              </div>
              <div>
                <dt className="text-[11px] font-semibold text-ink-soft">Pays / Lieu</dt>
                <dd className="mt-1 font-semibold text-ink">{detail.country} — {detail.location}</dd>
              </div>
              <div>
                <dt className="text-[11px] font-semibold text-ink-soft">Dates</dt>
                <dd className="mt-1 font-semibold text-ink">{fmtDay(detail.start)} → {fmtDay(detail.end)}</dd>
              </div>
            </dl>
          </div>

          <DecisionBlock
            api={api}
            detail={detail}
            canDecide={canDecide}
            isPending={isPending}
            isApproved={isApproved}
            onCreateMission={onCreateMission}
            onOpenMission={onOpenMission}
            reload={reload}
          />
        </div>

        {/* Rail latéral : réunions */}
        <div className="flex flex-col gap-5">
          <MeetingsSection api={api} detail={detail} canManage={canManageMeetings} reload={reload} />
        </div>
      </div>

      {onExit ? (
        <div className="mt-6">
          <button type="button" className="btn ghost" onClick={onExit}>Retour au calendrier</button>
        </div>
      ) : null}
    </section>
  );
}

// --- Bloc décision (US-012) --------------------------------------------------------------------

interface DecisionBlockProps {
  api: EngagementApi;
  detail: EngagementDetail;
  canDecide: boolean;
  isPending: boolean;
  isApproved: boolean;
  onCreateMission?: (engagementId: string) => void;
  onOpenMission?: (missionId: string) => void;
  reload: (signal?: AbortSignal) => Promise<void>;
}

function DecisionBlock({ api, detail, canDecide, isPending, isApproved, onCreateMission, onOpenMission, reload }: DecisionBlockProps) {
  const [rationale, setRationale] = useState('');
  const [busy, setBusy] = useState(false);
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [opError, setOpError] = useState<'error' | 'unavailable' | 'forbidden' | null>(null);

  const decide = async (action: 'Approve' | 'Decline') => {
    setFieldError(null);
    setOpError(null);
    // US-012 : motif OBLIGATOIRE pour Refuser (validé aussi côté serveur).
    if (action === 'Decline' && rationale.trim().length === 0) {
      setFieldError('Un motif est obligatoire pour refuser un engagement.');
      return;
    }
    setBusy(true);
    const res = await api.decide({ engagementId: detail.engagementId, action, rationale: rationale.trim() || undefined });
    setBusy(false);
    switch (res.kind) {
      case 'ok':
        await reload();
        return;
      case 'invalid':
        setFieldError(res.message);
        return;
      case 'forbidden':
        setOpError('forbidden');
        return;
      case 'unavailable':
        setOpError('unavailable');
        return;
      default:
        setOpError('error');
    }
  };

  // --- Décision déjà prise : reçu + timeline de traçabilité + éventuel CTA « Créer la mission » ---
  if (!isPending) {
    return (
      <div className="card">
        <h3 title="Engagement decision">Décision d'engagement</h3>
        <div role="status" aria-live="polite">
          <div className={isApproved ? 'errorstate !border-0 !py-0 !text-left !text-inherit' : '!text-left'}>
            <StatusBadge tone={isApproved ? 'success' : 'neutral'} en={isApproved ? 'Approved' : 'Declined'}>
              {isApproved ? 'Mission engagée' : 'Engagement refusé'}
            </StatusBadge>
            <p className="mt-2 text-[13px] text-ink-soft">
              {detail.decision.decidedByProfileId
                ? `Décidé par ${detail.decision.decidedByProfileId}${detail.decision.decidedAtUtc ? ` le ${fmt(detail.decision.decidedAtUtc)}` : ''}.`
                : 'Décision enregistrée et tracée.'}
              {detail.decision.rationale ? ` Motif : ${detail.decision.rationale}` : ''}
            </p>
          </div>
        </div>

        {/* US-012 (R-AUDIT-09) : timeline de traçabilité de la décision AU POINT DE DÉCISION (qui/quand/motif). */}
        <DecisionTrail detail={detail} />

        {/* CTA post-approbation (garde R-ENG-04) — rendu UNIQUEMENT si Approved. B.3 : si une mission existe
            DÉJÀ pour cet engagement (missionId lisible), on OUVRE l'espace mission existant (aucune 2e
            mission possible) ; sinon on propose la création. Priorité à l'ouverture (source de vérité unique). */}
        {isApproved && detail.missionId && onOpenMission ? (
          <div className="mt-4 flex flex-wrap items-center gap-3 border-t border-stroke pt-4">
            <span className="mr-auto text-[13px] text-ink-soft">Une mission est déjà rattachée à cet engagement.</span>
            <button
              type="button"
              className="btn primary"
              onClick={() => onOpenMission(detail.missionId!)}
              aria-label={`Ouvrir l'espace de la mission ${detail.missionId}`}
            >
              {IconMission}Ouvrir l'espace mission
            </button>
          </div>
        ) : isApproved && !detail.missionId && onCreateMission ? (
          <div className="mt-4 flex flex-wrap items-center gap-3 border-t border-stroke pt-4">
            <span className="mr-auto text-[13px] text-ink-soft">Engagement approuvé. Vous pouvez créer la mission officielle.</span>
            <button type="button" className="btn primary" onClick={() => onCreateMission(detail.engagementId)}>
              {IconMission}Créer la mission
            </button>
          </div>
        ) : null}
      </div>
    );
  }

  // --- Décision en attente + rôle non décideur : actions NON rendues (R5) ---
  if (!canDecide) {
    return (
      <div className="card">
        <h3 title="Engagement decision">Décision d'engagement</h3>
        <div className="denied" role="status">
          <span className="ill" aria-hidden="true">⦸</span>
          <h4>Décision réservée au décideur habilité</h4>
          <p>La décision d'engagement (Approuver / Décliner) est réservée au Bureau du SG (SGM, P02). Votre profil permet la consultation, pas la décision.</p>
        </div>
      </div>
    );
  }

  // --- Décision en attente + décideur habilité (P02) : formulaire de décision ---
  return (
    <div className="card">
      <h3 title="Engagement decision">Décision d'engagement</h3>

      {/* US-012 (R-AUDIT-09) : trace au point de décision — l'invitation est enregistrée, en attente. */}
      <DecisionTrail detail={detail} />

      <Field
        label="Motif de décision"
        hint="Obligatoire pour décliner ; recommandé pour approuver. Enregistré nominativement au journal d'audit (BC-10, immuable)."
        error={fieldError ?? undefined}
      >
        {({ controlId, describedBy }) => (
          <Textarea
            id={controlId}
            aria-describedby={describedBy}
            value={rationale}
            disabled={busy}
            onChange={(e) => setRationale(e.target.value)}
            aria-label="Motif de décision (canonical: Decision rationale)"
            rows={4}
          />
        )}
      </Field>

      <div role="status" aria-live="polite" aria-busy={busy}>
        {busy ? <p className="mt-2 text-[13px] text-ink-soft">Enregistrement de la décision…</p> : null}
      </div>

      {opError ? (
        <div role="alert" className="mt-3">
          <div className="errorstate !py-4 !text-left">
            <h4 className="!mb-1">
              {opError === 'forbidden'
                ? 'Décision refusée'
                : opError === 'unavailable'
                  ? 'Service momentanément indisponible'
                  : "L'enregistrement a échoué"}
            </h4>
            <p className="!mb-0">
              {opError === 'forbidden'
                ? "Vous n'êtes pas autorisé à décider de cet engagement. L'état n'a pas changé."
                : "L'état de la mission n'a pas changé. Réessayez."}
            </p>
          </div>
        </div>
      ) : null}

      <div className="mt-4 flex flex-wrap gap-3">
        <button
          type="button"
          className="btn primary flex-1 justify-center min-w-[180px]"
          disabled={busy}
          onClick={() => void decide('Approve')}
          aria-label="Approuver (canonical: Approve)"
        >
          {IconCheck}Approuver l'engagement
        </button>
        <button
          type="button"
          className="btn danger flex-1 justify-center min-w-[180px]"
          disabled={busy}
          onClick={() => void decide('Decline')}
          aria-label="Décliner (canonical: Decline)"
        >
          {IconCross}Refuser l'engagement
        </button>
      </div>
    </div>
  );
}

// --- Timeline de traçabilité de la décision (US-012, R-AUDIT-09) --------------------------------
//
// Trace EN LECTURE SEULE, append-only, AU POINT DE DÉCISION (qui / quand / motif). Elle est alimentée
// par la PROJECTION de l'Engagement lui-même (VO EngagementDecision immuable — R-ENG « une décision est
// immuable »), déjà renvoyée par GET /engagements/{id}. Ce n'est PAS le journal d'audit BC-10 : conforme
// à ADR-021 (source de vérité unique = écran /audit), on ne DUPLIQUE pas le journal — on présente le
// registre de décision de l'engagement, là où la décision se prend. Aucune affordance d'édition (R-AUD-01).
function DecisionTrail({ detail }: { detail: EngagementDetail }) {
  const d = detail.decision;
  const decided = d.status !== 'Pending';
  const approved = d.status === 'Approved';

  return (
    <div className="mt-4 border-t border-stroke pt-4">
      <h4 className="mb-2 mt-0 text-[13px] font-semibold text-ink" title="Decision trail (read-only)">
        Historique de la décision
      </h4>
      <ol className="dl" aria-label="Historique de la décision (lecture seule)">
        {/* Étape 1 — enregistrement de l'invitation (l'engagement existe = il a été enregistré). */}
        <li>
          <div className="who">
            <div className="t">Invitation enregistrée</div>
            <div className="s">
              En attente de décision du Bureau du SG (SGM, P02).
            </div>
          </div>
          <StatusBadge tone="info" en="Registered">Enregistrée</StatusBadge>
        </li>

        {/* Étape 2 — décision (qui / quand / motif), immuable une fois prise. */}
        {decided ? (
          <li>
            <div className="who">
              <div className="t">{approved ? 'Engagement approuvé' : 'Engagement décliné'}</div>
              <div className="s">
                {d.decidedByProfileId ? `Par ${d.decidedByProfileId}` : 'Décideur habilité'}
                {d.decidedAtUtc ? ` · le ${fmt(d.decidedAtUtc)}` : ''}
                {d.rationale ? ` · motif : ${d.rationale}` : ''}
              </div>
            </div>
            <StatusBadge tone={approved ? 'success' : 'neutral'} en={approved ? 'Approved' : 'Declined'}>
              {approved ? 'Approuvée' : 'Refusée'}
            </StatusBadge>
          </li>
        ) : (
          <li>
            <div className="who">
              <div className="t">Décision en attente</div>
              <div className="s">Aucune décision n'a encore été tracée pour cet engagement.</div>
            </div>
            <StatusBadge tone="info" en="Pending">À décider</StatusBadge>
          </li>
        )}
      </ol>
      <p className="mt-2 text-[11px] text-ink-soft">
        Lecture seule — la décision est immuable et tracée nominativement au journal d'audit (BC-10).
      </p>
    </div>
  );
}

// --- Section réunions (US-023) -----------------------------------------------------------------

interface MeetingsSectionProps {
  api: EngagementApi;
  detail: EngagementDetail;
  canManage: boolean;
  reload: (signal?: AbortSignal) => Promise<void>;
}

function MeetingsSection({ api, detail, canManage, reload }: MeetingsSectionProps) {
  const meetings = detail.meetings;
  const [editingId, setEditingId] = useState<string | null>(null);
  const [showAdd, setShowAdd] = useState(false);

  return (
    <div className="card">
      <div className="sectionhead">
        <h2 title={planningEntityLabels.meeting.en}>
          Réunions
        </h2>
        {canManage && !showAdd ? (
          <button type="button" className="btn ghost" onClick={() => setShowAdd(true)}>{IconPlus}Ajouter</button>
        ) : null}
      </div>

      {meetings.length === 0 && !showAdd ? (
        <div className="empty" role="status">
          <span className="ill" aria-hidden="true">▤</span>
          <h4>Aucune réunion planifiée</h4>
          <p>Cette mission ne comporte pas encore de réunion (Meeting). Rattachez les séances liées à cet engagement.</p>
          {canManage ? (
            <button type="button" className="btn primary" onClick={() => setShowAdd(true)}>Ajouter une réunion</button>
          ) : null}
        </div>
      ) : null}

      {meetings.length > 0 ? (
        <ul className="dl">
          {meetings.map((m) =>
            editingId === m.meetingId ? (
              <li key={m.meetingId} className="!block">
                <MeetingForm
                  api={api}
                  engagementId={detail.engagementId}
                  meeting={m}
                  onDone={async () => {
                    setEditingId(null);
                    await reload();
                  }}
                  onCancel={() => setEditingId(null)}
                />
              </li>
            ) : (
              <li key={m.meetingId}>
                <div className="who">
                  <div className="t">{m.title}</div>
                  <div className="s">{fmt(m.start)} → {fmt(m.end)}</div>
                </div>
                {canManage ? (
                  <span className="flex gap-1">
                    <button
                      type="button"
                      className="btn ghost iconbtn"
                      onClick={() => setEditingId(m.meetingId)}
                      aria-label={`Modifier la réunion ${m.title}`}
                    >
                      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M12 20h9M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4z" /></svg>
                    </button>
                    <DeleteMeetingButton api={api} engagementId={detail.engagementId} meetingId={m.meetingId} title={m.title} reload={reload} />
                  </span>
                ) : null}
              </li>
            ),
          )}
        </ul>
      ) : null}

      {canManage && showAdd ? (
        <div className="mt-3">
          <MeetingForm
            api={api}
            engagementId={detail.engagementId}
            onDone={async () => {
              setShowAdd(false);
              await reload();
            }}
            onCancel={() => setShowAdd(false)}
          />
        </div>
      ) : null}

      <p className="hint mt-3">Gérées par P03 / P05.</p>
    </div>
  );
}

interface MeetingFormProps {
  api: EngagementApi;
  engagementId: string;
  meeting?: { meetingId: string; title: string; start: string; end: string };
  onDone: () => void | Promise<void>;
  onCancel: () => void;
}

function MeetingForm({ api, engagementId, meeting, onDone, onCancel }: MeetingFormProps) {
  const [title, setTitle] = useState(meeting?.title ?? '');
  const [start, setStart] = useState(meeting ? toLocalInput(meeting.start) : '');
  const [end, setEnd] = useState(meeting ? toLocalInput(meeting.end) : '');
  const [busy, setBusy] = useState(false);
  const [fieldError, setFieldError] = useState<{ field: string; message: string } | null>(null);
  const [opError, setOpError] = useState<'error' | 'unavailable' | 'forbidden' | null>(null);
  const isEdit = Boolean(meeting);

  const err = (f: string) => (fieldError?.field === f ? fieldError.message : undefined);

  const submit = async () => {
    setFieldError(null);
    setOpError(null);
    if (title.trim().length === 0) {
      setFieldError({ field: 'title', message: "Renseignez l'intitulé de la réunion." });
      return;
    }
    if (start.length === 0 || end.length === 0) {
      setFieldError({ field: 'slot', message: 'Renseignez le créneau (début et fin).' });
      return;
    }
    if (end < start) {
      setFieldError({ field: 'slot', message: 'La fin doit être postérieure au début.' });
      return;
    }
    const input = {
      engagementId,
      meetingId: meeting?.meetingId,
      title: title.trim(),
      start: new Date(start).toISOString(),
      end: new Date(end).toISOString(),
    };
    setBusy(true);
    const res = isEdit ? await api.updateMeeting(input) : await api.addMeeting(input);
    setBusy(false);
    switch (res.kind) {
      case 'ok':
        await onDone();
        return;
      case 'invalid':
        setFieldError({ field: res.field === 'meetingTitle' ? 'title' : 'slot', message: res.message });
        return;
      case 'forbidden':
        setOpError('forbidden');
        return;
      case 'unavailable':
        setOpError('unavailable');
        return;
      default:
        setOpError('error');
    }
  };

  return (
    <form
      onSubmit={(e) => {
        e.preventDefault();
        void submit();
      }}
      className="flex flex-col gap-2.5 rounded-m border border-stroke p-3"
      aria-label={isEdit ? 'Modifier une réunion' : 'Ajouter une réunion'}
    >
      <Field label="Intitulé" required error={err('title')}>
        {({ controlId, describedBy }) => (
          <Input
            id={controlId}
            aria-describedby={describedBy}
            value={title}
            disabled={busy}
            onChange={(e) => setTitle(e.target.value)}
            aria-label="Intitulé de la réunion (canonical: Meeting title)"
            aria-required="true"
          />
        )}
      </Field>
      <div className="flex flex-wrap gap-3">
        <div className="min-w-[180px] flex-1">
          <Field label="Début" required error={err('slot') ? ' ' : undefined}>
            {({ controlId }) => (
              <Input
                id={controlId}
                type="datetime-local"
                value={start}
                disabled={busy}
                onChange={(e) => setStart(e.target.value)}
                aria-label="Début du créneau (canonical: Start)"
                aria-required="true"
              />
            )}
          </Field>
        </div>
        <div className="min-w-[180px] flex-1">
          <Field label="Fin" required error={err('slot')}>
            {({ controlId, describedBy }) => (
              <Input
                id={controlId}
                aria-describedby={describedBy}
                type="datetime-local"
                value={end}
                min={start || undefined}
                disabled={busy}
                onChange={(e) => setEnd(e.target.value)}
                aria-label="Fin du créneau (canonical: End)"
                aria-required="true"
              />
            )}
          </Field>
        </div>
      </div>

      <div role="status" aria-live="polite" aria-busy={busy}>
        {busy ? <p className="text-[13px] text-ink-soft">Enregistrement de la réunion…</p> : null}
      </div>

      {opError ? (
        <div role="alert">
          <div className="errorstate !py-4 !text-left">
            <h4 className="!mb-1">
              {opError === 'forbidden'
                ? 'Opération refusée'
                : opError === 'unavailable'
                  ? 'Service momentanément indisponible'
                  : "L'enregistrement a échoué"}
            </h4>
            <p className="!mb-0">
              {opError === 'forbidden'
                ? "Vous n'êtes pas autorisé à gérer les réunions de cette mission."
                : 'Votre saisie est conservée ; réessayez.'}
            </p>
          </div>
        </div>
      ) : null}

      <div className="flex gap-3">
        <button type="submit" className="btn primary" disabled={busy}>
          {isEdit ? 'Enregistrer' : 'Ajouter la réunion'}
        </button>
        <button type="button" className="btn" disabled={busy} onClick={onCancel}>Annuler</button>
      </div>
    </form>
  );
}

interface DeleteMeetingButtonProps {
  api: EngagementApi;
  engagementId: string;
  meetingId: string;
  title: string;
  reload: (signal?: AbortSignal) => Promise<void>;
}

function DeleteMeetingButton({ api, engagementId, meetingId, title, reload }: DeleteMeetingButtonProps) {
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);

  const remove = async () => {
    setBusy(true);
    setFailed(false);
    const res = await api.removeMeeting(engagementId, meetingId);
    setBusy(false);
    if (res.kind === 'ok') {
      await reload();
    } else {
      setFailed(true);
    }
  };

  return (
    <>
      <button
        type="button"
        className="btn ghost iconbtn"
        disabled={busy}
        onClick={() => void remove()}
        aria-label={`Supprimer la réunion ${title}`}
      >
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M3 6h18M8 6V4h8v2M6 6l1 14h10l1-14" /></svg>
      </button>
      {failed ? (
        <span role="alert" className="text-[12px] text-danger">
          <span aria-hidden="true">⚠ </span>Échec, réessayez.
        </span>
      ) : null}
    </>
  );
}
