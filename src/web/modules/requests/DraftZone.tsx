// BC-03 · US-032 (compléter & soumettre) + US-033 (déclarer « No Inputs Intended ») — Draft Zone.
//
// REFONTE UI (ADR-024, patron du pilote MissionWorkspace) : plus aucun @fluentui/react-components —
// l'écran ASSEMBLE la FONDATION reskinnée (Field/Input/Textarea, Skeleton/ErrorState/
// PermissionDeniedState, StatusBadge, ConfidentialityBanner) + les classes de la couche partagée
// (`.card .btn .chip .field`). Cible visuelle : livrables/02-ui/prototypes/espace-contribution-draftzone.html
// (éditeur + brief latéral + suivi de contribution).
//
// Vue Department (contributeur P04), accessible via le Request Centre. Cloisonnement CÔTÉ SERVEUR
// (R-INP-06) : un accès direct hors périmètre renvoie un 404 NEUTRE (non-divulgation, AB-01) — rendu
// comme « demande non assignée », indistinguable d'une inexistence. Couverture d'états (R2) :
// Chargement (skeleton) / Succès (accusé de réception RUX2, `role="status"` immédiat) / Erreur (reprise,
// brouillon conservé) / Permission refusée. Borne de 5 sujets (R-CON) côté client EN PLUS du serveur.

import { useCallback, useEffect, useRef, useState } from 'react';
import {
  ConfidentialityBanner,
  ErrorState,
  Field,
  Input,
  PermissionDeniedState,
  SafeLink,
  Skeleton,
  StatusBadge,
  Textarea,
  type ConfidentialityLevel,
  type StatusTone,
} from '../../src/foundation';
import type { RequestLineView, RequestsApi, SubmitContributionPayload } from './requestsApi';
import { confidentialityLabel, draftStatusLabel, requestsEntityLabels } from './requestsLabels';
import {
  CONTRIBUTION_ACCEPT_ATTRIBUTE,
  precheckContributionUpload,
} from './contributionUploadValidation';

type ViewState = 'loading' | 'ready' | 'notfound' | 'forbidden' | 'error';
const MAX_TOPICS = 5;

/** Pièce jointe retenue côté client (référence logique ; le binaire est scanné serveur avant stockage). */
export type PickedAttachment = { filename: string; contentType: string; sizeBytes: number; contentRef: string };

const CONF_LEVEL: Record<string, ConfidentialityLevel> = {
  none: 'public',
  confidential: 'confidential',
  highly: 'highly',
};

export interface DraftZoneProps {
  api: RequestsApi;
  draftId: string;
  /** Rôle contributeur Department (P04) : conditionne l'affichage des actions (R5). */
  canContribute: boolean;
  onBack?: () => void;
}

