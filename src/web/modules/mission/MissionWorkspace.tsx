// BC-02 — Écran « Espace mission » (Mission Workspace), US-021 / US-022.
//
// PILOTE REFONTE UI (ADR-024) : cet écran est le premier reconstruit en Tailwind + DaisyUI (thème
// « edatadoc »). Il n'utilise PLUS @fluentui/react-components ni la couche ui-kit.css cross-repo :
// il assemble la FONDATION reskinnée (ConfidentialityBanner, StatusBadge, Stepper, Tabs, DataTable,
// SourceOfTruthBadge, EmptyState/ErrorState/PermissionDenied/Skeleton) + des utilitaires Tailwind là
// où la maquette diverge. Cible visuelle : livrables/02-ui/prototypes/espace-mission-workspace.html.
//
// La LOGIQUE et le CÂBLAGE sont conservés : données prouvées contre le back local (:5000) via
// missionApi (getWorkspace / transition / attachLogistics) et documentsApi (listCurrentForMission).
// Le libellé de statut vient du design-system (missionStatusLabels) : JAMAIS recalculé (R4), JAMAIS
// porté par la couleur seule (R3). Cloisonnement (R5) garanti EN AMONT serveur : un 404 est neutre
// (mission confidentielle indistinguable d'absente). Gating par rôle (R5) : les actions de pilotage
// (créer une demande, faire évoluer, assembler) ne sont RENDUES que pour un rôle DataDoc (P03/P05) —
// masquées, pas grisées ; le serveur reste seul juge. États (R2, zéro cul-de-sac) : chargement
// (skeleton), vide (guidant), succès, erreur (reprise), permission refusée / introuvable (sortie).

import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import {
  ConfidentialityBanner,
  ErrorState,
  PermissionDeniedState,
  Skeleton,
  StatusBadge,
  Stepper,
  Tabs,
  type ConfidentialityLevel,
  type Step,
  type StatusTone,
  type TabItem,
} from '../../src/foundation';
import type { DocumentsApi, FinalDocumentVersionView } from '../documents/documentsApi';
import { documentTypeLabel, groupingLabel } from '../documents/documentsLabels';
// US-043 (R-AUDIT-07) : badge STATE-AWARE unique (lit `d.badge` calculé serveur) — distingue « Version
// faisant foi » de « En attente d'approbation ». Remplace l'ancien marqueur state-blind de la fondation
// qui affichait « Version faisant foi » même sur une version courante NON signée.
import { SourceOfTruthBadge } from '../documents/SourceOfTruthBadge';
import type { LogisticsItemView, MissionApi, MissionWorkspaceView } from './missionApi';
import { confidentialityLabel, missionStatusLabel, missionStatusLabels } from './missionLabels';
import type { MissionStatusCode } from './missionLabels';
import { MissionLogisticsTab } from './MissionLogisticsTab';

type ViewState = 'loading' | 'ready' | 'empty' | 'notfound' | 'error' | 'offline';

/** Ordre canonique du cycle de vie (= ordre de l'enum serveur MissionLifecycleStatus). */
const LIFECYCLE: MissionStatusCode[] = [
  'Provisioned',
  'InPreparation',
  'PackageAssembled',
  'AwaitingSignOff',
  'SignedOff',
  'Delivered',
  'Executed',
  'OutcomesCaptured',
  'Archived',
];

/** Ton du StatusBadge fondation à partir du ton design-system (info/warning/success/neutral). */
const STATUS_TONE: Record<string, StatusTone> = {
  info: 'info',
  warning: 'warning',
  success: 'success',
  neutral: 'neutral',
};

/** Ton du niveau de confidentialité → niveau du bandeau fondation. */
const CONF_LEVEL: Record<string, ConfidentialityLevel> = {
  none: 'public',
  confidential: 'confidential',
  highly: 'highly',
};

