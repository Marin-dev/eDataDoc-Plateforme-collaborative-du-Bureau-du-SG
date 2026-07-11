// BC-03 — Porte de révision #1 (US-039) : le DataDoc (P03) relit chaque contribution reçue et la VALIDE
// (elle devient sélectionnable pour l'assemblage, R-CON-03) ou la RENVOIE avec un commentaire OBLIGATOIRE
// (branche US-034, Submitted → Pending). Rendu SUR l'écran de consolidation (au-dessus de la liste retenable),
// il matérialise l'étape « révision AVANT assemblage » : une contribution non validée n'apparaît PAS dans la
// liste retenable en-dessous.
//
// Sécurité / R5 : ce panneau n'est PAS rendu pour un profil qui ne décide pas — le serveur refuse la file de
// révision (403 neutre) à P04/P05, et le panneau se masque entièrement (aucune fuite d'existence, aucune action
// de décision proposée). Aucune décision d'accès n'est prise ici : tout est appliqué serveur.
//
// A11y (R3) : actions au clavier (vrais <button>), statut jamais par la couleur seule (badge + libellé + EN en
// title), motif de renvoi obligatoire signalé (aria-invalid + message role="alert"), retours role="status".

import { useCallback, useEffect, useRef, useState } from 'react';
import { ErrorState, Skeleton, SourceFileLink, StatusBadge, Textarea } from '../../src/foundation';
import { formatFileSize } from './attachmentView';
import type { ContributionPreviewView, ContributionReviewItemView, RequestsApi } from './requestsApi';
import { confidentialityLabel, contributionReviewStatusLabel, departmentLabel } from './requestsLabels';

type PanelState = 'loading' | 'ready' | 'empty' | 'error' | 'forbidden';

export interface ContributionReviewPanelProps {
  api: RequestsApi;
  missionId: string;
  /** Après une décision réussie (validation / renvoi) : le parent recharge la liste des contributions retenables. */
  onDecision?: () => void;
}

