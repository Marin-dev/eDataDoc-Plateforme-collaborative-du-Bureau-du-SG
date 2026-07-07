// BC-02 — Écran « Créer une mission » (Create Mission Workspace), US-020.
//
// REFONTE UI (ADR-024) : reskin en Tailwind + fondation eDataDoc — PLUS de @fluentui/react-components.
// L'écran assemble la FONDATION reskinnée (ConfidentialityBanner, StatusBadge, Skeleton, EmptyState,
// ErrorState, PermissionDeniedState) + les classes sémantiques d'index.css (`.card .btn .crumb .pagehead
// .sub .sectionhead .dl .who .empty .errorstate .denied`) + des utilitaires Tailwind là où la maquette
// diverge (blocs `.inherit` / `.actionbar` / `.meetlist` du prototype, portés en utilitaires — index.css
// n'est PAS modifié). Cible visuelle : livrables/02-ui/prototypes/creation-mission-workspace.html.
//
// Contrat d'écran (DEC-0102) CONSERVÉ : RÉCAP EN LECTURE. La mission naît TOUJOURS d'un Engagement
// APPROUVÉ ; l'écran ne RE-SAISIT rien — il REPREND automatiquement les données héritées de l'invitation
// approuvée (titre / type / dates / confidentialité / réunions) et les présente en lecture seule, avec un
// unique CTA « Créer la mission ». L'engagementId est transmis par l'écran de décision.
//
// Moment de vérité RUX1 : provisioning en < 30 s, un seul geste. Règle absolue (R-MIS-01) : PAS de mission
// sans engagement Approved — sans engagement approuvé, la création est empêchée et l'écran GUIDE vers les
// invitations (jamais de cul-de-sac). L'échec de création est RÉCUPÉRABLE et JAMAIS silencieux : le récap
// reste affiché, l'utilisateur peut réessayer. La garde R-ENG-04 est appliquée CÔTÉ SERVEUR : un 403 rend
// l'état « permission refusée / engagement non approuvé » sans fuite. États (R2) : chargement, récap
// (succès de lecture), non-approuvé, indisponible/erreur (reprise), permission refusée, offline.
// A11y (R3) : région live role="status", libellés FR + terme canonique EN en aria-label, jamais la couleur seule.

import { useCallback, useEffect, useState, type ReactNode } from 'react';
import {
  ConfidentialityBanner,
  EmptyState,
  ErrorState,
  PermissionDeniedState,
  Skeleton,
  StatusBadge,
  type ConfidentialityLevel,
} from '../../src/foundation';
import type { MissionApi } from './missionApi';
import type { EngagementApi, EngagementDetail } from '../planning/engagementApi';
import { confidentialityLabel, engagementTypeLabel, planningEntityLabels } from '../planning/planningLabels';

type LoadState = 'loading' | 'ready' | 'notfound' | 'unavailable' | 'error';
type SubmitState = 'idle' | 'submitting' | 'error' | 'forbidden' | 'ratelimited' | 'offline' | 'conflict';

/** Ton du niveau de confidentialité → niveau du bandeau fondation (BC-08). */
const CONF_LEVEL: Record<string, ConfidentialityLevel> = {
  none: 'public',
  confidential: 'confidential',
  highly: 'highly',
};

export interface CreateMissionWorkspaceProps {
  api: MissionApi;
  /** Client BC-01 : sert à REPRENDRE le détail de l'engagement approuvé (récap en lecture). */
  engagementApi: EngagementApi;
  /** Engagement Approved d'origine, transmis par l'écran de décision. Absent = aucune invitation à reprendre. */
  engagementId?: string;
  /** Redirection après succès vers /missions/{id} (écran 4). */
  onCreated?: (missionId: string) => void;
  /** Sortie proposée (retour décision/calendrier) — jamais de cul-de-sac. */
  onExit?: () => void;
  /** Sortie vers la liste des invitations quand aucune invitation n'est fournie. */
  onGoToInvitations?: () => void;
}