/** Transition guidée par défaut proposée pour un statut (chemin nominal). Le serveur reste seul juge. */
const nextStep: Partial<Record<MissionStatusCode, { target: MissionStatusCode; label: string }>> = {
  Provisioned: { target: 'InPreparation', label: 'Démarrer la préparation' },
  InPreparation: { target: 'PackageAssembled', label: 'Marquer le package assemblé' },
  PackageAssembled: { target: 'AwaitingSignOff', label: 'Lancer le sign-off' },
  SignedOff: { target: 'Delivered', label: 'Livrer au SG' },
  Delivered: { target: 'Executed', label: 'Marquer exécutée' },
  Executed: { target: 'OutcomesCaptured', label: 'Saisir les décisions' },
  OutcomesCaptured: { target: 'Archived', label: 'Archiver' },
};

export interface MissionWorkspaceProps {
  api: MissionApi;
  documentsApi: DocumentsApi;
  missionId: string;
  /** R5 — pilotage réservé aux rôles DataDoc (P03/P05). Le serveur revalide toujours. */
  canPilot?: boolean;
  /** Sorties proposées (jamais de cul-de-sac). */
  onCreateRequest?: () => void;
  onOpenAssembly?: () => void;
  /**
   * R-G6-RUNBOOK-01 — point d'entrée vers l'écran de clôture/archivage (US-070..073). RENDU uniquement
   * quand la mission est `Executed`/`OutcomesCaptured` ET pilotable (P03/P05) : masqué sinon (R5), pas
   * grisé. Le wrapper d'écran le route vers /#/missions/:id/cloture ; le serveur reste l'autorité.
   */
  onOpenClosure?: () => void;
  onExit?: () => void;
  /**
   * US-021 (R-AUDIT-09) — widget de suivi des demandes rendu dans l'onglet Aperçu (bandeau Reçues/En
   * attente/En retard + prochaines échéances triées). Fourni par le wrapper d'écran (module Requests,
   * read model existant) pour garder BC-02 découplé de BC-03. Optionnel : absent → Aperçu inchangé.
   */
  requestsSummary?: ReactNode;
}

const IconPlus = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M12 5v14M5 12h14" /></svg>
);
const IconCheck = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M20 6L9 17l-5-5" /></svg>
);
const IconAssemble = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M12 3v12M7 10l5 5 5-5M5 21h14" /></svg>
);
const IconArchive = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M21 8v13H3V8M1 3h22v5H1zM10 12h4" /></svg>
);

/** États du cycle de vie où la clôture/archivage est ouvrable (US-070..073). */
const CLOSURE_STATES: readonly MissionStatusCode[] = ['Executed', 'OutcomesCaptured'];

