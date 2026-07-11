// BC-03 — DÉTAIL d'une soumission (demande d'inputs) DANS le contexte mission, ouvert depuis l'onglet
// « Demandes » de l'espace mission. Corrige le REBOND ACCUEIL : « Ouvrir » routait vers la Draft Zone du
// contributeur (`/request-centre/:id`, réservée P04) → la garde de route (App.tsx) renvoyait silencieusement
// le DataDoc pilote (P03/P05) à l'accueil. Ici : page de CONSULTATION (lecture seule), sur une route profonde
// `/missions/:id/demandes/:draftId` autorisée aux profils pilotes ; AUCUNE action de cycle de vie (le pilotage
// — relancer/renvoyer/annuler — reste dans l'onglet Demandes).
//
// Données (serveur = autorité, jamais de recalcul client) :
//  - EN-TÊTE : read model de SUIVI (`track`, borné à la mission + cloisonné) filtré sur le `draftId`. Un draftId
//    hors périmètre n'y figure pas → état « introuvable » NEUTRE (aucune fuite d'existence, AB-01).
//  - DÉTAIL de contribution (aperçu inerte + lien fichier US-046) : file de révision `listContributionsToReview`
//    (P03). Réservé au profil de révision : sans ce droit (P05), l'en-tête reste affiché et la section détail
//    l'explique — aucun cul-de-sac, aucune fuite.
//
// Couverture d'états (R2) : Chargement / Introuvable / Permission neutre / Erreur (reprise) / Succès.

import { useCallback, useEffect, useRef, useState } from 'react';
import {
  ConfidentialityBanner,
  ErrorState,
  Skeleton,
  SourceFileLink,
  StatusBadge,
  Textarea,
  type ConfidentialityLevel,
  type StatusTone,
} from '../../src/foundation';
import type { ContributionPreviewView, ContributionReviewItemView, RequestLineView, RequestsApi } from './requestsApi';
import {
  confidentialityLabel,
  contributionReviewStatusLabel,
  departmentLabel,
  draftStatusLabel,
  requestsEntityLabels,
} from './requestsLabels';
import { formatFileSize } from './attachmentView';
import {
  DocumentViewerModal,
  type DocumentViewerSource,
  type ViewerConfidentiality,
} from '../documents/DocumentViewer';

type ViewState = 'loading' | 'ready' | 'notfound' | 'forbidden' | 'error';

/** Niveau confidentialité (code serveur) → niveau visuel du bandeau (design-system). */
const CONF_LEVEL: Record<string, ConfidentialityLevel> = {
  PublicInternal: 'public',
  Confidential: 'confidential',
  HighlyConfidential: 'highly',
};

const dateFmt = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium' });

export interface SubmissionDetailProps {
  api: Pick<
    RequestsApi,
    | 'track'
    | 'listContributionsToReview'
    | 'getContributionPreview'
    | 'validateContribution'
    | 'returnForRevision'
    | 'attachmentContentUrl'
  >;
  missionId: string;
  draftId: string;
  /** Rôle décideur DataDoc P03 : conditionne la lecture du détail de contribution (aperçu + lien fichier US-046)
   *  ET les actions de révision (valider / renvoyer) portées ici (« Accepter le document »). */
  canReadContribution: boolean;
  onBack?: () => void;
}