/** Formate un ISO en date lisible (affichage seulement). */
function fmtDay(iso: string): string {
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleDateString('fr-FR', { dateStyle: 'medium' });
}
function fmtDateTime(iso: string): string {
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleString('fr-FR', { dateStyle: 'medium', timeStyle: 'short' });
}

const IconCreate = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
    <path d="M14 3v4a1 1 0 0 0 1 1h4M5 3h9l5 5v11a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2zM12 11v6M9 14h6" />
  </svg>
);

export function CreateMissionWorkspace({
  api,
  engagementApi,
  engagementId,
  onCreated,
  onExit,
  onGoToInvitations,
}: CreateMissionWorkspaceProps) {
  const [loadState, setLoadState] = useState<LoadState>(engagementId ? 'loading' : 'ready');
  const [detail, setDetail] = useState<EngagementDetail | null>(null);

  const load = useCallback(
    async (signal?: AbortSignal) => {
      if (!engagementId) return;
      setLoadState('loading');
      const res = await engagementApi.get(engagementId, signal);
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
    [engagementApi, engagementId],
  );

  useEffect(() => {
    if (!engagementId) return;
    const ctrl = new AbortController();
    void load(ctrl.signal);
    return () => ctrl.abort();
  }, [engagementId, load]);

  // --- Aucune invitation fournie : la création part TOUJOURS d'une invitation approuvée (R-MIS-01, pas de cul-de-sac). ---
  if (!engagementId) {
    return (
      <Shell>
        <div className="mx-auto max-w-[760px]">
          <div className="card">
            <EmptyState
              title="Choisissez une invitation approuvée"
              glyph="✓"
              description={
                <>
                  Une mission est créée à partir d’une invitation approuvée (
                  <span aria-label="Engagement">Engagement</span>). Ouvrez l’invitation correspondante, puis
                  lancez la création depuis l’écran de décision (R-MIS-01).
                </>
              }
              action={{ label: 'Voir les invitations', onClick: () => (onGoToInvitations ?? onExit)?.() }}
            />
          </div>
        </div>
      </Shell>
    );
  }

  // --- Chargement du détail de l'engagement (skeleton, jamais un cadre blanc — R2). ---
  if (loadState === 'loading') {
    return (
      <Shell busy>
        <div className="mx-auto max-w-[760px]">
          <Skeleton lines={1} variant="row" label="Reprise des informations de l’invitation…" />
          <div className="card mt-4">
            <Skeleton lines={4} />
          </div>
        </div>
      </Shell>
    );
  }

  // --- Indisponible / neutre (sans fuite d'existence — R5). ---
  if (loadState === 'notfound') {
    return (
      <Shell>
        <div className="mx-auto max-w-[760px]">
          <div className="card">
            <PermissionDeniedState
              title="Invitation indisponible"
              description="Cette invitation n’est pas disponible ou n’existe pas dans votre périmètre. Le serveur reste l’autorité."
              action={{ label: 'Revenir', onClick: () => onExit?.() }}
            />
          </div>
        </div>
      </Shell>
    );
  }

  // --- Indisponible service / erreur (reprise — R2). ---
  if (loadState === 'unavailable' || loadState === 'error' || !detail) {
    return (
      <Shell>
        <div className="mx-auto max-w-[760px]">
          <div className="card">
            <ErrorState
              title={loadState === 'unavailable' ? 'Service momentanément indisponible' : 'Le chargement a échoué'}
              description="Réessayez pour afficher le récapitulatif de la mission."
              action={{ label: 'Réessayer', onClick: () => void load() }}
            />
          </div>
        </div>
      </Shell>
    );
  }

  // --- Engagement non approuvé : la mission ne peut PAS être créée (garde R-MIS-01 / R-ENG-04, serveur en plus). ---
  if (detail.decision.status !== 'Approved') {
    return (
      <Shell>
        <div className="mx-auto max-w-[760px]">
          <div className="card denied" role="status">
            <span className="ill" aria-hidden="true">⦸</span>
            <h4>Création non autorisée pour cet engagement</h4>
            <p>
              La décision d’engagement n’est pas <b>Engagée</b>. Le provisioning d’une mission est bloqué tant
              que l’invitation n’est pas approuvée (R-MIS-01 / R-ENG-04). Retournez à l’écran de décision pour
              approuver l’engagement.
            </p>
            <button type="button" className="btn" onClick={() => onExit?.()}>
              Retour à la décision d’engagement
            </button>
          </div>
        </div>
      </Shell>
    );
  }

  return (
    <CreateMissionRecapContainer api={api} engagementId={engagementId} detail={detail} onCreated={onCreated} onExit={onExit} />
  );
}

/** Enveloppe commune : bandeau confidentialité + fil d'Ariane + titre, pour que chaque état partage l'en-tête. */
function Shell({
  children,
  busy,
  conf,
}: {
  children: ReactNode;
  busy?: boolean;
  conf?: { level: ConfidentialityLevel; en: string };
}) {
  return (
    <section aria-labelledby="create-mission-title" aria-busy={busy ? 'true' : undefined} lang="fr">
      {conf && conf.level !== 'public' ? (
        <div className="-mx-7 mb-2">
          <ConfidentialityBanner level={conf.level} en={conf.en} />
        </div>
      ) : null}
      <div className="crumb">
        <a href="#/calendrier">Missions</a> › Créer une mission
      </div>
      <div className="pagehead">
        <h1 id="create-mission-title" className="m-0 text-[26px] font-semibold text-brand">
          Créer une mission
        </h1>
        <p className="sub mt-1">
          Le workspace, son cadrage et ses réunions sont provisionnés en moins de 30 secondes.
        </p>
      </div>
      {children}
    </section>
  );
}

// ================================================================================================
//  Conteneur « récap approuvé » : gère le provisioning (US-020) au-dessus du récap présentationnel.
// ================================================================================================

function CreateMissionRecapContainer({
  api,
  engagementId,
  detail,
  onCreated,
  onExit,
}: {
  api: MissionApi;
  engagementId: string;
  detail: EngagementDetail;
  onCreated?: (missionId: string) => void;
  onExit?: () => void;
}) {
  const [submit, setSubmit] = useState<SubmitState>('idle');
  const [conflictMessage, setConflictMessage] = useState<string | null>(null);

  const create = async () => {
    setConflictMessage(null);
    setSubmit('submitting');
    // L'engagementId hérité est repris tel quel : aucune saisie, aucune transformation (récap en lecture).
    const result = await api.provision({ engagementId });
    switch (result.kind) {
      case 'ok':
        onCreated?.(result.value.missionId);
        return; // redirection : l'écran 4 prend le relais
      case 'forbidden':
        setSubmit('forbidden'); // rôle non habilité OU Engagement non Approved (R-ENG-04)
        return;
      case 'conflict':
        setConflictMessage(result.message);
        setSubmit('conflict');
        return;
      case 'invalid':
        // Un récap en lecture ne devrait pas produire de 422 ; on le traite comme un conflit lisible.
        setConflictMessage(result.message);
        setSubmit('conflict');
        return;
      case 'ratelimited':
        setSubmit('ratelimited');
        return;
      case 'offline':
        setSubmit('offline'); // réseau perdu : le récap reste, reprise possible
        return;
      default:
        setSubmit('error'); // erreur récupérable : le récap reste affiché
    }
  };

  return (
    <MissionRecap
      detail={detail}
      submit={submit}
      conflictMessage={conflictMessage}
      onCreate={() => void create()}
      onExit={onExit}
    />
  );
}

// ================================================================================================
//  Récap présentationnel (pur) — testable directement (SSR). Aucune I/O ; reçoit son état.
// ================================================================================================

export interface MissionRecapProps {
  detail: EngagementDetail;
  submit: SubmitState;
  conflictMessage?: string | null;
  onCreate: () => void;
  onExit?: () => void;
}

export function MissionRecap({ detail, submit, conflictMessage, onCreate, onExit }: MissionRecapProps) {
  const conf = confidentialityLabel(detail.confidentiality);
  const typ = engagementTypeLabel(detail.type);
  const confLevel = CONF_LEVEL[conf.tone] ?? 'public';
  const busy = submit === 'submitting';
  const confBadge =
    conf.tone !== 'none' ? (
      <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>
        {conf.fr}
      </StatusBadge>
    ) : (
      <StatusBadge tone="neutral" en={conf.en}>
        {conf.fr}
      </StatusBadge>
    );

  return (
    <Shell busy={busy} conf={{ level: confLevel, en: conf.en }}>
      <div className="mx-auto max-w-[760px]">
        {/* Récap read-only hérité de l'engagement approuvé (BC-01) — bloc « .inherit » du prototype en utilitaires.
            Convention bilingue : FR affiché, terme EN canonique en aria-label/title. */}
        <div
          className="mb-6 flex items-center gap-3.5 rounded-m border border-brand bg-brand-subtle p-4"
          role="group"
          aria-label="Engagement d'origine (lecture seule)"
        >
          <span className="flex h-[38px] w-[38px] flex-none items-center justify-center rounded-s bg-brand text-white" aria-hidden="true">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
              <path d="M20 6 9 17l-5-5" />
            </svg>
          </span>
          <div className="min-w-0 flex-1">
            <div className="font-semibold text-ink" title={planningEntityLabels.engagement.en}>
              {detail.title}
            </div>
            <div className="mt-0.5 flex flex-wrap items-center gap-2.5 text-xs text-ink-soft">
              <span>
                {detail.country} — {detail.location}
              </span>
              <span aria-hidden="true">·</span>
              <span>
                {fmtDay(detail.start)} → {fmtDay(detail.end)}
              </span>
              <span aria-hidden="true">·</span>
              <StatusBadge tone="success" en="Approved" showEn>
                Engagée
              </StatusBadge>
            </div>
          </div>
        </div>

        {/* Bandeau explicatif du contrat récap en LECTURE (aucune ressaisie). */}
        <div className="mb-6 rounded-m border border-stroke bg-surface-alt px-4 py-3 text-[13px] text-ink-soft" role="status">
          <b className="text-ink">Récapitulatif — informations reprises de l’invitation approuvée.</b> Vérifiez les
          informations ci-dessous, puis créez la mission. Aucune ressaisie : ces éléments sont hérités de
          l’invitation (<span aria-label="Engagement">Engagement</span>) et repris automatiquement.
        </div>

        {/* Section : cadrage repris (lecture seule). */}
        <div className="card mb-6">
          <div className="sectionhead">
            <h2 title={planningEntityLabels.engagement.en}>Cadrage de la mission</h2>
            {confBadge}
          </div>
          <ul className="dl">
            <li>
              <div className="who">
                <div className="t">Titre de la mission</div>
                <div className="s">{detail.title}</div>
              </div>
            </li>
            <li>
              <div className="who">
                <div className="t">Type</div>
                <div className="s" aria-label={`${typ.fr} (${typ.en})`}>
                  {typ.fr}
                </div>
              </div>
            </li>
            <li>
              <div className="who">
                <div className="t">Pays / Lieu</div>
                <div className="s">
                  {detail.country} — {detail.location}
                </div>
              </div>
            </li>
            <li>
              <div className="who">
                <div className="t">Dates</div>
                <div className="s">
                  {fmtDay(detail.start)} → {fmtDay(detail.end)}
                </div>
              </div>
            </li>
            <li>
              <div className="who">
                <div className="t">Niveau de confidentialité</div>
                <div className="s" aria-label={`Confidentialité : ${conf.fr} (${conf.en})`}>
                  {conf.fr}
                </div>
              </div>
              {confBadge}
            </li>
          </ul>
        </div>

        {/* Section : réunions héritées (US-023), en lecture. État Vide explicite (jamais un cadre vide — R2). */}
        <div className="card mb-6">
          <div className="sectionhead">
            <h2 title={planningEntityLabels.meeting.en}>
              Réunions <span className="font-normal text-ink-soft">· {detail.meetings.length}</span>
            </h2>
          </div>
          {detail.meetings.length === 0 ? (
            <div className="py-4 text-center text-ink-soft" role="status">
              <p className="m-0">Aucune réunion n’est encore rattachée à cette invitation.</p>
            </div>
          ) : (
            <ul className="m-0 flex list-none flex-col gap-2 p-0" aria-label="Réunions reprises de l’invitation">
              {detail.meetings.map((m) => (
                <li
                  key={m.meetingId}
                  className="flex flex-wrap items-baseline gap-3 rounded-m border border-stroke-soft bg-surface-alt px-3 py-2.5"
                >
                  <span className="font-semibold text-ink">{m.title}</span>
                  <span className="text-xs text-ink-soft">
                    {fmtDateTime(m.start)} → {fmtDateTime(m.end)}
                  </span>
                </li>
              ))}
            </ul>
          )}
        </div>

        {/* Région live : annonce la création en cours (R3, RUX1 < 30 s). */}
        <div role="status" aria-live="assertive" aria-busy={busy}>
          {busy ? (
            <div className="mb-6 rounded-m border border-stroke bg-surface-alt px-4 py-3 text-[13px] text-ink-soft" role="status">
              <b className="text-ink">Création de la mission…</b> Provisioning du workspace, des documents et des
              réunions.
            </div>
          ) : null}
        </div>

        {/* Échecs récupérables (jamais silencieux — RUX1) : le récap reste affiché, reprise possible. */}
        {submit === 'error' ? (
          <ErrorState
            title="La création a échoué"
            description="Aucune mission n’a été créée. Vos informations sont conservées — vous pouvez réessayer sans ressaisir."
            action={{ label: 'Réessayer', onClick: onCreate }}
          />
        ) : null}

        {submit === 'offline' ? (
          <div className="errorstate" role="alert">
            <span className="ill" aria-hidden="true">⚠</span>
            <h4>Reconnexion…</h4>
            <p>La création exige le réseau. Aucune mission n’a été créée ; réessayez à la reconnexion.</p>
            <button type="button" className="btn" onClick={onCreate}>
              Réessayer
            </button>
          </div>
        ) : null}

        {submit === 'ratelimited' ? (
          <div className="errorstate" role="alert">
            <span className="ill" aria-hidden="true">⏳</span>
            <h4>Trop de créations récentes</h4>
            <p>Merci de patienter avant de créer une nouvelle mission.</p>
          </div>
        ) : null}

        {submit === 'conflict' ? (
          <div className="errorstate" role="status">
            <span className="ill" aria-hidden="true">!</span>
            <h4>Création impossible</h4>
            <p>{conflictMessage ?? 'La mission n’a pas pu être créée dans l’état actuel de l’invitation.'}</p>
          </div>
        ) : null}

        {submit === 'forbidden' ? (
          <div className="denied" role="status">
            <span className="ill" aria-hidden="true">⦸</span>
            <h4>Création impossible</h4>
            <p>
              L’invitation doit être approuvée (ou vous n’êtes pas habilité). Aucune mission n’a été créée
              (R-MIS-01).
            </p>
            {onExit ? (
              <button type="button" className="btn" onClick={onExit}>
                Retour
              </button>
            ) : null}
          </div>
        ) : null}

        {/* Barre d'action « .actionbar » du prototype (récap + CTA unique + Annuler) portée en utilitaires. */}
        <div className="sticky bottom-0 mt-2 flex flex-wrap items-center gap-3 border-t border-stroke bg-surface py-3.5 backdrop-blur">
          <div className="mr-auto text-[13px] text-ink-soft">
            Prêt à créer : <b className="text-ink">{detail.title}</b> · <b className="text-ink">{conf.fr}</b>
          </div>
          <button type="button" className="btn" disabled={busy} onClick={() => onExit?.()}>
            Annuler
          </button>
          <button type="button" className="btn primary" disabled={busy} onClick={onCreate}>
            {IconCreate}
            Créer la mission
          </button>
        </div>
      </div>
    </Shell>
  );
}