export function MissionWorkspaceScreen({
  api,
  documentsApi,
  missionId,
  canPilot = false,
  onCreateRequest,
  onOpenAssembly,
  onOpenClosure,
  onExit,
  requestsSummary,
}: MissionWorkspaceProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [view, setView] = useState<MissionWorkspaceView | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setState('loading');

    const result = await api.getWorkspace(missionId, controller.signal);
    if (controller.signal.aborted) return;

    switch (result.kind) {
      case 'ok':
        setView(result.value);
        setState(result.value.isEmpty ? 'empty' : 'ready');
        break;
      case 'notfound':
      case 'forbidden':
        setState('notfound'); // neutre : pas de fuite d'existence (R5)
        break;
      case 'offline':
        setState('offline');
        break;
      default:
        setState('error');
    }
  }, [api, missionId]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  const transition = async (target: MissionStatusCode) => {
    setNotice(null);
    const result = await api.transition(missionId, target);
    switch (result.kind) {
      case 'ok':
        await load();
        break;
      case 'invalid':
        setNotice(result.message); // garde non satisfaite expliquée (R-MIS-02/03)
        break;
      case 'forbidden':
        setNotice("Vous n'êtes pas habilité à faire évoluer cette mission.");
        break;
      case 'offline':
        setNotice('Connexion perdue — réessayez à la reconnexion.');
        break;
      default:
        setNotice('Action indisponible pour le moment. Réessayez.');
    }
  };

  // ---- État : chargement (skeleton, jamais un cadre blanc — R2) ----------------
  if (state === 'loading') {
    return (
      <div className="pt-4" aria-label="Chargement de l'espace de mission">
        <Skeleton lines={1} variant="row" label="Chargement de l'espace de mission" />
        <div className="mt-4 grid gap-5 md:grid-cols-[1.4fr_1fr]">
          <Skeleton lines={4} />
          <Skeleton lines={4} />
        </div>
      </div>
    );
  }

  // ---- État : introuvable / permission refusée (neutre, sortie — R5) -----------
  if (state === 'notfound') {
    return (
      <PermissionDeniedState
        title="Mission indisponible"
        description="Cette mission n'existe pas ou n'est pas accessible avec votre profil. Le serveur reste l'autorité."
        action={{ label: 'Retour au calendrier', onClick: () => onExit?.() }}
      />
    );
  }

  // ---- État : erreur / hors ligne (reprise — R2) -------------------------------
  if (state === 'error' || state === 'offline') {
    return (
      <ErrorState
        title={state === 'offline' ? 'Hors ligne' : 'Erreur de chargement'}
        description={
          state === 'offline'
            ? 'Connexion instable. Réessayez à la reconnexion.'
            : "Impossible de charger l'espace de mission."
        }
        action={{ label: 'Réessayer', onClick: () => void load() }}
      />
    );
  }

  const v = view!;
  const status = missionStatusLabel(v.status);
  const conf = confidentialityLabel(v.confidentiality);
  const step = nextStep[v.status];
  // R-G6-RUNBOOK-01 — le point d'entrée de clôture n'apparaît qu'aux états post-exécution ET si un
  // pilote (P03/P05) est aux commandes ; sinon MASQUÉ (R5, pas grisé). Le serveur reste l'autorité.
  const canOpenClosure = typeof onOpenClosure === 'function' && CLOSURE_STATES.includes(v.status);
  const currentIndex = LIFECYCLE.indexOf(v.status);
  const progressPct = currentIndex < 0 ? 0 : Math.round(((currentIndex + 1) / LIFECYCLE.length) * 100);

  const lifecycleSteps: Step[] = LIFECYCLE.map((code, i) => ({
    label: missionStatusLabels[code].fr,
    state: i < currentIndex ? 'done' : i === currentIndex ? 'current' : 'todo',
  }));

  // ---- Onglets (patron ARIA fondation) -----------------------------------------
  const tabs: TabItem[] = [
    {
      id: 'apercu',
      label: 'Aperçu',
      en: 'Overview',
      panel: (
        <>
        <div className="grid2">
          <div className="card">
            <h3>Avancement de la mission</h3>
            <div className="mb-4 flex gap-2.5">
              <Stat n={v.meetingCount} label="Réunions · Meetings" />
              <Stat n={v.inputRequestCount} label="Demandes · Requests" />
              <Stat text={v.hasPackage ? 'Oui' : 'Non'} label="Package assemblé" tone={v.hasPackage ? 'success' : 'muted'} />
            </div>
            <div className="h-2 overflow-hidden rounded-md bg-[color:var(--track-bg)]" role="img" aria-label={`Progression du cycle de vie : ${progressPct}%`}>
              <span className="block h-full rounded-md bg-brand" style={{ width: `${progressPct}%` }} />
            </div>
            <p className="mt-2 text-xs text-ink-soft">
              Étape {Math.max(currentIndex + 1, 1)} sur {LIFECYCLE.length} — {status.fr}
            </p>

            <h3 className="mt-6">Cycle de vie <span className="font-normal text-ink-soft">· Lifecycle</span></h3>
            <Stepper label="Cycle de vie de la mission" steps={lifecycleSteps} />
          </div>

          <div className="card">
            <h3>Repères</h3>
            <ul className="dl">
              <li>
                <div className="who">
                  <div className="t">Invitation liée</div>
                  <div className="s">{v.engagementId}</div>
                </div>
              </li>
              <li>
                <div className="who">
                  <div className="t">Mission Report</div>
                  <div className="s">{v.reportState === 'Populated' ? 'Enrichi' : 'Créé'}</div>
                </div>
                <StatusBadge tone={v.reportState === 'Populated' ? 'success' : 'neutral'}>
                  {v.reportState === 'Populated' ? 'Enrichi' : 'Créé'}
                </StatusBadge>
              </li>
              <li>
                <div className="who">
                  <div className="t">Statut courant</div>
                  <div className="s">{status.en}</div>
                </div>
                <StatusBadge tone={STATUS_TONE[status.tone] ?? 'neutral'} en={status.en}>{status.fr}</StatusBadge>
              </li>
            </ul>
          </div>
        </div>

        {/* US-021 (R-AUDIT-09) : suivi des demandes (bandeau Reçues/En attente/En retard + prochaines
            échéances triées), alimenté par le read model de suivi existant (module Requests). */}
        {requestsSummary ? <div className="mt-5">{requestsSummary}</div> : null}
        </>
      ),
    },
    {
      id: 'reunions',
      label: 'Réunions',
      en: 'Meetings',
      panel: (
        <div className="card">
          <h3>Réunions rattachées <span className="font-normal text-ink-soft">· Meetings</span></h3>
          {v.meetingCount > 0 ? (
            <p className="text-ink-soft">
              {v.meetingCount} réunion{v.meetingCount > 1 ? 's' : ''} rattachée{v.meetingCount > 1 ? 's' : ''} à cette mission.
            </p>
          ) : (
            <EmptyInline
              title="Aucune réunion rattachée"
              description="Les réunions sont gérées depuis l'invitation liée à la mission."
            />
          )}
        </div>
      ),
    },
    {
      id: 'demandes',
      label: 'Demandes',
      en: 'Requests',
      panel: (
        <div className="card">
          <div className="sectionhead">
            <h2>Demandes d'inputs</h2>
            {canPilot && onCreateRequest ? (
              <button type="button" className="btn primary" onClick={onCreateRequest}>{IconPlus}Créer une demande</button>
            ) : null}
          </div>
          {v.inputRequestCount > 0 ? (
            <p className="text-ink-soft">
              {v.inputRequestCount} demande{v.inputRequestCount > 1 ? 's' : ''} d'inputs sur cette mission.
              Le détail et le pilotage se font depuis le <em>Suivi des demandes</em>.
            </p>
          ) : (
            <EmptyInline
              title="Aucune demande d'inputs"
              description="Démarrez la collecte en créant une première demande auprès d'un Department."
              action={canPilot && onCreateRequest ? { label: 'Créer une demande', onClick: onCreateRequest } : undefined}
            />
          )}
        </div>
      ),
    },
    {
      id: 'documents',
      label: 'Documents',
      panel: <DocumentsPanel api={documentsApi} missionId={missionId} canPilot={canPilot} onOpenAssembly={onOpenAssembly} />,
    },
    {
      id: 'logistique',
      label: 'Logistique',
      en: 'Logistics',
      panel: (
        <MissionLogisticsTab
          api={api}
          missionId={v.missionId}
          items={v.logistics}
          onAttached={(item: LogisticsItemView) =>
            setView((prev) => (prev ? { ...prev, logistics: [...prev.logistics, item] } : prev))
          }
        />
      ),
    },
    {
      id: 'decisions',
      label: 'Décisions',
      en: 'Decisions',
      panel: (
        <div className="card">
          <EmptyInline
            title="Aucune décision capturée"
            description="Les décisions et outcomes se capturent à la clôture de la mission."
          />
        </div>
      ),
    },
  ];

  return (
    <section aria-labelledby="mission-title" lang="fr">
      {/* Bandeau de confidentialité (violet C2 / rouge C3) — masqué si Interne (R5) */}
      <div className="-mx-7 mb-2">
        <ConfidentialityBanner level={CONF_LEVEL[conf.tone] ?? 'public'} en={conf.en} />
      </div>

      {/* En-tête de mission */}
      <div className="crumb"><a href="#/calendrier">Missions</a> › {v.missionId}</div>
      <div className="pagehead-row">
        <div>
          <h1 id="mission-title" className="m-0 text-[26px] font-semibold text-ink">
            Espace mission — {v.missionId}
          </h1>
          <div className="mt-2 flex flex-wrap items-center gap-3 text-[13px] text-ink-soft">
            <span>Invitation : {v.engagementId}</span>
            <span className="inline-block h-1 w-1 rounded-full bg-stroke" aria-hidden="true" />
            <StatusBadge tone={STATUS_TONE[status.tone] ?? 'neutral'} en={status.en}>{status.fr}</StatusBadge>
            {conf.tone !== 'none' ? (
              <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>{conf.fr}</StatusBadge>
            ) : null}
          </div>
        </div>

        {/* Actions de pilotage — RENDUES seulement pour un rôle DataDoc (R5) */}
        {canPilot ? (
          <div className="actions">
            {onCreateRequest ? (
              <button type="button" className="btn" onClick={onCreateRequest}>{IconPlus}Créer une demande</button>
            ) : null}
            {step ? (
              <button type="button" className="btn primary" onClick={() => void transition(step.target)}>{IconCheck}{step.label}</button>
            ) : null}
            {canOpenClosure ? (
              <button type="button" className="btn" onClick={onOpenClosure}>{IconArchive}Clôturer / Archiver</button>
            ) : null}
          </div>
        ) : null}
      </div>

      {notice ? (
        <div role="status" aria-live="assertive" className="mt-3">
          <div className="errorstate !py-4 !text-left" style={{ padding: '12px 16px' }}>
            <p className="!mb-0 text-danger">{notice}</p>
          </div>
        </div>
      ) : null}

      <Tabs label="Sections de la mission" tabs={tabs} defaultTabId="apercu" />
    </section>
  );
}