export function SubmissionDetail({ api, missionId, draftId, canReadContribution, onBack }: SubmissionDetailProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [line, setLine] = useState<RequestLineView | null>(null);
  const [contributions, setContributions] = useState<ContributionReviewItemView[]>([]);
  // Vrai quand le détail de contribution existe MAIS n'est pas lisible avec ce profil (P05) : on l'explique
  // sans révéler l'existence d'un contenu précis (aucune fuite) — l'en-tête suffit à ne pas être en cul-de-sac.
  const [contribDenied, setContribDenied] = useState(false);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setState('loading');
    setContributions([]);
    setContribDenied(false);

    // Bornage/cloisonnement SERVEUR (US-021, R-AUDIT-09) : la mission hors périmètre ne renvoie AUCUNE ligne.
    const tracked = await api.track(missionId, controller.signal);
    if (controller.signal.aborted) return;
    if (tracked.kind === 'forbidden') {
      setState('forbidden');
      return;
    }
    if (tracked.kind !== 'ok') {
      setState('error');
      return;
    }

    const row = tracked.value.find((r) => r.draftId === draftId) ?? null;
    if (!row) {
      // draftId absent du périmètre visible → introuvable NEUTRE (indistinguable d'une inexistence).
      setState('notfound');
      return;
    }
    setLine(row);

    // Détail de contribution (aperçu + lien fichier) : file de révision (P03). Optionnel : sans ce droit, ou en
    // cas d'erreur secondaire, l'en-tête reste affiché — jamais un cul-de-sac.
    if (canReadContribution) {
      const review = await api.listContributionsToReview(missionId, controller.signal);
      if (controller.signal.aborted) return;
      if (review.kind === 'ok') {
        setContributions(review.value.filter((c) => c.draftId === draftId));
      } else if (review.kind === 'forbidden' || review.kind === 'notfound') {
        setContribDenied(true);
      }
      // (erreur secondaire ignorée : l'en-tête suffit ; l'utilisateur peut « Actualiser ».)
    }
    setState('ready');
  }, [api, missionId, draftId, canReadContribution]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  const backBtn = onBack ? (
    <button type="button" className="btn ghost" onClick={onBack}>
      <span aria-hidden="true">← </span>Retour à la mission
    </button>
  ) : null;

  return (
    <section className="card" aria-labelledby="submission-detail-title" lang="fr">
      <div className="sectionhead">
        <h2 id="submission-detail-title" className="m-0 text-[16px]" title="Submission detail">
          Détail de la soumission
        </h2>
        {backBtn}
      </div>

      <div role="status" aria-live="polite">
        {state === 'loading' ? (
          <Skeleton lines={4} variant="row" label="Chargement du détail de la soumission" />
        ) : null}

        {state === 'forbidden' ? (
          <p className="text-[13px] text-ink-soft">
            Le détail de cette demande n'est pas disponible avec votre profil.
          </p>
        ) : null}

        {state === 'notfound' ? (
          <div>
            <p className="text-[13px] text-ink-soft">
              Cette demande est introuvable ou hors de votre périmètre pour cette mission.
            </p>
            {backBtn}
          </div>
        ) : null}

        {state === 'error' ? (
          <ErrorState
            title="Détail indisponible"
            description="Impossible de charger le détail de la soumission."
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        ) : null}
      </div>

      {state === 'ready' && line ? (
        <SubmissionHeader line={line} />
      ) : null}

      {state === 'ready' && line ? (
        <div className="mt-4">
          <h3 className="m-0 mb-2 text-[15px] font-semibold text-ink" title="Submitted contribution">
            Contribution soumise
          </h3>

          {contribDenied ? (
            <p className="text-[13px] text-ink-soft" role="status">
              L'aperçu détaillé et le lien du fichier ne sont accessibles qu'au profil chargé de la révision des
              contributions.
            </p>
          ) : contributions.length === 0 ? (
            <p className="text-[13px] text-ink-soft" role="status">
              {line.status === 'Submitted'
                ? "Aucun détail de contribution n'est disponible pour le moment."
                : "Aucune contribution n'a encore été soumise pour cette demande."}
            </p>
          ) : (
            <ul className="m-0 flex list-none flex-col gap-3 p-0">
              {contributions.map((c) => (
                <SubmissionContributionCard
                  key={c.contributionId}
                  api={api}
                  missionId={missionId}
                  item={c}
                  onDecision={() => void load()}
                />
              ))}
            </ul>
          )}
        </div>
      ) : null}
    </section>
  );
}

