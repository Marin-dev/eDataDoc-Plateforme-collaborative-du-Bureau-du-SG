// BC-06 · Écran de clôture — Capture des décisions & archivage (US-070/071/072/073).
// Réf. maquette : livrables/02-ui/prototypes/capture-decisions-archivage.html ;
// spec : livrables/02-ui/ecrans/capture-decisions-archivage.md.
//
// REFONTE UI (ADR-024) : reconstruit en fondation eDataDoc (Tailwind + DaisyUI, thème « edatadoc »). Plus
// AUCUN @fluentui/react-components : la couche partagée (index.css : .card, .sectionhead, .badge, .btn,
// .field/.input/.textarea/.select, .empty/.errorstate/.denied, .dialog) + les composants fondation portent le
// rendu. La LOGIQUE et le CÂBLAGE sont conservés : `knowledgeApi` (getReport / listDecisions / captureDecision /
// enrichReport / publish|unpublishReport / archiveMission) contre le back local (:5000).
//
// Trois blocs sous un en-tête de mission :
//   1. Décisions & outcomes (US-070) — liste tracée (auteur/date, R-DEC-01) + formulaire de capture (P03/P05).
//   2. Rapport de mission (US-071 enrichir + US-072 publier/dépublier) — publication RÉSERVÉE P07 (R-REP-03) :
//      contrôles NON rendus pour les autres rôles (R5). Publier = confirmation explicite (Dialog) + réversible.
//   3. Archivage (US-073) — actif seulement si un report existe (garde R-ARC-01 côté UI, revérifiée serveur) ;
//      l'archive est préservante (R-ARC-02) → confirmation explicite.
//
// États (R2) : Chargement / Vide / Succès (accusés live-region) / Erreur (reprise, saisie conservée) /
// Permission refusée (accès mission ou action hors droits). A11y (R3) : focus visible, régions live, badges
// jamais couleur seule (icône + libellé), libellés FR + canonique EN (R4). Autorisations décidées CÔTÉ SERVEUR.