/** Petite carte-statistique (patron maquette « .stat »), rendue en utilitaires Tailwind. */
function Stat({ n, text, label, tone = 'brand' }: { n?: number; text?: string; label: string; tone?: 'brand' | 'success' | 'muted' }) {
  const color = tone === 'success' ? 'text-success' : tone === 'muted' ? 'text-ink-soft' : 'text-ink';
  return (
    <div className="flex-1 rounded-m border border-stroke px-3.5 py-3">
      <div className={`text-2xl font-semibold leading-none ${color}`}>{text ?? n}</div>
      <div className="mt-1 text-xs text-ink-soft">{label}</div>
    </div>
  );
}

/** État vide/inline guidant réutilisable (jamais un cul-de-sac quand une action est fournie). */
function EmptyInline({ title, description, action }: { title: string; description?: ReactNode; action?: { label: string; onClick: () => void } }) {
  return (
    <div className="py-4 text-center text-ink-soft" role="status">
      <h4 className="m-0 mb-1.5 text-[15px] text-ink">{title}</h4>
      {description ? <p className="m-0 mb-3">{description}</p> : null}
      {action ? (
        <button type="button" className="btn primary" onClick={action.onClick}>{action.label}</button>
      ) : null}
    </div>
  );
}

// ---- Onglet Documents : câblé sur documentsApi.listCurrentForMission (BC-04) ----
type DocsState = 'loading' | 'ready' | 'empty' | 'forbidden' | 'error';