/** En-tête « premières infos » de la demande (issu du read model de suivi, cloisonné serveur). */
function SubmissionHeader({ line }: { line: RequestLineView }) {
  const status = draftStatusLabel(line.status);
  const conf = confidentialityLabel(line.classification);
  const review = line.reviewStatus ? contributionReviewStatusLabel(line.reviewStatus) : null;
  const confLevel = CONF_LEVEL[line.classification] ?? 'public';

  return (
    <div className="mt-2">
      {confLevel !== 'public' ? <ConfidentialityBanner level={confLevel} /> : null}

      <div className="mt-2 flex flex-wrap items-center gap-2">
        <b className="text-[15px]">{line.title}</b>
        <StatusBadge tone={status.tone as StatusTone} en={status.en}>
          {line.status === 'Overdue' ? <span aria-hidden="true">⚠ </span> : null}
          {status.fr}
        </StatusBadge>
        {review ? (
          <StatusBadge tone={review.tone} en={review.en}>
            {review.fr}
          </StatusBadge>
        ) : null}
      </div>

      <dl className="mt-3 grid grid-cols-1 gap-x-6 gap-y-2 sm:grid-cols-2">
        <Info label="Livrable" en="Deliverable" value={line.deliverable} />
        <Info label="Direction" en="Department" value={departmentLabel(line.departmentCode)} />
        <Info label={requestsEntityLabels.deadline.fr} en={requestsEntityLabels.deadline.en} value={dateFmt.format(new Date(line.sendBy))} />
        <Info label="Confidentialité" en="Confidentiality" value={conf.fr} />
        {typeof line.received === 'number' && typeof line.target === 'number' && line.target > 0 ? (
          <Info
            label="Progression"
            en="Progress"
            value={`${line.received} / ${line.target} Directions`}
          />
        ) : null}
      </dl>
    </div>
  );
}

function Info({ label, en, value }: { label: string; en: string; value: string }) {
  return (
    <div className="min-w-0">
      <dt className="text-xs text-ink-soft" title={en}>
        {label}
      </dt>
      <dd className="m-0 text-[13px] text-ink">{value}</dd>
    </div>
  );
}

interface SubmissionContributionCardProps {
  api: Pick<RequestsApi, 'getContributionPreview' | 'validateContribution' | 'returnForRevision' | 'attachmentContentUrl'>;
  missionId: string;
  item: ContributionReviewItemView;
  /** Après une décision réussie (validation / renvoi) : le parent recharge le détail (statut de révision à jour). */
  onDecision?: () => void;
}

/**
 * Carte d'une contribution soumise — REFONTE E1 (Stitch « accepter_le_document ») : la « vraie porte » Accepter
 * le document. L'aperçu du CONTENU est LISIBLE PAR DÉFAUT (déplié) : le texte intégral et les pièces jointes
 * s'affichent au montage (`getContributionPreview`), plus de simple bloc replié. Chaque pièce jointe porte un
 * bouton « Aperçu » ouvrant le VISUALISEUR E4 (modale) sur son contenu réel (garde d'accès 100 % serveur). Le
 * bloc de décision `ContributionDecisionBlock` (Valider / Renvoyer pour révision) reste inchangé et visible
 * seulement quand `reviewStatus === PendingReview`. Le serveur reste l'autorité (403/404 neutres, sans fuite).
 */