export function DraftZone({ api, draftId, canContribute, onBack }: DraftZoneProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [draft, setDraft] = useState<RequestLineView | null>(null);
  const abortRef = useRef<AbortController | null>(null);

  // Éditeur de contribution (US-032).
  const [content, setContent] = useState('');
  const [topicDraft, setTopicDraft] = useState('');
  const [topics, setTopics] = useState<string[]>([]);
  const [topicNotice, setTopicNotice] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);
  const [receipt, setReceipt] = useState<string | null>(null);
  // US-046 : lien/chemin fichier saisi + lien renvoyé par l'accusé (affiché en lien ouvrable sûr).
  const [sourceLink, setSourceLink] = useState('');
  const [receiptLink, setReceiptLink] = useState<string | null>(null);
  const [confirmNoInputs, setConfirmNoInputs] = useState(false);
  // Pièces jointes (US-032, R-AUDIT-05) + brouillon serveur.
  const [attachments, setAttachments] = useState<PickedAttachment[]>([]);
  const [attachmentError, setAttachmentError] = useState<string | null>(null);
  const [dragging, setDragging] = useState(false);
  const [saveNotice, setSaveNotice] = useState<string | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setState('loading');
    const result = await api.getMyDraft(draftId, controller.signal);
    if (controller.signal.aborted) return;
    switch (result.kind) {
      case 'ok':
        setDraft(result.value);
        // US-032 : restitue le brouillon serveur (contenu + sujets) à la réouverture — pas de re-saisie.
        setContent(result.value.workingContent ?? '');
        setTopics(result.value.proposedTopics ?? []);
        setState('ready');
        break;
      case 'notfound':
        setState('notfound');
        break;
      case 'forbidden':
        setState('forbidden');
        break;
      default:
        setState('error');
    }
  }, [api, draftId]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  const addTopic = () => {
    const value = topicDraft.trim();
    if (value.length === 0) return;
    if (topics.length >= MAX_TOPICS) {
      setTopicNotice(`Limite de ${MAX_TOPICS} sujets atteinte.`);
      return;
    }
    setTopics((prev) => [...prev, value]);
    setTopicDraft('');
    setTopicNotice(null);
  };

  // US-032 : pré-validation CLIENT des fichiers (type/extension/taille). Un fichier refusé n'efface PAS la
  // saisie (brouillon conservé) : on affiche un message actionnable (role="alert" côté rendu) et on ignore
  // le seul fichier fautif. Le serveur revérifie tout avant stockage (SEC-REQ-20).
  const addFiles = useCallback((files: FileList) => {
    setAttachmentError(null);
    const accepted: PickedAttachment[] = [];
    const rejected: string[] = [];
    for (const file of Array.from(files)) {
      const check = precheckContributionUpload(file);
      if (check.ok) {
        accepted.push({
          filename: file.name,
          contentType: check.contentType,
          sizeBytes: file.size,
          // Canal binaire multipart différé (comme US-042) : référence logique, le serveur scanne le contenu.
          contentRef: `upload://${file.name}`,
        });
      } else {
        rejected.push(`${file.name} — ${check.message}`);
      }
    }
    if (accepted.length > 0) setAttachments((prev) => [...prev, ...accepted]);
    if (rejected.length > 0) setAttachmentError(rejected.join(' '));
  }, []);

  const removeAttachment = (index: number) =>
    setAttachments((prev) => prev.filter((_, i) => i !== index));

  const saveDraft = async () => {
    setActionError(null);
    setSaveNotice(null);
    setBusy(true);
    const result = await api.saveDraft({ draftId, content: content.trim() || undefined, proposedTopics: topics });
    setBusy(false);
    switch (result.kind) {
      case 'ok':
        setSaveNotice('Brouillon enregistré. Vous pourrez le reprendre plus tard.');
        break;
      case 'conflict':
        setActionError(result.message ?? 'Le brouillon ne peut être enregistré que sur une demande en attente.');
        break;
      case 'forbidden':
        setState('forbidden');
        break;
      case 'notfound':
        setState('notfound');
        break;
      default:
        setActionError('L’enregistrement du brouillon a échoué. Votre saisie est conservée, réessayez.');
    }
  };

  const submit = async () => {
    setActionError(null);
    // IM5 : une contribution est recevable dès qu'elle porte AU MOINS UN input parmi
    // { contenu, pièce(s) jointe(s), lien source }. Un lien source seul suffit (aligné sur la garde serveur).
    if (content.trim().length === 0 && attachments.length === 0 && sourceLink.trim().length === 0) {
      setActionError('Saisissez du contenu, joignez un fichier ou indiquez un lien source avant de soumettre.');
      return;
    }
    const payload: SubmitContributionPayload = {
      draftId,
      inlineContent: content.trim() || undefined,
      proposedTopics: topics,
      attachmentRefs: attachments.length > 0 ? attachments : undefined,
      // US-046 : lien/chemin fichier optionnel — validé/refusé côté serveur (liste blanche de schémas).
      sourceFileLink: sourceLink.trim() || undefined,
    };
    setBusy(true);
    const result = await api.submitContribution(payload);
    setBusy(false);
    switch (result.kind) {
      case 'ok':
        setReceipt(result.value.contributionId);
        setReceiptLink(result.value.sourceFileLink ?? null);
        setDraft((d) => (d ? { ...d, status: 'Submitted' } : d));
        setState('ready');
        break;
      case 'invalid':
        setActionError(result.message ?? 'Contribution invalide.');
        break;
      case 'conflict':
        setActionError(result.message ?? 'Cette contribution a déjà été soumise.');
        break;
      case 'forbidden':
        setState('forbidden');
        break;
      case 'notfound':
        setState('notfound');
        break;
      default:
        setActionError('La soumission a échoué. Votre brouillon est conservé, réessayez.');
    }
  };

  const declareNoInputs = async () => {
    setActionError(null);
    setBusy(true);
    const result = await api.declareNoInputs(draftId);
    setBusy(false);
    setConfirmNoInputs(false);
    switch (result.kind) {
      case 'ok':
        setDraft((d) => (d ? { ...d, status: 'NoInputsIntended' } : d));
        break;
      case 'conflict':
        setActionError(result.message ?? 'Déclaration possible uniquement depuis une demande en attente.');
        break;
      case 'forbidden':
        setState('forbidden');
        break;
      case 'notfound':
        setState('notfound');
        break;
      default:
        setActionError('La déclaration a échoué. Vous pouvez réessayer.');
    }
  };

  const conf = draft ? confidentialityLabel(draft.classification) : null;

  return (
    <section aria-labelledby="draftzone-title" lang="fr">
      {state === 'ready' && conf && conf.tone !== 'none' ? (
        <div className="-mx-7 mb-2">
          <ConfidentialityBanner level={CONF_LEVEL[conf.tone] ?? 'public'} en={conf.en} />
        </div>
      ) : null}

      <div className="crumb">
        <a href="#/request-centre">Request Centre</a> › <a href="#/request-centre">Mes demandes</a> › {requestsEntityLabels.draftZone.fr}
      </div>

      <div className="pagehead pagehead-row">
        <div>
          <h1 id="draftzone-title" title={requestsEntityLabels.draftZone.en}>
            {requestsEntityLabels.draftZone.fr}
          </h1>
          <p className="sub">Rédigez ou déposez votre contribution, puis soumettez-la. Vous recevrez un accusé immédiat.</p>
        </div>
      </div>

      <div role="status" aria-live="polite">
        {state === 'loading' ? <Skeleton lines={3} variant="row" label="Chargement de la demande" /> : null}
        {state === 'notfound' ? (
          <PermissionDeniedState
            title="Cette demande ne vous est pas assignée"
            description="Elle n’existe pas ou ne relève pas de votre Direction. Le serveur reste l’autorité."
            action={{ label: 'Revenir à mes demandes', onClick: () => onBack?.() }}
          />
        ) : null}
        {state === 'forbidden' ? (
          <PermissionDeniedState
            title="Accès non disponible"
            description="Votre profil ne donne pas accès à cette zone de contribution."
            action={{ label: 'Revenir', onClick: () => onBack?.() }}
          />
        ) : null}
        {state === 'error' ? (
          <ErrorState
            title="Impossible de charger la demande"
            description="Une erreur est survenue. Vous pouvez réessayer."
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        ) : null}
      </div>

      {state === 'ready' && draft ? (
        <DraftBody
          draft={draft}
          canContribute={canContribute}
          content={content}
          onContent={setContent}
          topicDraft={topicDraft}
          onTopicDraft={setTopicDraft}
          topics={topics}
          onAddTopic={addTopic}
          onRemoveTopic={(i) => setTopics((prev) => prev.filter((_, idx) => idx !== i))}
          topicNotice={topicNotice}
          busy={busy}
          actionError={actionError}
          receipt={receipt}
          sourceLink={sourceLink}
          onSourceLink={setSourceLink}
          receiptLink={receiptLink}
          confirmNoInputs={confirmNoInputs}
          onAskNoInputs={() => setConfirmNoInputs(true)}
          onCancelNoInputs={() => setConfirmNoInputs(false)}
          onDeclareNoInputs={() => void declareNoInputs()}
          onSubmit={() => void submit()}
          attachments={attachments}
          attachmentError={attachmentError}
          dragging={dragging}
          onSetDragging={setDragging}
          onAddFiles={addFiles}
          onRemoveAttachment={removeAttachment}
          onSaveDraft={() => void saveDraft()}
          saveNotice={saveNotice}
          onBack={onBack}
        />
      ) : null}
    </section>
  );
}