function DocumentsPanel({
  api,
  missionId,
  canPilot,
  onOpenAssembly,
}: {
  api: DocumentsApi;
  missionId: string;
  canPilot: boolean;
  onOpenAssembly?: () => void;
}) {
  const [docsState, setDocsState] = useState<DocsState>('loading');
  const [docs, setDocs] = useState<FinalDocumentVersionView[]>([]);
  const abortRef = useRef<AbortController | null>(null);

  const loadDocs = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setDocsState('loading');
    const result = await api.listCurrentForMission(missionId, controller.signal);
    if (controller.signal.aborted) return;
    switch (result.kind) {
      case 'ok':
        setDocs(result.value);
        setDocsState(result.value.length === 0 ? 'empty' : 'ready');
        break;
      case 'forbidden':
      case 'notfound':
        setDocsState('forbidden'); // neutre (R5)
        break;
      default:
        setDocsState('error');
    }
  }, [api, missionId]);

  useEffect(() => {
    void loadDocs();
    return () => abortRef.current?.abort();
  }, [loadDocs]);

  const assembleBtn = canPilot && onOpenAssembly ? (
    <button type="button" className="btn" onClick={onOpenAssembly}>{IconAssemble}Assembler</button>
  ) : null;

  return (
    <div>
      <div className="sectionhead">
        <h2>Documents finaux <span className="font-normal text-ink-soft">· Final documents</span></h2>
        {assembleBtn}
      </div>

      {docsState === 'loading' ? (
        <Skeleton lines={3} variant="row" label="Chargement des documents" />
      ) : docsState === 'error' ? (
        <ErrorState title="Documents indisponibles" description="Impossible de charger les documents de la mission." action={{ label: 'Réessayer', onClick: () => void loadDocs() }} />
      ) : docsState === 'forbidden' ? (
        <div className="denied" role="status">
          <span className="ill" aria-hidden="true">⦸</span>
          <h4>Accès non autorisé</h4>
          <p>Les documents de cette mission ne sont pas accessibles avec votre profil.</p>
        </div>
      ) : docsState === 'empty' ? (
        <EmptyInline
          title="Aucun document final"
          description="Assemblez les contributions reçues pour produire le dossier de la mission."
          action={canPilot && onOpenAssembly ? { label: 'Assembler le dossier', onClick: onOpenAssembly } : undefined}
        />
      ) : (
        <MissionDocumentsTable docs={docs} />
      )}
    </div>
  );
}