function SubmissionContributionCard({ api, missionId, item, onDecision }: SubmissionContributionCardProps) {
  const review = contributionReviewStatusLabel(item.reviewStatus);
  // Porte de révision US-039 portée SUR le détail de soumission (« Accepter le document ») : une contribution
  // encore en attente peut être validée (assemblable) ou renvoyée. Le serveur reste l'autorité (403 neutre).
  const pending = item.reviewStatus === 'PendingReview';
  const confLevel = CONF_LEVEL[item.classification] ?? 'public';

  return (
    <li data-draft-id={item.draftId} className="rounded-m border border-stroke p-3">
      <div className="flex flex-wrap items-center gap-2">
        <span className="text-[13px] font-semibold text-ink">
          {departmentLabel(item.departmentCode)} — {item.deliverable}
        </span>
        <StatusBadge tone={review.tone} en={review.en}>
          {review.fr}
        </StatusBadge>
      </div>

      {item.sourceFileLink ? (
        <p className="m-0 mt-2 text-[13px]">
          Fichier source : <SourceFileLink href={item.sourceFileLink} name={item.deliverable} />
        </p>
      ) : (
        <p className="m-0 mt-2 text-[13px] text-ink-soft">Aucun lien de fichier source fourni pour cette contribution.</p>
      )}

      {/* E1 — Aperçu du contenu LISIBLE PAR DÉFAUT (déplié), pas un simple bloc replié : le texte intégral et
          les pièces jointes (chacune avec « Aperçu » → E4) sont montés d'emblée contre le vrai back. */}
      <SubmissionPreviewDetail
        api={api}
        missionId={missionId}
        contributionId={item.contributionId}
        deliverable={item.deliverable}
        confidentiality={confLevel}
        fallbackSourceFileLink={item.sourceFileLink}
      />

      {pending ? <ContributionDecisionBlock api={api} draftId={item.draftId} onDecision={onDecision} /> : null}
    </li>
  );
}

interface ContributionDecisionBlockProps {
  api: Pick<RequestsApi, 'validateContribution' | 'returnForRevision'>;
  draftId: string;
  onDecision?: () => void;
}

/**
 * Actions de révision (US-039) portées SUR le détail de soumission, pour matérialiser l'étape « Accepter le
 * document » du parcours (le DataDoc valide OU renvoie une contribution reçue). Mêmes appels serveur que la file
 * de révision de l'écran d'assemblage (`ContributionReviewPanel`) : `validateContribution` / `returnForRevision`.
 * Le commentaire de renvoi est OBLIGATOIRE (garde client + serveur 422). Le serveur reste l'autorité d'accès
 * (403 neutre hors profil décideur ; ce bloc n'est de toute façon rendu que pour le profil de révision P03).
 * A11y (R3) : vrais <button>, motif signalé (aria-invalid + role="alert"), retours role="status".
 */