export function ContributionReviewPanel({ api, missionId, onDecision }: ContributionReviewPanelProps) {
  const [state, setState] = useState<PanelState>('loading');
  const [items, setItems] = useState<ContributionReviewItemView[]>([]);
  const [busyDraftId, setBusyDraftId] = useState<string | null>(null);
  const [returningDraftId, setReturningDraftId] = useState<string | null>(null);
  const [motif, setMotif] = useState('');
  const [motifError, setMotifError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  // US-094 : aperçu détaillé lazy-load par contribution (clé = draftId). Évite de charger le texte C2/C3
  // intégral de toutes les contributions de la file (ADR-034 alt. A) : seule la contribution ouverte est lue.
  const [expanded, setExpanded] = useState<Record<string, boolean>>({});
  const abortRef = useRef<AbortController | null>(null);

  const toggleDetail = (draftId: string) =>
    setExpanded((prev) => ({ ...prev, [draftId]: !prev[draftId] }));

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setState('loading');

    const result = await api.listContributionsToReview(missionId, controller.signal);
    if (controller.signal.aborted) return;

    switch (result.kind) {
      case 'ok':
        setItems(result.value);
        setState(result.value.length === 0 ? 'empty' : 'ready');
        break;
      case 'forbidden':
      case 'notfound':
        // R5 : le panneau de révision n'est pas destiné à ce profil → masqué entièrement (aucune fuite).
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

  const validate = async (draftId: string) => {
    setBusyDraftId(draftId);
    setNotice(null);
    const result = await api.validateContribution(draftId);
    setBusyDraftId(null);
    if (result.kind === 'ok') {
      setNotice('Contribution validée : elle est désormais sélectionnable pour l’assemblage.');
      onDecision?.();
      await load();
    } else {
      setNotice('La validation a échoué. Réessayez.');
    }
  };

  const startReturn = (draftId: string) => {
    setReturningDraftId(draftId);
    setMotif('');
    setMotifError(null);
  };

  const cancelReturn = () => {
    setReturningDraftId(null);
    setMotif('');
    setMotifError(null);
  };

  const confirmReturn = async (draftId: string) => {
    // Motif OBLIGATOIRE (US-039 / US-034) : on ne soumet pas un renvoi sans commentaire (le serveur refuserait
    // aussi — 422 —, mais la garde client évite l'aller-retour et guide l'utilisateur).
    if (motif.trim().length === 0) {
      setMotifError('Un commentaire est obligatoire pour renvoyer la contribution.');
      return;
    }
    setBusyDraftId(draftId);
    setNotice(null);
    const result = await api.returnForRevision(draftId, motif.trim());
    setBusyDraftId(null);
    if (result.kind === 'ok') {
      setNotice('Contribution renvoyée au contributeur pour révision.');
      setReturningDraftId(null);
      setMotif('');
      onDecision?.();
      await load();
    } else if (result.kind === 'invalid') {
      setMotifError(result.message ?? 'Commentaire invalide.');
    } else {
      setNotice('Le renvoi a échoué. Réessayez.');
    }
  };

  // R5 : profil non décideur (P04/P05) → aucun panneau de révision (masqué, pas grisé).
  if (state === 'forbidden') return null;

  return (
    <section className="card mb-5" aria-labelledby="review-gate-title" lang="fr">
      <div className="mb-2 flex items-baseline justify-between gap-3">
        <h2 id="review-gate-title" className="m-0 text-[15px] font-semibold text-ink" title="Review received inputs">
          Révision des contributions
        </h2>
      </div>
      <p className="m-0 mb-3 text-xs text-ink-soft">
        Relisez chaque contribution reçue, puis validez-la (elle devient sélectionnable ci-dessous) ou renvoyez-la
        au contributeur avec un commentaire. Seules les contributions validées entrent dans l’assemblage.
      </p>

      {notice && (
        <p role="status" aria-live="polite" className="mb-3 text-[13px] text-ink">
          {notice}
        </p>
      )}

      {state === 'loading' && <Skeleton lines={2} variant="row" label="Chargement des contributions à réviser" />}

      {state === 'error' && (
        <ErrorState
          title="Erreur de chargement"
          description="Impossible de charger les contributions à réviser."
          action={{ label: 'Réessayer', onClick: () => void load() }}
        />
      )}

      {state === 'empty' && (
        <p role="status" className="py-2 text-[13px] text-ink-soft">
          Aucune contribution à réviser pour l’instant. Les contributions apparaîtront ici dès leur soumission
          par les Directions.
        </p>
      )}

      {state === 'ready' && (
        <ul className="m-0 flex list-none flex-col gap-3 p-0">
          {items.map((it) => {
            const conf = confidentialityLabel(it.classification);
            const review = contributionReviewStatusLabel(it.reviewStatus);
            const pending = it.reviewStatus === 'PendingReview';
            const busy = busyDraftId === it.draftId;
            return (
              <li key={it.draftId} data-draft-id={it.draftId} className="rounded-m border border-stroke p-3">
                <div className="flex flex-wrap items-center gap-2">
                  <span className="text-[13px] font-semibold text-ink">
                    {departmentLabel(it.departmentCode)} — {it.deliverable}
                  </span>
                  <StatusBadge tone={review.tone} en={review.en}>
                    {review.fr}
                  </StatusBadge>
                  {conf.tone !== 'none' && (
                    <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>
                      {conf.fr}
                    </StatusBadge>
                  )}
                </div>

                {it.title && <p className="m-0 mt-1 text-xs text-ink-soft">{it.title}</p>}

                {/* US-094 (ADR-034) : au repli, extrait INERTE (échappé au sink par React ; ADR-013) ; « Voir le
                    détail » charge l'aperçu COMPLET (texte intégral + métadonnées de pièces jointes) au grain
                    contribution. Aucun cul-de-sac : le lien source US-046 reste accessible dans les deux modes. */}
                {expanded[it.draftId] ? (
                  <ContributionPreviewDetail
                    api={api}
                    missionId={missionId}
                    contributionId={it.contributionId}
                    deliverable={it.deliverable}
                    fallbackSourceFileLink={it.sourceFileLink}
                  />
                ) : (
                  <>
                    {it.contentPreview && (
                      <p className="m-0 mt-2 whitespace-pre-wrap rounded-s bg-surface-subtle px-3 py-2 text-[13px] text-ink">
                        {it.contentPreview}
                      </p>
                    )}
                    {/* Lien source ADAPTÉ au type — local « Ouvrir le fichier », SharePoint « Visualiser le
                        document ». Sûreté (schéma, noopener, sink) portée par SafeLink/US-046. */}
                    {it.sourceFileLink ? (
                      <p className="m-0 mt-2 text-[13px]">
                        Fichier source : <SourceFileLink href={it.sourceFileLink} name={it.deliverable} />
                      </p>
                    ) : null}
                  </>
                )}

                <div className="mt-2">
                  <button
                    type="button"
                    className="btn ghost text-[13px]"
                    aria-expanded={Boolean(expanded[it.draftId])}
                    aria-controls={`preview-${it.contributionId}`}
                    title="Preview contribution"
                    onClick={() => toggleDetail(it.draftId)}
                  >
                    {expanded[it.draftId] ? 'Masquer le détail' : 'Voir le détail'}
                  </button>
                </div>

                {pending && (
                  <div className="mt-3">
                    {returningDraftId === it.draftId ? (
                      <div>
                        <label htmlFor={`motif-${it.draftId}`} className="mb-1 block text-[13px] font-medium text-ink">
                          Commentaire de renvoi <span className="text-danger">*</span>{' '}
                          <span className="font-normal text-ink-soft">· obligatoire</span>
                        </label>
                        <Textarea
                          id={`motif-${it.draftId}`}
                          rows={3}
                          value={motif}
                          onChange={(e) => setMotif(e.target.value)}
                          aria-invalid={motifError != null}
                          aria-describedby={motifError ? `motif-err-${it.draftId}` : undefined}
                          placeholder="Précisez ce qui doit être corrigé…"
                        />
                        {motifError && (
                          <p id={`motif-err-${it.draftId}`} role="alert" className="mt-1 text-[13px] text-danger">
                            {motifError}
                          </p>
                        )}
                        <div className="mt-2 flex gap-2">
                          <button type="button" className="btn primary" disabled={busy} onClick={() => void confirmReturn(it.draftId)}>
                            Confirmer le renvoi
                          </button>
                          <button type="button" className="btn" disabled={busy} onClick={cancelReturn}>
                            Annuler
                          </button>
                        </div>
                      </div>
                    ) : (
                      <div className="flex gap-2">
                        <button type="button" className="btn primary" disabled={busy} onClick={() => void validate(it.draftId)}>
                          Valider
                        </button>
                        <button type="button" className="btn" disabled={busy} onClick={() => startReturn(it.draftId)}>
                          Renvoyer pour révision
                        </button>
                      </div>
                    )}
                  </div>
                )}
              </li>
            );
          })}
        </ul>
      )}
    </section>
  );
}

type DetailState = 'loading' | 'ready' | 'empty' | 'error';

interface ContributionPreviewDetailProps {
  api: RequestsApi;
  missionId: string;
  contributionId: string;
  deliverable: string;
  /** Repli sûr en état Vide : le lien source de la file reste accessible (aucun cul-de-sac). */
  fallbackSourceFileLink?: string | null;
}

/**
 * US-094 (ADR-034) — Aperçu DÉTAILLÉ d'une contribution individuelle au contrôle. Charge à l'ouverture le texte
 * INTÉGRAL neutralisé (échappé au sink par React ; ADR-013), la liste des MÉTADONNÉES de pièces jointes
 * (nom · type · taille lisible ; jamais de rendu binaire — Niveau 2 hors scope) et le lien source US-046
 * (composant `SourceFileLink` réutilisé). États : Chargement (skeleton), Vide (ni texte ni PJ), Erreur (Réessayer).
 * Le serveur reste l'AUTORITÉ : 403/404 sont neutres et repliés sur un message sans fuite (le panneau lui-même est
 * déjà masqué aux profils non décideurs — R5).
 */
function ContributionPreviewDetail({
  api,
  missionId,
  contributionId,
  deliverable,
  fallbackSourceFileLink,
}: ContributionPreviewDetailProps) {
  const [state, setState] = useState<DetailState>('loading');
  const [preview, setPreview] = useState<ContributionPreviewView | null>(null);
  const abortRef = useRef<AbortController | null>(null);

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
      // 403/404 neutres inclus : aucune fuite d'existence, on propose une reprise sans révéler la cause.
      setState('error');
    }
  }, [api, missionId, contributionId]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  return (
    <div id={`preview-${contributionId}`} className="mt-2 rounded-s border border-stroke bg-surface-subtle p-3" lang="fr">
      {state === 'loading' && <Skeleton lines={3} variant="row" label="Chargement de l’aperçu de la contribution" />}

      {state === 'error' && (
        <ErrorState
          title="Erreur de chargement de l’aperçu"
          description="Impossible de charger l’aperçu de cette contribution."
          action={{ label: 'Réessayer', onClick: () => void load() }}
        />
      )}

      {state === 'empty' && (
        <div role="status">
          <p className="m-0 text-[13px] text-ink-soft">Aucun contenu à prévisualiser pour cette contribution.</p>
          {fallbackSourceFileLink ? (
            <p className="m-0 mt-2 text-[13px]">
              Fichier source : <SourceFileLink href={fallbackSourceFileLink} name={deliverable} />
            </p>
          ) : null}
        </div>
      )}

      {state === 'ready' && preview && (
        <ContributionPreviewContent preview={preview} deliverable={deliverable} />
      )}
    </div>
  );
}