/**
 * Tableau des documents finaux (pur, sans I/O — testable SSR). US-043 (R-AUDIT-07) : chaque ligne rend
 * le badge STATE-AWARE à partir de `d.badge` calculé serveur — une version courante NON signée affiche
 * « En attente d'approbation », jamais « Version faisant foi ».
 */
export function MissionDocumentsTable({ docs }: { docs: FinalDocumentVersionView[] }) {
  return (
    <div className="card !p-1.5">
      <table>
        <caption className="visually-hidden">Documents finaux de la mission</caption>
        <thead>
          <tr><th scope="col">Document</th><th scope="col">Regroupement</th><th scope="col" className="num">Version</th><th scope="col">Origine</th></tr>
        </thead>
        <tbody>
          {docs.map((d) => {
            const type = documentTypeLabel(d.type);
            const grp = groupingLabel(d.grouping);
            return (
              <tr key={`${d.finalDocId}-${d.versionId}`}>
                <td>
                  <div className="doc">
                    {d.badge !== 'None' ? <SourceOfTruthBadge state={d.badge} ordinal={d.ordinal} /> : <span className="inline-block w-[104px]" aria-hidden="true" />}
                    <span>{type.fr}</span>
                  </div>
                </td>
                <td className="v">{grp.fr}</td>
                <td className="num v">v{d.ordinal}</td>
                <td className="v">{d.origin === 'Assembled' ? 'Assemblé' : 'Téléversé'}</td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