import { useCallback, useEffect, useRef, useState } from 'react';
import {
  ConfidentialityBanner,
  Dialog,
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
import type {
  ArchivedMissionView,
  CaptureDecisionPayload,
  DecisionRecordView,
  DecisionTypeCode,
  EnrichReportPayload,
  KnowledgeApi,
  MissionReportView,
} from './knowledgeApi';
import {
  confidentialityLabel,
  decisionTypeLabel,
  decisionTypeOptions,
  knowledgeEntityLabels,
  publicationStatusLabel,
  reportLifecycleLabel,
} from './knowledgeLabels';

const dateFmt = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium' });
const dateTimeFmt = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium', timeStyle: 'short' });
function fmtDate(iso?: string | null): string {
  if (!iso) return '—';
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? '—' : dateFmt.format(d);
}
function fmtDateTime(iso?: string | null): string {
  if (!iso) return '—';
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? '—' : dateTimeFmt.format(d);
}

/** Ton du type de décision (design-system) → ton du StatusBadge fondation (jamais couleur seule, R3). */
const DECISION_TONE: Record<'brand' | 'informative' | 'warning', StatusTone> = {
  brand: 'info',
  informative: 'info',
  warning: 'warning',
};
/** Niveau de confidentialité → niveau du bandeau/badge fondation. */
const CONF_LEVEL: Record<'none' | 'confidential' | 'highly', ConfidentialityLevel> = {
  none: 'public',
  confidential: 'confidential',
  highly: 'highly',
};

/** Droits d'action dérivés du rôle (R5). Le serveur reste l'autorité — ceci ne conditionne que le RENDU. */
export interface ClosureCapabilities {
  /** US-070 : capturer des décisions (P03/P05). */
  canCapture: boolean;
  /** US-071 : enrichir le report (P03). */
  canEnrich: boolean;
  /** US-072 : publier/dépublier (P07 uniquement — sinon contrôles NON rendus). */
  canPublish: boolean;
  /** US-073 : archiver (P03/P07). */
  canArchive: boolean;
}

type Phase = 'loading' | 'ready' | 'forbidden' | 'error';

export interface MissionClosureWorkspaceProps {
  api: KnowledgeApi;
  missionId: string;
  capabilities: ClosureCapabilities;
  onBack?: () => void;
}

export function MissionClosureWorkspace({ api, missionId, capabilities, onBack }: MissionClosureWorkspaceProps) {
  const [phase, setPhase] = useState<Phase>('loading');
  const [report, setReport] = useState<MissionReportView | null>(null);
  const [decisions, setDecisions] = useState<DecisionRecordView[]>([]);
  const [archived, setArchived] = useState(false);
  const [archive, setArchive] = useState<ArchivedMissionView | null>(null);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setPhase('loading');

    const [reportRes, decisionsRes, archiveRes] = await Promise.all([
      api.getReport(missionId, controller.signal),
      api.listDecisions(missionId, controller.signal),
      api.getArchiveStatus(missionId, controller.signal),
    ]);
    if (controller.signal.aborted) return;

    // Le report porte la garde d'accès mission : un refus = permission refusée sur tout l'écran (non-divulgation).
    if (reportRes.kind === 'forbidden') {
      setPhase('forbidden');
      return;
    }
    if (reportRes.kind === 'error' || reportRes.kind === 'unavailable') {
      setPhase('error');
      return;
    }
    setReport(reportRes.kind === 'ok' ? reportRes.value : null); // notfound → pas de report (R-REP-01 : normalement auto-créé)
    setDecisions(decisionsRes.kind === 'ok' ? decisionsRes.value : []);
    setArchived(archiveRes.kind === 'ok' ? archiveRes.value.archived : false);
    setPhase('ready');
  }, [api, missionId]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  return (
    <section aria-labelledby="closure-title" lang="fr">
      <div className="crumb">
        <a href="#/calendrier">Missions</a> › {missionId} › Clôture &amp; archivage
      </div>
      <div className="pagehead">
        <h1 id="closure-title" title={knowledgeEntityLabels.closure.en}>
          {knowledgeEntityLabels.closure.fr}
        </h1>
        <div className="sub">
          Capturer les décisions, publier le rapport de mission, archiver l’espace. Mission {missionId}.{' '}
          <span className="v">· {knowledgeEntityLabels.closure.en}</span>
        </div>
      </div>

      <div role="status" aria-live="polite">
        {phase === 'loading' && (
          <div aria-busy="true">
            <Skeleton lines={1} variant="row" label="Chargement de l’espace de clôture" />
            <div className="mt-4 grid grid-cols-1 gap-5 lg:grid-cols-[1.5fr_1fr]">
              <div className="card">
                <Skeleton lines={4} />
              </div>
              <div className="card">
                <Skeleton lines={4} />
              </div>
            </div>
          </div>
        )}

        {phase === 'forbidden' && (
          <PermissionDeniedState
            title="Accès non disponible"
            description="Votre profil ne donne pas accès à la clôture de cette mission. Un rapport non publié reste restreint (R-ACC-06)."
            action={{ label: 'Revenir à la mission', onClick: () => onBack?.() }}
          />
        )}

        {phase === 'error' && (
          <div className="card">
            <ErrorState
              title="Impossible de charger la clôture"
              description="Une erreur est survenue. Votre saisie n’est pas perdue, vous pouvez réessayer."
              action={{ label: 'Réessayer', onClick: () => void load() }}
            />
          </div>
        )}
      </div>

      {phase === 'ready' && (
        <ClosureBody
          api={api}
          missionId={missionId}
          capabilities={capabilities}
          report={report}
          decisions={decisions}
          archived={archived}
          archive={archive}
          onDecisionCaptured={(d) => setDecisions((prev) => [d, ...prev])}
          onReportChanged={setReport}
          onArchived={(a) => {
            setArchived(true);
            setArchive(a);
          }}
          onBack={onBack}
        />
      )}
    </section>
  );
}

export interface ClosureBodyProps {
  api: KnowledgeApi;
  missionId: string;
  capabilities: ClosureCapabilities;
  report: MissionReportView | null;
  decisions: DecisionRecordView[];
  archived: boolean;
  archive: ArchivedMissionView | null;
  onDecisionCaptured: (decision: DecisionRecordView) => void;
  onReportChanged: (report: MissionReportView) => void;
  onArchived: (archive: ArchivedMissionView) => void;
  onBack?: () => void;
}