interface DraftBodyProps {
  draft: RequestLineView;
  canContribute: boolean;
  content: string;
  onContent: (v: string) => void;
  topicDraft: string;
  onTopicDraft: (v: string) => void;
  topics: string[];
  onAddTopic: () => void;
  onRemoveTopic: (index: number) => void;
  topicNotice: string | null;
  busy: boolean;
  actionError: string | null;
  receipt: string | null;
  // US-046 : lien/chemin fichier saisi + lien confirmé par l'accusé (optionnels pour compat des tests SSR).
  sourceLink?: string;
  onSourceLink?: (v: string) => void;
  receiptLink?: string | null;
  confirmNoInputs: boolean;
  onAskNoInputs: () => void;
  onCancelNoInputs: () => void;
  onDeclareNoInputs: () => void;
  onSubmit: () => void;
  // US-032 (R-AUDIT-05) : pièces jointes + brouillon serveur. Optionnels pour compat des tests SSR existants.
  attachments?: PickedAttachment[];
  attachmentError?: string | null;
  dragging?: boolean;
  onSetDragging?: (v: boolean) => void;
  onAddFiles?: (files: FileList) => void;
  onRemoveAttachment?: (index: number) => void;
  onSaveDraft?: () => void;
  saveNotice?: string | null;
  onBack?: () => void;
}

