// BC-04 — Aperçu STRUCTURÉ du contenu consolidé (US-045, ADR-030). Zone RÉUTILISABLE rendant, pour une
// version d'un Final Document : les SECTIONS de contenu TEXTE des contributions (dans l'ordre d'assemblage),
// la LISTE DES SOURCES, et le MARQUEUR « version faisant foi » (calcul serveur, R-FIN-01). Utilisée par P03
// (relecture avant soumission — écran d'assemblage) et P02 (relecture avant sign-off — SignOffPanel).
//
// SÉCURITÉ (non négociable) :
//   - NEUTRALISATION AU SINK (ADR-013) : le texte des sections est rendu comme CONTENU TEXTE React
//     (`{section.text}`), donc échappé automatiquement — aucun HTML/script d'une contribution n'est exécuté.
//     Le composant N'UTILISE JAMAIS dangerouslySetInnerHTML.
//   - Le cloisonnement C2/C3 et la garde de lecture sont appliqués CÔTÉ SERVEUR : un contenu hors portée
//     n'est jamais reçu (403/404 neutre → état « permission refusée », sans révéler d'existence).
//   - Aucune donnée ne sort de la plateforme (résidence G0 q8) ; aucun rendu binaire (seam M365 post-MVP).
//
// États complets (R2, aucun cul-de-sac) : Chargement (skeleton) / Vide (« Aucun contenu à prévisualiser » +
// sortie) / Succès / Erreur (« Réessayer ») / Permission refusée. A11y (R3) : sections navigables (titres
// h3), région live, marqueur jamais couleur seule (libellé + icône via SourceOfTruthBadge), `lang` correct.

import { useCallback, useEffect, useRef, useState } from 'react';
import { ErrorState, PermissionDeniedState, Skeleton, StatusBadge } from '../../src/foundation';
import type { DocumentsApi, StructuredPreviewView } from './documentsApi';
import { confidentialityLabel } from './documentsLabels';
import { SourceOfTruthBadge } from './SourceOfTruthBadge';

type ViewState = 'loading' | 'ready' | 'empty' | 'error' | 'forbidden';

export interface StructuredContentPreviewProps {
  api: DocumentsApi;
  missionId: string;
  finalDocId: string;
  versionId: string;
  /** Sortie de l'état Vide / permission refusée (jamais de cul-de-sac). */
  onExit?: () => void;
}

export function StructuredContentPreview({ api, missionId, finalDocId, versionId, onExit }: StructuredContentPreviewProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [preview, setPreview] = useState<StructuredPreviewView | null>(null);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setState('loading');

    const result = await api.getStructuredPreview(missionId, finalDocId, versionId, controller.signal);
    if (controller.signal.aborted) return;

    switch (result.kind) {
      case 'ok':
        setPreview(result.value);
        setState(result.value.sections.length === 0 ? 'empty' : 'ready');
        break;
      case 'forbidden':
      case 'notfound':
        // Refus NEUTRE : aucune révélation d'existence hors périmètre (le serveur reste l'autorité).
        setState('forbidden');
        break;
      default:
        setState('error');
    }
  }, [api, missionId, finalDocId, versionId]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  return (
    <section aria-labelledby="content-preview-title" lang="fr" className="card">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 id="content-preview-title" className="m-0 text-[15px] font-semibold text-ink" title="Consolidated content preview">
          Aperçu du contenu consolidé
        </h2>
        {preview && <PreviewMarker preview={preview} />}
      </div>

      {/* Région live : annonce les changements d'état aux lecteurs d'écran (R3). */}
      <div role="status" aria-live="polite" className="mt-3">
        {state === 'loading' && <Skeleton lines={4} variant="row" label="Chargement de l'aperçu du contenu" />}

        {state === 'forbidden' && (
          <PermissionDeniedState
            title="Aperçu non disponible"
            description="Ce contenu n'est pas accessible avec votre profil. Le serveur reste l'autorité."
            action={{ label: 'Retour', onClick: onExit ?? (() => undefined) }}
          />
        )}

        {state === 'error' && (
          <ErrorState
            title="Erreur de chargement de l'aperçu"
            description="Impossible de charger l'aperçu du contenu consolidé."
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        )}

        {state === 'empty' && (
          <div className="py-3 text-ink-soft">
            <h3 className="m-0 mb-1 text-[14px] text-ink" title="Nothing to preview">
              Aucun contenu à prévisualiser
            </h3>
            <p className="m-0 mb-3">Cette version ne contient pas encore de contenu consolidé.</p>
            {onExit && (
              <button type="button" className="btn" onClick={onExit}>Retour</button>
            )}
          </div>
        )}

        {state === 'ready' && preview && <PreviewBody preview={preview} />}
      </div>
    </section>
  );
}