function ContributionDecisionBlock({ api, draftId, onDecision }: ContributionDecisionBlockProps) {
  const [busy, setBusy] = useState(false);
  const [returning, setReturning] = useState(false);
  const [motif, setMotif] = useState('');
  const [motifError, setMotifError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const validate = async () => {
    setBusy(true);
    setNotice(null);
    const result = await api.validateContribution(draftId);
    setBusy(false);
    if (result.kind === 'ok') {
      setNotice('Contribution validée : elle est désormais sélectionnable pour l’assemblage.');
      onDecision?.();
    } else {
      setNotice('La validation a échoué. Réessayez.');
    }
  };

  const confirmReturn = async () => {
    // Motif OBLIGATOIRE (US-039 / US-034) : la garde client évite l'aller-retour ; le serveur refuserait aussi (422).
    if (motif.trim().length === 0) {
      setMotifError('Un commentaire est obligatoire pour renvoyer la contribution.');
      return;
    }
    setBusy(true);
    setNotice(null);
    const result = await api.returnForRevision(draftId, motif.trim());
    setBusy(false);
    if (result.kind === 'ok') {
      setNotice('Contribution renvoyée au contributeur pour révision.');
      setReturning(false);
      setMotif('');
      onDecision?.();
    } else if (result.kind === 'invalid') {
      setMotifError(result.message ?? 'Commentaire invalide.');
    } else {
      setNotice('Le renvoi a échoué. Réessayez.');
    }
  };

  const cancelReturn = () => {
    setReturning(false);
    setMotif('');
    setMotifError(null);
  };

  return (
    <div className="mt-3 border-t border-stroke pt-3">
      {notice ? (
        <p role="status" aria-live="polite" className="mb-2 text-[13px] text-ink">
          {notice}
        </p>
      ) : null}

      {returning ? (
        <div>
          <label htmlFor={`motif-${draftId}`} className="mb-1 block text-[13px] font-medium text-ink">
            Commentaire de renvoi <span className="text-danger">*</span>{' '}
            <span className="font-normal text-ink-soft">· obligatoire</span>
          </label>
          <Textarea
            id={`motif-${draftId}`}
            rows={3}
            value={motif}
            onChange={(e) => setMotif(e.target.value)}
            aria-invalid={motifError != null}
            aria-describedby={motifError ? `motif-err-${draftId}` : undefined}
            placeholder="Précisez ce qui doit être corrigé…"
          />
          {motifError ? (
            <p id={`motif-err-${draftId}`} role="alert" className="mt-1 text-[13px] text-danger">
              {motifError}
            </p>
          ) : null}
          <div className="mt-2 flex gap-2">
            <button type="button" className="btn primary" disabled={busy} onClick={() => void confirmReturn()}>
              Confirmer le renvoi
            </button>
            <button type="button" className="btn" disabled={busy} onClick={cancelReturn}>
              Annuler
            </button>
          </div>
        </div>
      ) : (
        <div className="flex flex-wrap gap-2">
          <button type="button" className="btn primary" disabled={busy} onClick={() => void validate()}>
            Valider la contribution
          </button>
          <button type="button" className="btn" disabled={busy} onClick={() => setReturning(true)}>
            Renvoyer pour révision
          </button>
        </div>
      )}
    </div>
  );
}

type DetailState = 'loading' | 'ready' | 'empty' | 'error';

interface SubmissionPreviewDetailProps {
  api: Pick<RequestsApi, 'getContributionPreview' | 'attachmentContentUrl'>;
  missionId: string;
  contributionId: string;
  deliverable: string;
  /** Confidentialité de la contribution (bandeau + filigrane du visualiseur E4). */
  confidentiality: ViewerConfidentiality;
  fallbackSourceFileLink?: string | null;
}

/**
 * Aperçu INTÉGRAL d'une contribution (US-094), monté d'emblée pour E1 (contenu LISIBLE, pas replié). Rend le
 * texte intégral (échappé au sink par React — ADR-013) et la liste des pièces jointes ; chaque pièce jointe a
 * un bouton « Aperçu » qui ouvre le VISUALISEUR E4 (modale) sur son contenu réel via
 * `attachmentContentUrl(contributionId, index)`. La garde d'accès reste 100 % serveur (403/404 neutre dans E4).
 */
function SubmissionPreviewDetail({
  api,
  missionId,
  contributionId,
  deliverable,
  confidentiality,
  fallbackSourceFileLink,
}: SubmissionPreviewDetailProps) {
  const [state, setState] = useState<DetailState>('loading');
  const [preview, setPreview] = useState<ContributionPreviewView | null>(null);
  const abortRef = useRef<AbortController | null>(null);
  // Pièce jointe actuellement ouverte dans le visualiseur E4 (index dans `preview.attachments`), ou null.
  const [viewerIndex, setViewerIndex] = useState<number | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setState('loading');

    const result = await api.getContributionPreview(missionId, contributionId, controller.signal);
    if (controller.signal.aborted) return;
    if (result.kind === 'ok') {
      setPreview(result.value);
      const hasText = result.value.fullContent.trim().length > 0;
      const hasAttachments = result.value.attachments.length > 0;
      setState(!hasText && !hasAttachments ? 'empty' : 'ready');
    } else {
      setPreview(null);
      setState('error');
    }
  }, [api, missionId, contributionId]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  const openAttachment = preview && viewerIndex != null ? preview.attachments[viewerIndex] : null;
  const viewerSource: DocumentViewerSource | null = openAttachment
    ? {
        filename: openAttachment.filename,
        contentType: openAttachment.contentType,
        sizeBytes: openAttachment.sizeBytes,
        contentUrl: api.attachmentContentUrl(contributionId, viewerIndex!),
        confidentiality,
      }
    : null;

  return (
    <div id={`sub-preview-${contributionId}`} className="mt-2 rounded-s border border-stroke bg-surface-subtle p-3" lang="fr">
      {state === 'loading' ? <Skeleton lines={3} variant="row" label="Chargement de l’aperçu de la contribution" /> : null}

      {state === 'error' ? (
        <ErrorState
          title="Erreur de chargement de l’aperçu"
          description="Impossible de charger l’aperçu de cette contribution."
          action={{ label: 'Réessayer', onClick: () => void load() }}
        />
      ) : null}

      {state === 'empty' ? (
        <div role="status">
          <p className="m-0 text-[13px] text-ink-soft">Aucun contenu à prévisualiser pour cette contribution.</p>
          {fallbackSourceFileLink ? (
            <p className="m-0 mt-2 text-[13px]">
              Fichier source : <SourceFileLink href={fallbackSourceFileLink} name={deliverable} />
            </p>
          ) : null}
        </div>
      ) : null}

      {state === 'ready' && preview ? (
        <div>
          {/* Texte INTÉGRAL — échappé au sink par React (ADR-013), jamais de HTML actif. Lisible par défaut. */}
          {preview.fullContent.trim().length > 0 ? (
            <p className="m-0 whitespace-pre-wrap text-[13px] leading-relaxed text-ink">{preview.fullContent}</p>
          ) : (
            <p className="m-0 text-[13px] text-ink-soft">Cette contribution n’a pas de contenu texte.</p>
          )}

          {preview.attachments.length > 0 ? (
            <div className="mt-3">
              <h4 className="m-0 mb-1 text-[13px] font-semibold text-ink" title="Attachments">
                Pièces jointes ({preview.attachments.length})
              </h4>
              <ul className="m-0 flex list-none flex-col gap-1.5 p-0">
                {preview.attachments.map((a, idx) => (
                  <li
                    key={`${a.filename}-${idx}`}
                    className="flex flex-wrap items-center gap-x-2 gap-y-1 rounded-s border border-stroke bg-surface px-2.5 py-1.5 text-[13px] text-ink"
                    data-attachment
                  >
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true" className="inline-block h-4 w-4 shrink-0 text-ink-soft">
                      <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
                      <path d="M14 2v6h6" />
                    </svg>
                    <span className="font-medium">{a.filename}</span>
                    <span className="text-ink-soft">· {a.contentType}</span>
                    <span className="text-ink-soft">· {formatFileSize(a.sizeBytes)}</span>
                    <button
                      type="button"
                      className="btn ghost !px-2 !py-1 ml-auto text-[13px]"
                      title="Preview attachment"
                      aria-haspopup="dialog"
                      onClick={() => setViewerIndex(idx)}
                    >
                      Aperçu
                    </button>
                  </li>
                ))}
              </ul>
            </div>
          ) : null}

          {preview.sourceFileLink ? (
            <p className="m-0 mt-3 text-[13px]">
              Fichier source : <SourceFileLink href={preview.sourceFileLink} name={deliverable} />
            </p>
          ) : null}

          {/* Visualiseur E4 (modale plein écran, focus piégé) — ouvert sur la pièce jointe sélectionnée. */}
          {viewerSource ? (
            <DocumentViewerModal
              open={viewerIndex != null}
              onClose={() => setViewerIndex(null)}
              source={viewerSource}
              title={`Aperçu — ${viewerSource.filename}`}
            />
          ) : null}
        </div>
      ) : null}
    </div>
  );
}