export function DraftBody(props: DraftBodyProps) {
  const { draft } = props;
  const status = draftStatusLabel(draft.status);
  const conf = confidentialityLabel(draft.classification);
  const dateFmt = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium' });
  const isPending = draft.status === 'Pending' || draft.status === 'Overdue';
  const isSubmitted = draft.status === 'Submitted';
  const isClosed = draft.status === 'NoInputsIntended' || draft.status === 'CancelledByDataDoc';
  const submitted = isSubmitted || Boolean(props.receipt);
  const attachments = props.attachments ?? [];
  // US-034 (R-AUDIT-04) : Draft ré-ouvert APRÈS un renvoi pour révision (distinct d'un Pending initial).
  const returnedForRevision = isPending && Boolean(draft.lastRevision);

  return (
    <div className="grid gap-6 items-start md:grid-cols-[1.6fr_1fr]">
      {/* --- Colonne principale : éditeur --- */}
      <div className="card">
        {/* US-034 (R-AUDIT-04) : bannière de RENVOI pour révision. Rend un Pending POST-renvoi distinct d'un
            Pending initial et affiche le MOTIF reçu (feedback neutralisé serveur). role="status" (R3). */}
        {returnedForRevision && draft.lastRevision && !props.receipt ? (
          <div
            className="errorstate !text-left"
            role="status"
            aria-live="polite"
            style={{ padding: '14px 16px', background: 'var(--warning-bg, var(--info-bg))', border: '1px solid var(--warning)', borderRadius: 'var(--radius-m)', marginBottom: 16 }}
          >
            <b><span aria-hidden="true">↩ </span>Demande renvoyée pour révision</b>
            <p className="!mb-0 mt-1">
              Le DataDoc a renvoyé votre contribution pour correction. Motif : <b>{draft.lastRevision.feedback}</b>
            </p>
          </div>
        ) : null}

        {/* Accusé de réception (succès) — région live, immédiat (RUX2). */}
        {props.receipt ? (
          <div className="empty" role="status" aria-live="polite" style={{ padding: '24px 20px', border: '1px solid var(--success)', borderRadius: 'var(--radius-l)', marginBottom: 16 }}>
            <span className="ill" aria-hidden="true" style={{ borderColor: 'var(--success)', color: 'var(--success)' }}>✓</span>
            <h4>Contribution reçue</h4>
            <p>Merci, votre input a bien été reçu (réf. <b>{props.receipt}</b>). Vous serez informé lorsqu’il aura servi au document final.</p>
            {/* US-046 : lien/chemin fichier renseigné → affiché comme lien OUVRABLE et SÛR (rel=noopener,
                neutralisation au sink). Absent → rien (état Vide, pas d'erreur). */}
            {props.receiptLink ? (
              <p className="mt-1">
                Fichier source : <SafeLink href={props.receiptLink} label="Ouvrir le fichier source" />
              </p>
            ) : null}
            {props.onBack ? (
              <button type="button" className="btn primary" onClick={props.onBack}>Retour à mes demandes</button>
            ) : null}
          </div>
        ) : null}

        {isClosed && !props.receipt ? (
          <div className="errorstate !text-left" role="status" style={{ padding: '12px 16px', background: 'var(--info-bg)', borderRadius: 'var(--radius-m)', marginBottom: 16 }}>
            <b>{status.fr}.</b> Cette ligne est close ; aucune contribution n’est attendue.
          </div>
        ) : null}

        {/* Éditeur : seulement si en attente, contributeur habilité, et pas déjà soumis (R5). */}
        {props.canContribute && isPending && !props.receipt ? (
          <>
            <Field label={<span title="Contribution">Votre contribution</span>} hint="Saisie libre — le contenu est neutralisé côté serveur (SEC-REQ-19).">
              {({ controlId, describedBy }) => (
                <Textarea
                  id={controlId}
                  value={props.content}
                  disabled={props.busy}
                  onChange={(e) => props.onContent(e.target.value)}
                  aria-label="Contenu de la contribution (canonical: Contribution)"
                  aria-describedby={describedBy}
                  style={{ minHeight: 160 }}
                />
              )}
            </Field>

            <div className="mt-4">
              <Field label={`Sujets proposés (max ${MAX_TOPICS})`}>
                {({ controlId }) => (
                  <div className="flex gap-2">
                    <Input
                      id={controlId}
                      value={props.topicDraft}
                      disabled={props.busy}
                      onChange={(e) => props.onTopicDraft(e.target.value)}
                      aria-label="Ajouter un sujet proposé (canonical: proposed topic)"
                      onKeyDown={(e) => {
                        if (e.key === 'Enter') {
                          e.preventDefault();
                          props.onAddTopic();
                        }
                      }}
                    />
                    <button type="button" className="btn" disabled={props.busy || props.topics.length >= MAX_TOPICS} onClick={props.onAddTopic}>
                      Ajouter
                    </button>
                  </div>
                )}
              </Field>
              {props.topicNotice ? (
                <span className="err" role="alert"><span aria-hidden="true">⚠ </span>{props.topicNotice}</span>
              ) : null}
              {props.topics.length > 0 ? (
                <ul className="chips mt-2" aria-label="Sujets proposés" style={{ listStyle: 'none', padding: 0 }}>
                  {props.topics.map((t, i) => (
                    <li key={`${t}-${i}`} className="chip">
                      {t}
                      <button type="button" onClick={() => props.onRemoveTopic(i)} aria-label={`Retirer le sujet ${t}`}>×</button>
                    </li>
                  ))}
                </ul>
              ) : null}
            </div>

            {/* US-032 (R-AUDIT-05) : pièces jointes bureautiques (drag & drop + parcourir). Pré-validation
                client type/taille (le serveur scanne le binaire avant stockage — SEC-REQ-20). */}
            <div className="mt-4">
              <Field
                label={<span title="Attachments">Pièces jointes</span>}
                hint={`Formats acceptés : ${CONTRIBUTION_ACCEPT_ATTRIBUTE}. Chaque fichier est contrôlé (antimalware) côté serveur avant stockage.`}
              >
                {({ controlId, describedBy }) => (
                  <div
                    className={props.dragging ? 'dropzone drag' : 'dropzone'}
                    role="button"
                    tabIndex={0}
                    aria-label="Zone de dépôt de pièces jointes — déposez des fichiers ou activez pour parcourir"
                    aria-describedby={describedBy}
                    onDragOver={(e) => { e.preventDefault(); props.onSetDragging?.(true); }}
                    onDragLeave={() => props.onSetDragging?.(false)}
                    onDrop={(e) => {
                      e.preventDefault();
                      props.onSetDragging?.(false);
                      if (e.dataTransfer.files.length > 0) props.onAddFiles?.(e.dataTransfer.files);
                    }}
                    onKeyDown={(e) => {
                      if (e.key === 'Enter' || e.key === ' ') {
                        e.preventDefault();
                        document.getElementById(controlId)?.click();
                      }
                    }}
                  >
                    <span aria-hidden="true">Glissez-déposez vos fichiers ici, ou </span>
                    <label htmlFor={controlId} className="underline cursor-pointer">parcourir</label>
                    <input
                      id={controlId}
                      type="file"
                      multiple
                      accept={CONTRIBUTION_ACCEPT_ATTRIBUTE}
                      disabled={props.busy}
                      style={{ display: 'block', margin: '10px auto 0' }}
                      onChange={(e) => {
                        if (e.target.files && e.target.files.length > 0) props.onAddFiles?.(e.target.files);
                        e.target.value = '';
                      }}
                    />
                  </div>
                )}
              </Field>
              {props.attachmentError ? (
                <div className="errorstate !py-3 !text-left mt-2" role="alert" style={{ padding: '10px 14px' }}>
                  <p className="!mb-0 text-danger"><span aria-hidden="true">⚠ </span>{props.attachmentError}</p>
                </div>
              ) : null}
              {attachments.length > 0 ? (
                <ul className="mt-2 flex flex-col gap-1.5" aria-label="Pièces jointes sélectionnées" style={{ listStyle: 'none', padding: 0 }}>
                  {attachments.map((a, i) => (
                    <li key={`${a.filename}-${i}`} className="flex items-center justify-between gap-2 rounded-m border px-3 py-1.5" style={{ borderColor: 'var(--stroke)' }}>
                      <span className="truncate"><span aria-hidden="true">📎 </span>{a.filename}</span>
                      <button type="button" className="btn ghost" disabled={props.busy} onClick={() => props.onRemoveAttachment?.(i)} aria-label={`Retirer la pièce jointe ${a.filename}`}>Retirer</button>
                    </li>
                  ))}
                </ul>
              ) : null}
            </div>

            {/* US-046 (DEC-0109) : lien/chemin de fichier source OPTIONNEL. Chemin local en dev
                (\\… ou file:///…), URL SharePoint en prod (https://…). Stocké tel quel côté serveur ;
                schéma dangereux refusé serveur (message de champ). */}
            <div className="mt-4">
              <Field
                label={<span title="File link">Lien / chemin du fichier</span>}
                hint="Optionnel. URL SharePoint (https://…) en production, ou chemin local (\\serveur\… / file:///…) en développement. Le lien est conservé tel quel et affiché comme lien ouvrable."
              >
                {({ controlId, describedBy }) => (
                  <Input
                    id={controlId}
                    value={props.sourceLink ?? ''}
                    disabled={props.busy}
                    onChange={(e) => props.onSourceLink?.(e.target.value)}
                    aria-label="Lien ou chemin du fichier source (canonical: source file link)"
                    aria-describedby={describedBy}
                    placeholder="https://contoso.sharepoint.com/…/brief.docx"
                  />
                )}
              </Field>
            </div>

            {props.saveNotice ? (
              <div className="errorstate !py-3 !text-left mt-4" role="status" aria-live="polite" style={{ padding: '10px 14px', background: 'var(--success-bg)', borderRadius: 'var(--radius-m)' }}>
                <p className="!mb-0" style={{ color: 'var(--success)' }}>{props.saveNotice}</p>
              </div>
            ) : null}

            {props.actionError ? (
              <div className="errorstate !py-4 !text-left mt-4" role="alert" style={{ padding: '12px 16px' }}>
                <p className="!mb-0 text-danger">{props.actionError}</p>
              </div>
            ) : null}

            <div className="wnav mt-6 flex flex-wrap gap-2 border-t pt-4" style={{ borderColor: 'var(--stroke)' }}>
              <button type="button" className="btn primary" disabled={props.busy} onClick={props.onSubmit}>
                Soumettre ma contribution
              </button>
              {props.onSaveDraft ? (
                <button type="button" className="btn" disabled={props.busy} onClick={props.onSaveDraft}>
                  Enregistrer le brouillon
                </button>
              ) : null}
              {!props.confirmNoInputs ? (
                <button type="button" className="btn" disabled={props.busy} onClick={props.onAskNoInputs}>
                  Déclarer « aucune contribution prévue »
                </button>
              ) : (
                <span className="inline-flex items-center gap-2">
                  <span className="hint">Confirmer la clôture sans contribution ?</span>
                  <button type="button" className="btn primary" disabled={props.busy} onClick={props.onDeclareNoInputs}>Confirmer</button>
                  <button type="button" className="btn ghost" disabled={props.busy} onClick={props.onCancelNoInputs}>Annuler</button>
                </span>
              )}
            </div>
          </>
        ) : null}

        {/* Suivi post-soumission (transparence RUX2). */}
        {submitted ? (
          <div className="errorstate !text-left" role="status" style={{ padding: '12px 16px', background: 'var(--success-bg)', borderRadius: 'var(--radius-m)', marginTop: 16 }}>
            <b style={{ color: 'var(--success)' }}>Contribution soumise.</b> Statut : Soumis → Reçu. Le DataDoc peut la renvoyer pour révision si besoin.
          </div>
        ) : null}

        {props.onBack ? (
          <div className="mt-4">
            <button type="button" className="btn ghost" onClick={props.onBack}>← Revenir à mes demandes</button>
          </div>
        ) : null}
      </div>

      {/* --- Colonne latérale : brief + suivi --- */}
      <aside className="card" aria-label="Brief de la demande et suivi de ma contribution" style={{ position: 'sticky', top: 16, padding: 0, overflow: 'hidden' }}>
        <div style={{ background: 'var(--surface-alt)', borderBottom: '1px solid var(--stroke)', padding: '14px 18px', fontWeight: 600 }}>
          <div className="flex items-center justify-between gap-2">
            <span>Brief de la demande</span>
            <StatusBadge tone={status.tone as StatusTone} en={status.en}>
              {draft.status === 'Overdue' ? <span aria-hidden="true">⚠ </span> : null}{status.fr}
            </StatusBadge>
          </div>
        </div>
        <dl className="m-0 flex flex-col gap-3" style={{ padding: '16px 18px' }}>
          <div>
            <dt className="hint" style={{ textTransform: 'uppercase', letterSpacing: '.04em', fontWeight: 600 }}>Objet</dt>
            <dd className="m-0 text-ink">{draft.title}</dd>
          </div>
          <div>
            <dt className="hint" style={{ textTransform: 'uppercase', letterSpacing: '.04em', fontWeight: 600 }}>Livrable</dt>
            <dd className="m-0 text-ink">{draft.deliverable}</dd>
          </div>
          <div>
            <dt className="hint" style={{ textTransform: 'uppercase', letterSpacing: '.04em', fontWeight: 600 }} title="Send by">Échéance</dt>
            <dd className="m-0" style={draft.status === 'Overdue' ? { color: 'var(--danger)', fontWeight: 600 } : { color: 'var(--fg)' }}>
              <time dateTime={draft.sendBy}>{dateFmt.format(new Date(draft.sendBy))}</time>
              {draft.status === 'Overdue' ? ' · en retard' : null}
            </dd>
          </div>
          {conf.tone !== 'none' ? (
            <div>
              <dt className="hint" style={{ textTransform: 'uppercase', letterSpacing: '.04em', fontWeight: 600 }}>Confidentialité</dt>
              <dd className="m-0">
                <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>{conf.fr}</StatusBadge>
              </dd>
            </div>
          ) : null}
        </dl>
        <div className="track" style={{ borderTop: '1px solid var(--stroke)', padding: '16px 18px' }}>
          <h4 className="m-0 mb-2.5 text-[13px]">Suivi de ma contribution</h4>
          <ol className="m-0 flex list-none flex-col gap-2.5 p-0 text-[13px]">
            <TrackStep on={submitted} label="Soumis" en="Submitted" />
            <TrackStep on={false} label="Reçu" en="Received" />
            <TrackStep on={false} label="Intégré au document final" en="Source of truth" />
          </ol>
        </div>
      </aside>
    </div>
  );
}

function TrackStep({ on, label, en }: { on: boolean; label: string; en: string }) {
  return (
    <li
      className={on ? 'flex items-center gap-2.5 font-semibold text-ink' : 'flex items-center gap-2.5 text-ink-soft'}
      title={en}
    >
      <span
        className="inline-flex h-5 w-5 flex-none items-center justify-center rounded-full border-2 text-[11px]"
        style={on ? { background: 'var(--success)', borderColor: 'var(--success)', color: '#fff' } : { borderColor: 'var(--stroke)' }}
        aria-hidden="true"
      >
        {on ? '✓' : ''}
      </span>
      {label}
    </li>
  );
}