export function ClosureBody(props: ClosureBodyProps) {
  const conf = props.report ? confidentialityLabel(props.report.confidentiality) : null;
  return (
    <>
      {/* Bandeau de confidentialité de la mission (masqué si Interne — R5). */}
      {conf && conf.tone !== 'none' && (
        <div className="-mx-7 mb-2">
          <ConfidentialityBanner level={CONF_LEVEL[conf.tone]} en={conf.en} />
        </div>
      )}
      <div className="grid grid-cols-1 items-start gap-5 lg:grid-cols-[1.5fr_1fr]">
        {/* Colonne principale — Décisions & outcomes */}
        <DecisionsBlock {...props} />

        {/* Colonne droite — Rapport + Archivage */}
        <div className="flex flex-col gap-5">
          <ReportBlock {...props} />
          <ArchiveBlock {...props} />
        </div>
      </div>
      {props.onBack && (
        <div className="mt-5">
          <button type="button" className="btn ghost" onClick={props.onBack}>
            ← Revenir à la mission
          </button>
        </div>
      )}
    </>
  );
}

// ================================================================================================
//  BLOC 1 — Décisions & outcomes (US-070)
// ================================================================================================
function DecisionsBlock({ api, missionId, capabilities, decisions, onDecisionCaptured }: ClosureBodyProps) {
  const [type, setType] = useState<DecisionTypeCode>('Decision');
  const [description, setDescription] = useState('');
  const [owner, setOwner] = useState('');
  const [dueDate, setDueDate] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [receipt, setReceipt] = useState<string | null>(null);

  const capture = async () => {
    setError(null);
    if (description.trim().length === 0) {
      setError('Saisissez une description avant d’enregistrer la décision.');
      return;
    }
    const payload: CaptureDecisionPayload = {
      type,
      description: description.trim(),
      owner: owner.trim() || undefined,
      dueDate: dueDate ? new Date(dueDate).toISOString() : undefined,
    };
    setBusy(true);
    const result = await api.captureDecision(missionId, payload);
    setBusy(false);
    switch (result.kind) {
      case 'ok':
        setReceipt(result.value.decisionRecordId);
        onDecisionCaptured(result.value);
        setDescription('');
        setOwner('');
        setDueDate('');
        break;
      case 'invalid':
        setError(result.message ?? 'Décision invalide.');
        break;
      case 'forbidden':
        setError('Votre profil n’est pas autorisé à capturer une décision sur cette mission.');
        break;
      default:
        setError('L’enregistrement a échoué. Votre saisie est conservée, réessayez.');
    }
  };

  return (
    <section className="card" aria-labelledby="decisions-title">
      <div className="sectionhead">
        <h2 id="decisions-title" title={knowledgeEntityLabels.decisions.en}>
          {knowledgeEntityLabels.decisions.fr} <span className="font-normal text-ink-soft">· {knowledgeEntityLabels.decisions.en}</span>
        </h2>
      </div>

      {receipt && (
        <div role="status" aria-live="polite" className="mb-3 rounded-m border border-success bg-success-bg p-3 text-[13px] text-success">
          <strong>Décision enregistrée.</strong> Référence {receipt}. Elle est tracée avec son auteur et sa date (R-DEC-01).
        </div>
      )}

      {/* Formulaire de capture (P03/P05) — R5 : non rendu sinon. */}
      {capabilities.canCapture && (
        <form
          className="mb-4 flex flex-col gap-3 rounded-m border border-stroke bg-canvas p-4"
          onSubmit={(e) => {
            e.preventDefault();
            void capture();
          }}
        >
          <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
            <Field label="Type de décision" required>
              {({ controlId }) => (
                <select
                  id={controlId}
                  className="select"
                  value={type}
                  disabled={busy}
                  onChange={(e) => setType(e.target.value as DecisionTypeCode)}
                  aria-label="Type de décision"
                >
                  {decisionTypeOptions.map((code) => {
                    const l = decisionTypeLabel(code);
                    return (
                      <option key={code} value={code}>
                        {l.fr} · {l.en}
                      </option>
                    );
                  })}
                </select>
              )}
            </Field>
            <Field label={`${knowledgeEntityLabels.owner.fr} (optionnel · ${knowledgeEntityLabels.owner.en})`}>
              {({ controlId }) => (
                <Input id={controlId} value={owner} disabled={busy} onChange={(e) => setOwner(e.target.value)} placeholder="Nom / rôle" />
              )}
            </Field>
          </div>
          <Field label="Description" required hint="Contenu neutralisé côté serveur (SEC-REQ-19)." error={error ?? undefined}>
            {({ controlId, describedBy }) => (
              <Textarea
                id={controlId}
                aria-describedby={describedBy}
                value={description}
                disabled={busy}
                onChange={(e) => setDescription(e.target.value)}
                placeholder="Engagement pris, décision actée ou action de suivi…"
                style={{ minHeight: 90 }}
              />
            )}
          </Field>
          <Field label={`${knowledgeEntityLabels.dueDate.fr} (optionnel · ${knowledgeEntityLabels.dueDate.en})`}>
            {({ controlId }) => (
              <Input id={controlId} type="date" value={dueDate} disabled={busy} onChange={(e) => setDueDate(e.target.value)} className="max-w-[220px]" />
            )}
          </Field>
          <div className="flex justify-end">
            <button type="submit" className="btn primary" disabled={busy}>
              Ajouter une décision
            </button>
          </div>
        </form>
      )}

      {decisions.length === 0 ? (
        <div className="empty" role="status">
          <span className="ill" aria-hidden="true">
            ∅
          </span>
          <h4>Aucune décision capturée pour l’instant</h4>
          <p>
            {capabilities.canCapture
              ? 'Capturez les engagements, décisions et actions de suivi de la mission pour remplacer les échanges informels.'
              : 'Les décisions capturées apparaîtront ici.'}
          </p>
        </div>
      ) : (
        <div className="card !p-1.5 !shadow-none">
          <table>
            <caption className="v px-3 py-2 text-left">Chaque décision affiche auteur + date (R-DEC-01)</caption>
            <thead>
              <tr>
                <th scope="col">Type</th>
                <th scope="col">Description</th>
                <th scope="col">Responsable</th>
                <th scope="col">Capturée par</th>
              </tr>
            </thead>
            <tbody>
              {decisions.map((d) => {
                const t = decisionTypeLabel(d.type);
                return (
                  <tr key={d.decisionRecordId}>
                    <td>
                      <StatusBadge tone={DECISION_TONE[t.tone]} en={t.en}>
                        {t.fr}
                      </StatusBadge>
                    </td>
                    <td>{d.description}</td>
                    <td className="v">
                      {d.owner || '—'}
                      {d.dueDate ? (
                        <span aria-label={`${knowledgeEntityLabels.dueDate.fr} (${knowledgeEntityLabels.dueDate.en})`}>
                          {' '}· éch. <time dateTime={d.dueDate}>{fmtDate(d.dueDate)}</time>
                        </span>
                      ) : null}
                    </td>
                    <td>
                      <span aria-label="Tracé par (auteur / date), R-DEC-01">
                        {d.capturedBy} · <time dateTime={d.capturedAt}>{fmtDateTime(d.capturedAt)}</time>
                      </span>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}

// ================================================================================================
//  BLOC 2 — Rapport de mission (US-071 enrichir + US-072 publier/dépublier)
// ================================================================================================
function ReportBlock({ api, missionId, capabilities, report, onReportChanged }: ClosureBodyProps) {
  const [editing, setEditing] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [confirmPublish, setConfirmPublish] = useState(false);

  if (!report) {
    return (
      <section className="card" aria-labelledby="report-title">
        <div className="sectionhead">
          <h2 id="report-title" className="!text-base">
            {knowledgeEntityLabels.missionReport.fr} <span className="font-normal text-ink-soft">· {knowledgeEntityLabels.missionReport.en}</span>
          </h2>
        </div>
        <div className="rounded-m border border-info bg-info-bg p-3 text-[13px] text-info" role="note">
          <strong>Rapport indisponible.</strong> Aucun rapport de mission n’est accessible pour cette mission.
        </div>
      </section>
    );
  }

  const life = reportLifecycleLabel(report.lifecycle);
  const pub = publicationStatusLabel(report.publicationStatus);
  const conf = confidentialityLabel(report.confidentiality);
  const isPublished = report.publicationStatus === 'Published';
  const canPublishNow = report.lifecycle === 'Enriched' && !isPublished;

  const enrich = async (payload: EnrichReportPayload) => {
    setError(null);
    setBusy(true);
    const result = await api.enrichReport(missionId, payload);
    setBusy(false);
    switch (result.kind) {
      case 'ok':
        onReportChanged(result.value);
        setEditing(false);
        setNotice('Rapport de mission enrichi.');
        break;
      case 'invalid':
        setError(result.message ?? 'Métadonnées invalides.');
        break;
      case 'conflict':
        setError(result.message ?? 'Un rapport publié doit être dépublié avant enrichissement.');
        break;
      case 'forbidden':
        setError('Votre profil n’est pas autorisé à enrichir ce rapport.');
        break;
      default:
        setError('L’enregistrement a échoué. Votre saisie est conservée, réessayez.');
    }
  };

  const changePublication = async (publish: boolean) => {
    setError(null);
    setConfirmPublish(false);
    setBusy(true);
    const result = publish ? await api.publishReport(report.reportId) : await api.unpublishReport(report.reportId);
    setBusy(false);
    switch (result.kind) {
      case 'ok':
        onReportChanged(result.value);
        setNotice(publish ? 'Rapport de mission publié (org-wide).' : 'Rapport de mission dépublié (visibilité retirée).');
        break;
      case 'conflict':
        setError(result.message ?? 'Transition impossible dans l’état courant.');
        break;
      case 'forbidden':
        setError('Seul un administrateur DataDoc peut publier ou dépublier ce rapport.');
        break;
      default:
        setError('La transition a échoué sans état incohérent. Vous pouvez réessayer.');
    }
  };

  return (
    <section className="card" aria-labelledby="report-title">
      <div className="sectionhead">
        <h2 id="report-title" className="!text-base" title={knowledgeEntityLabels.missionReport.en}>
          {knowledgeEntityLabels.missionReport.fr} <span className="font-normal text-ink-soft">· {knowledgeEntityLabels.missionReport.en}</span>
        </h2>
      </div>

      {/* Aperçu du brouillon pré-généré (métadonnées NON nominatives — modèle BC-06). */}
      {report.isEmpty ? (
        <div className="rounded-m border border-info bg-info-bg p-3 text-[13px] text-info" role="note">
          <strong>Rapport non encore enrichi.</strong>{' '}
          {capabilities.canEnrich
            ? 'Renseignez les métadonnées de l’événement pour enrichir le rapport (sans donnée nominative).'
            : 'Le rapport sera enrichi par l’Advisor / DSG.'}
        </div>
      ) : (
        <div className="rounded-m border border-stroke bg-surface-alt p-4 text-center text-ink-soft">
          <div className="font-semibold text-ink">{report.eventTitle ?? '—'}</div>
          <div className="v mt-1">
            {[report.location, report.country].filter(Boolean).join(', ') || '—'} · {report.peopleCount} participant
            {report.peopleCount > 1 ? 's' : ''} (par catégorie, sans nominatif)
          </div>
        </div>
      )}

      <div className="my-4 flex flex-col gap-2">
        <div className="flex items-center justify-between text-[13px]">
          <span className="text-ink-soft">État éditorial</span>
          <StatusBadge tone="neutral" en={life.en}>
            {life.fr}
          </StatusBadge>
        </div>
        <div className="flex items-center justify-between text-[13px]">
          <span className="text-ink-soft">Statut de publication</span>
          <StatusBadge tone={pub.tone === 'success' ? 'success' : 'neutral'} en={pub.en}>
            {isPublished ? <span aria-hidden="true">✓ </span> : null}
            {pub.fr}
          </StatusBadge>
        </div>
      </div>

      {conf.tone !== 'none' && (
        <div className="mb-3 rounded-m border border-warning bg-warning-bg p-3 text-[13px] text-warning" role="note">
          <strong>{conf.fr}.</strong> Ce rapport porte un niveau de confidentialité — cohérence à vérifier avant diffusion org-wide.
        </div>
      )}

      {notice && (
        <div role="status" aria-live="polite" className="mb-3 rounded-m border border-success bg-success-bg p-3 text-[13px] text-success">
          {notice}
        </div>
      )}

      {error && (
        <div className="mb-3 errorstate !py-3 !text-left" role="alert">
          <p className="!m-0 text-danger">{error}</p>
        </div>
      )}

      <div className="flex flex-col gap-2.5">
        {/* Enrichissement (US-071) — P03 uniquement, interdit tant que publié. */}
        {capabilities.canEnrich && !isPublished && !editing && (
          <button type="button" className="btn w-full justify-center" disabled={busy} onClick={() => setEditing(true)}>
            {report.isEmpty ? 'Enrichir le rapport' : 'Modifier les métadonnées'} <span className="v">(P03)</span>
          </button>
        )}

        {/* Publication (US-072) — RÉSERVÉ P07 : non rendu pour les autres rôles (R-REP-03, R5). */}
        {capabilities.canPublish && !isPublished && (
          <>
            <button
              type="button"
              className="btn primary w-full justify-center"
              disabled={busy || !canPublishNow}
              onClick={() => setConfirmPublish(true)}
            >
              Publier (org-wide) <span className="v">(P07)</span>
            </button>
            {!canPublishNow && <p className="m-0 text-xs text-ink-soft">Le rapport doit être enrichi avant publication.</p>}
            <p className="m-0 flex items-start gap-1.5 text-xs text-ink-soft">
              <span aria-hidden="true">ⓘ</span>
              <span>
                La publication rend le rapport <b>visible org-wide</b> (R-REP-02) ; action <b>réversible</b> et confirmée.
              </span>
            </p>
          </>
        )}

        {/* Dépublication (US-072) — réversible, P07. */}
        {capabilities.canPublish && isPublished && (
          <button type="button" className="btn w-full justify-center" disabled={busy} onClick={() => void changePublication(false)}>
            Dépublier
          </button>
        )}
      </div>

      {editing && (
        <div className="mt-3">
          <EnrichForm report={report} busy={busy} onCancel={() => setEditing(false)} onSubmit={enrich} />
        </div>
      )}

      {/* Confirmation de publication org-wide (portée large, réversible) — Dialog fondation (focus piégé, Échap). */}
      <Dialog
        open={confirmPublish}
        onClose={() => setConfirmPublish(false)}
        title="Publier le rapport (org-wide) ?"
        footer={
          <>
            <button type="button" className="btn ghost" disabled={busy} onClick={() => setConfirmPublish(false)}>
              Annuler
            </button>
            <button type="button" className="btn primary" disabled={busy} onClick={() => void changePublication(true)}>
              Confirmer la publication
            </button>
          </>
        }
      >
        <p className="m-0">
          Ce rapport de mission deviendra <b>visible par toute l’organisation</b> (R-REP-02). Cette action est{' '}
          <b>réversible</b> : vous pourrez le dépublier ensuite. Elle sera journalisée.
        </p>
      </Dialog>
    </section>
  );
}

function EnrichForm({
  report,
  busy,
  onCancel,
  onSubmit,
}: {
  report: MissionReportView;
  busy: boolean;
  onCancel: () => void;
  onSubmit: (payload: EnrichReportPayload) => void;
}) {
  const [eventTitle, setEventTitle] = useState(report.eventTitle ?? '');
  const [location, setLocation] = useState(report.location ?? '');
  const [country, setCountry] = useState(report.country ?? '');
  const [startDate, setStartDate] = useState('');
  const [endDate, setEndDate] = useState('');
  const [people, setPeople] = useState<{ category: string; title: string; organisation: string }[]>([]);
  const [pCat, setPCat] = useState('');
  const [pTitle, setPTitle] = useState('');
  const [pOrg, setPOrg] = useState('');

  const addPerson = () => {
    if (!pCat.trim() || !pTitle.trim() || !pOrg.trim()) return;
    setPeople((prev) => [...prev, { category: pCat.trim(), title: pTitle.trim(), organisation: pOrg.trim() }]);
    setPCat('');
    setPTitle('');
    setPOrg('');
  };

  const submit = () => {
    onSubmit({
      eventTitle: eventTitle.trim(),
      location: location.trim(),
      country: country.trim(),
      startDate: startDate ? new Date(startDate).toISOString() : '',
      endDate: endDate ? new Date(endDate).toISOString() : '',
      people,
    });
  };

  return (
    <div className="flex flex-col gap-3 rounded-m border border-stroke p-4">
      <p className="m-0 text-xs text-ink-soft">
        Métadonnées non nominatives uniquement — aucun nom/prénom (minimisation RGPD, SEC-REQ-14).
      </p>
      <Field label="Titre de l’événement" required>
        {({ controlId }) => (
          <Input id={controlId} value={eventTitle} disabled={busy} onChange={(e) => setEventTitle(e.target.value)} aria-label="Titre de l’événement (Event title)" />
        )}
      </Field>
      <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
        <Field label="Date de début" required>
          {({ controlId }) => (
            <Input id={controlId} type="date" value={startDate} disabled={busy} onChange={(e) => setStartDate(e.target.value)} aria-label="Date de début (Start date)" />
          )}
        </Field>
        <Field label="Date de fin" required>
          {({ controlId }) => (
            <Input id={controlId} type="date" value={endDate} disabled={busy} onChange={(e) => setEndDate(e.target.value)} aria-label="Date de fin (End date)" />
          )}
        </Field>
      </div>
      <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
        <Field label="Lieu" required>
          {({ controlId }) => (
            <Input id={controlId} value={location} disabled={busy} onChange={(e) => setLocation(e.target.value)} aria-label="Lieu (Location)" />
          )}
        </Field>
        <Field label="Pays" required>
          {({ controlId }) => (
            <Input id={controlId} value={country} disabled={busy} onChange={(e) => setCountry(e.target.value)} aria-label="Pays (Country)" />
          )}
        </Field>
      </div>

      <fieldset className="rounded-m border border-stroke p-3">
        <legend className="text-xs text-ink-soft">Personnes (catégorie / titre / organisation — sans nominatif)</legend>
        {people.length > 0 && (
          <ul aria-label="Personnes décrites" className="m-0 mb-2 flex flex-wrap gap-1.5 p-0">
            {people.map((p, i) => (
              <li key={`${p.category}-${i}`}>
                <StatusBadge tone="info">
                  {p.category} · {p.title} · {p.organisation}
                </StatusBadge>
              </li>
            ))}
          </ul>
        )}
        <div className="flex flex-wrap items-end gap-2">
          <Field label="Catégorie">
            {({ controlId }) => (
              <Input id={controlId} value={pCat} disabled={busy} onChange={(e) => setPCat(e.target.value)} aria-label="Catégorie de la personne" className="min-w-[140px]" />
            )}
          </Field>
          <Field label="Titre">
            {({ controlId }) => (
              <Input id={controlId} value={pTitle} disabled={busy} onChange={(e) => setPTitle(e.target.value)} aria-label="Titre de la personne" className="min-w-[140px]" />
            )}
          </Field>
          <Field label="Organisation">
            {({ controlId }) => (
              <Input id={controlId} value={pOrg} disabled={busy} onChange={(e) => setPOrg(e.target.value)} aria-label="Organisation de la personne" className="min-w-[140px]" />
            )}
          </Field>
          <button type="button" className="btn" disabled={busy} onClick={addPerson}>
            Ajouter
          </button>
        </div>
      </fieldset>

      <div className="flex gap-2">
        <button type="button" className="btn primary" disabled={busy} onClick={submit}>
          Enregistrer le rapport
        </button>
        <button type="button" className="btn ghost" disabled={busy} onClick={onCancel}>
          Annuler
        </button>
      </div>
    </div>
  );
}

// ================================================================================================
//  BLOC 3 — Archivage (US-073)
// ================================================================================================
function ArchiveBlock({ api, missionId, capabilities, report, archived, archive, onArchived }: ClosureBodyProps) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [confirm, setConfirm] = useState(false);

  const doArchive = async () => {
    setError(null);
    setConfirm(false);
    setBusy(true);
    const result = await api.archiveMission(missionId);
    setBusy(false);
    switch (result.kind) {
      case 'ok':
        onArchived(result.value);
        break;
      case 'conflict':
        setError(result.message ?? 'Archivage impossible : la mission doit être réalisée et disposer d’un rapport.');
        break;
      case 'forbidden':
        setError('Votre profil n’est pas autorisé à archiver cette mission.');
        break;
      default:
        setError('L’archivage a échoué sans créer d’archive partielle. Vous pouvez réessayer.');
    }
  };

  // Garde R-ARC-01 côté UI : un report doit exister. La condition « mission Executed » est vérifiée serveur.
  const reportExists = report !== null;

  return (
    <section className="card border-l-4 border-l-danger" aria-labelledby="archive-title">
      <div className="sectionhead">
        <h2 id="archive-title" className="!text-base" title={knowledgeEntityLabels.archivedMission.en}>
          Archivage <span className="font-normal text-ink-soft">· {knowledgeEntityLabels.archivedMission.en}</span>
        </h2>
      </div>

      {archived ? (
        <div role="status" className="rounded-m border border-success bg-success-bg p-3 text-[13px] text-success">
          <strong>Mission archivée.</strong>{' '}
          <span aria-label={`${knowledgeEntityLabels.archivedMission.fr} (${knowledgeEntityLabels.archivedMission.en})`}>
            Archive préservante (source of record){archive ? `, réf. ${archive.archiveId}` : ''} — rétention {archive?.retentionYears ?? 10} ans
            (DEC-0022). Le contenu de l’archive est immuable (R-ARC-02).
          </span>
        </div>
      ) : (
        <>
          <p className="m-0 mb-3.5 text-[13px] text-ink-soft">
            L’archivage fige l’espace de mission et le rend accessible <b>en lecture seule</b> (préservant, R-ARC-02).
            Rétention 10 ans (DEC-0022).
          </p>

          {error && (
            <div className="mb-3 errorstate !py-3 !text-left" role="alert">
              <p className="!m-0 text-danger">{error}</p>
            </div>
          )}

          {capabilities.canArchive ? (
            <>
              {!reportExists && (
                <p className="m-0 text-xs text-ink-soft">
                  Archivage possible uniquement après réalisation de la mission et existence d’un rapport de mission (R-ARC-01).
                </p>
              )}
              {reportExists && (
                <>
                  <button type="button" className="btn danger w-full justify-center" disabled={busy} onClick={() => setConfirm(true)}>
                    Archiver la mission
                  </button>
                  <p className="m-0 mt-2 flex items-start gap-1.5 text-xs text-ink-soft">
                    <span aria-hidden="true">✓</span>
                    <span>
                      Conditions remplies : mission <b>Réalisée</b> et rapport existant (R-ARC-01).
                    </span>
                  </p>
                </>
              )}
            </>
          ) : (
            <p className="m-0 text-xs text-ink-soft">
              L’archivage est réservé à l’Advisor / DSG et à l’administrateur DataDoc.
            </p>
          )}
        </>
      )}

      {/* Confirmation d'archivage (préservant, non modifiable) — Dialog fondation. */}
      <Dialog
        open={confirm}
        onClose={() => setConfirm(false)}
        title="Archiver la mission ?"
        footer={
          <>
            <button type="button" className="btn ghost" disabled={busy} onClick={() => setConfirm(false)}>
              Annuler
            </button>
            <button type="button" className="btn primary" disabled={busy} onClick={() => void doArchive()}>
              Confirmer l’archivage
            </button>
          </>
        }
      >
        <p className="m-0">
          L’archive sera <b>préservante</b> (lecture seule, non modifiable — R-ARC-02), avec une rétention de 10 ans
          (DEC-0022). Confirmer l’archivage de cette mission ?
        </p>
      </Dialog>
    </section>
  );
}