/**
 * Marqueur « version faisant foi » (R-FIN-01) : le libellé « Version faisant foi » n'apparaît QUE si le
 * serveur a calculé `isSourceOfTruth` (courante + signée). Sinon un marqueur NEUTRE (version non faisant foi)
 * — jamais présenté comme final. Jamais la couleur seule (libellé + icône via SourceOfTruthBadge / StatusBadge).
 */
export function PreviewMarker({ preview }: { preview: StructuredPreviewView }) {
  if (preview.isSourceOfTruth) {
    return <SourceOfTruthBadge state="SourceOfTruth" ordinal={preview.ordinal} />;
  }
  return (
    <div role="status">
      <StatusBadge tone="neutral" en={`Version v${preview.ordinal} — not the source of truth`}>
        Version v{preview.ordinal} — non faisant foi
      </StatusBadge>
    </div>
  );
}

export function PreviewBody({ preview }: { preview: StructuredPreviewView }) {
  const conf = confidentialityLabel(preview.confidentialityCode);
  return (
    <div>
      {conf.tone !== 'none' && (
        <div className="mb-3">
          <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>
            {conf.fr}
          </StatusBadge>
        </div>
      )}

      {/* Sections de contenu texte, DANS L'ORDRE d'assemblage. Le texte est rendu comme contenu React
          (échappé au sink — ADR-013) : aucun HTML/script d'une contribution n'est exécuté. */}
      <ol className="m-0 flex list-none flex-col gap-4 p-0">
        {preview.sections.map((s) => (
          <li key={s.order} className="border-b border-stroke-soft pb-4 last:border-b-0">
            <h3 className="m-0 mb-1 text-[14px] font-semibold text-ink">
              <span className="mr-2 text-ink-soft">{s.order}.</span>
              {s.departmentCode}
              {s.deliverableLabel ? <span className="font-normal text-ink-soft"> — {s.deliverableLabel}</span> : null}
            </h3>
            {/* whitespace-pre-wrap : préserve les sauts de ligne du texte soumis (lecture fidèle). */}
            <p className="m-0 whitespace-pre-wrap text-[13px] leading-relaxed text-ink">{s.text}</p>
          </li>
        ))}
      </ol>

      {/* Liste des sources composant la version (US-045). */}
      <div className="mt-4 border-t border-stroke pt-3">
        <h3 className="m-0 mb-2 text-[13px] font-semibold text-ink">
          Sources composant cette version <span className="font-normal text-ink-soft">· Sources ({preview.sources.length})</span>
        </h3>
        <ul className="m-0 flex list-none flex-col gap-1 p-0">
          {preview.sources.map((src) => (
            <li key={src.contributionId} className="flex items-baseline gap-2 text-[13px] text-ink-soft">
              <span aria-hidden="true">•</span>
              <span className="text-ink">{src.departmentCode}</span>
              {src.deliverableLabel ? <span>— {src.deliverableLabel}</span> : null}
              <span className="text-xs">({src.contributionId})</span>
            </li>
          ))}
        </ul>
      </div>

      <p className="m-0 mt-3 text-xs text-ink-soft">
        Aperçu rendu dans la plateforme — aucun contenu n'est envoyé à un service externe (résidence des données).
      </p>
    </div>
  );
}