export interface ContributionPreviewContentProps {
  preview: ContributionPreviewView;
  deliverable: string;
}

/**
 * US-094 (ADR-034) — Rendu PUR de l'aperçu chargé (extrait pour testabilité SSR). Affiche le texte INTÉGRAL
 * (échappé au sink par React ; ADR-013 — jamais de HTML actif), la liste des MÉTADONNÉES de pièces jointes
 * (nom · type · taille lisible ; JAMAIS `contentRef` — non transporté par le serveur, ADR-034) et le lien
 * source US-046 réutilisant `SourceFileLink`. Aucun rendu de contenu binaire (Niveau 2, post-MVP).
 */
export function ContributionPreviewContent({ preview, deliverable }: ContributionPreviewContentProps) {
  return (
    <div>
      {/* Texte INTÉGRAL — échappé au sink par React (ADR-013), jamais de HTML actif. */}
      {preview.fullContent.trim().length > 0 ? (
        <p className="m-0 whitespace-pre-wrap text-[13px] text-ink">{preview.fullContent}</p>
      ) : (
        <p className="m-0 text-[13px] text-ink-soft">Cette contribution n’a pas de contenu texte.</p>
      )}

      {preview.attachments.length > 0 && (
        <div className="mt-3">
          <h3 className="m-0 mb-1 text-[13px] font-semibold text-ink" title="Attachments">
            Pièces jointes ({preview.attachments.length})
          </h3>
          <ul className="m-0 flex list-none flex-col gap-1 p-0">
            {preview.attachments.map((a, idx) => (
              <li
                key={`${a.filename}-${idx}`}
                className="flex flex-wrap items-baseline gap-x-2 text-[13px] text-ink"
                data-attachment
              >
                {/* Icône décorative (aria-hidden) : le type est TOUJOURS doublé d'un libellé (R3, jamais couleur seule). */}
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true" className="inline-block h-4 w-4 shrink-0 align-text-bottom text-ink-soft">
                  <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
                  <path d="M14 2v6h6" />
                </svg>
                <span className="font-medium">{a.filename}</span>
                <span className="text-ink-soft">· {a.contentType}</span>
                <span className="text-ink-soft">· {formatFileSize(a.sizeBytes)}</span>
              </li>
            ))}
          </ul>
          <p className="m-0 mt-1 text-xs text-ink-soft">
            Le contenu des pièces jointes s’ouvre via le fichier source ; l’aperçu in-app du document est prévu ultérieurement.
          </p>
        </div>
      )}

      {preview.sourceFileLink ? (
        <p className="m-0 mt-3 text-[13px]">
          Fichier source : <SourceFileLink href={preview.sourceFileLink} name={deliverable} />
        </p>
      ) : null}
    </div>
  );
}
