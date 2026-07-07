// BC-04 — Écran « Consolidation & assemblage du document final » (US-040, US-041, US-043).
//
// REFONTE UI (ADR-024, lane BC-04/BC-05) : reconstruit en Tailwind + DaisyUI (thème « edatadoc »). Il
// n'utilise PLUS @fluentui/react-components : il assemble la couche FONDATION (Field/Select, Skeleton,
// EmptyState/ErrorState/PermissionDeniedState, StatusBadge, SourceOfTruthBadge) + des utilitaires Tailwind
// là où la maquette diverge. Cible visuelle : livrables/02-ui/prototypes/consolidation-assemblage-document.html.
//
// La LOGIQUE et le CÂBLAGE sont conservés : P03 (pivot DataDoc) sélectionne les Contributions retenables
// (R-CON-03, filtrées serveur), assemble un Final Document par DocumentType/Grouping (« Generate Document »),
// puis voit la version faisant foi via le SourceOfTruthBadge (calcul serveur, RUX3) et peut la soumettre au
// sign-off (US-044 -> écran 13). La soumission FIGE la version (R-FIN-04).
//
// États complets (R2, aucun cul-de-sac) : chargement (skeleton), vide (message + sortie vers le suivi des
// demandes), succès, erreur (Réessayer sans perdre la sélection), permission refusée (retour, sans fuite).
// A11y (R3) : sélection au clavier, focus visible, statut jamais par la couleur seule, live regions pour
// l'état de génération. Aucune décision d'accès côté client : tout est appliqué serveur.

import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  ErrorState,
  Field,
  PermissionDeniedState,
  Select,
  Skeleton,
  StatusBadge,
} from '../../src/foundation';
import type {
  ContributionOptionView,
  DocumentsApi,
  FinalDocumentReceiptView,
} from './documentsApi';
import {
  confidentialityLabel,
  documentTypeLabel,
  documentTypeLabels,
  groupingLabel,
  groupingLabels,
  type DocumentTypeCode,
  type GroupingCode,
} from './documentsLabels';
import { SourceOfTruthBadge } from './SourceOfTruthBadge';
import { UploadFinalDocument } from './UploadFinalDocument';
import { moveItem, toggleSelection } from './assemblyOrder';

type ListState = 'loading' | 'ready' | 'empty' | 'error' | 'forbidden';
type GenState = 'idle' | 'generating' | 'done' | 'error';

const IconAssemble = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M12 3v12M7 10l5 5 5-5M5 21h14" /></svg>
);
const IconSubmit = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M5 12h14M13 6l6 6-6 6" /></svg>
);

export interface ConsolidationAssemblyProps {
  api: DocumentsApi;
  missionId: string;
  /** Sortie vers le suivi des demandes (écran 11) quand aucun input n'est reçu — pas de cul-de-sac. */
  onGoToRequests?: () => void;
  /** Après soumission au sign-off : navigation vers l'écran d'approbation (US-050/051/052, écran 13). */
  onSubmittedForSignOff?: (finalDocId: string) => void;
}

export function ConsolidationAssembly({ api, missionId, onGoToRequests, onSubmittedForSignOff }: ConsolidationAssemblyProps) {
  const [listState, setListState] = useState<ListState>('loading');
  const [contributions, setContributions] = useState<ContributionOptionView[]>([]);
  // US-041 — Sélection ORDONNÉE : l'ordre des identifiants EST l'ordre des sections du document final.
  // `AssembleDocumentCommand.ContributionIds` (IReadOnlyList) préserve cet ordre côté serveur.
  const [selectedIds, setSelectedIds] = useState<string[]>([]);
  const [documentType, setDocumentType] = useState<DocumentTypeCode>('BriefingNote');
  const [grouping, setGrouping] = useState<GroupingCode>('ByType');
  const [genState, setGenState] = useState<GenState>('idle');
  const [receipt, setReceipt] = useState<FinalDocumentReceiptView | null>(null);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setListState('loading');

    const result = await api.listSelectableContributions(missionId, { documentType }, controller.signal);
    if (controller.signal.aborted) return;

    switch (result.kind) {
      case 'ok':
        setContributions(result.value);
        setListState(result.value.length === 0 ? 'empty' : 'ready');
        break;
      case 'forbidden':
      case 'notfound':
        setListState('forbidden'); // neutre : aucune révélation d'existence hors périmètre
        break;
      default:
        setListState('error');
    }
  }, [api, missionId, documentType]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  const toggle = (id: string) => setSelectedIds((prev) => toggleSelection(prev, id));
  const move = (index: number, dir: -1 | 1) => setSelectedIds((prev) => moveItem(prev, index, dir));

  const canGenerate = selectedIds.length > 0 && genState !== 'generating';

  // Sections retenues DANS L'ORDRE choisi (jointure ordonnée sélection → vue de la contribution).
  const orderedSelection = useMemo(
    () =>
      selectedIds
        .map((id) => contributions.find((c) => c.contributionId === id))
        .filter((c): c is ContributionOptionView => c != null),
    [selectedIds, contributions],
  );

  const generate = async () => {
    if (!canGenerate) return;
    setGenState('generating');
    const result = await api.assemble({
      missionId,
      documentType,
      grouping,
      contributionIds: selectedIds,
    });
    switch (result.kind) {
      case 'ok':
        setReceipt(result.value);
        setGenState('done');
        break;
      default:
        // La sélection est CONSERVÉE (aucune perte) pour permettre un Réessayer.
        setGenState('error');
    }
  };

  const submitForSignOff = async () => {
    if (!receipt) return;
    const result = await api.submitForSignOff(receipt.finalDocId, receipt.versionId);
    // Navigation vers l'écran 13 (sign-off) UNIQUEMENT si la soumission serveur a réussi. On ouvre le panneau
    // sur l'identité du Sign-off RÉEL renvoyée par le serveur (T-006-F1), pas le finalDocId.
    if (result.kind === 'ok') onSubmittedForSignOff?.(result.value.signOffId ?? receipt.finalDocId);
  };

  const typeOptions = useMemo(
    () => (Object.keys(documentTypeLabels) as DocumentTypeCode[]).map((code) => ({ code, label: documentTypeLabel(code) })),
    [],
  );

  const groupingOptions = useMemo(
    () => (Object.keys(groupingLabels) as GroupingCode[]).map((code) => ({ code, label: groupingLabel(code) })),
    [],
  );

  return (
    <section aria-labelledby="assembly-title" lang="fr">
      <div className="crumb"><a href={`#/missions/${encodeURIComponent(missionId)}`}>Espace mission</a> › Consolidation</div>
      <div className="pagehead">
        <h1 id="assembly-title">Consolidation &amp; assemblage du document final</h1>
        <p className="sub">
          Sélectionnez les inputs reçus, assemblez le document final puis soumettez-le au sign-off.
          <span className="ml-1 text-ink-soft">· Consolidate &amp; assemble the final document</span>
        </p>
      </div>

      {/* Sélecteurs Type de document + Regroupement (VO DocumentType / Grouping). Changer le regroupement
          produit un document final distinct (clé Source of Truth : Mission, DocumentType, Grouping). */}
      <div className="flex flex-wrap gap-4">
        <div className="min-w-[240px]">
          <Field label="Type de document / Document Type">
            {({ controlId }) => (
              <Select
                id={controlId}
                aria-label="Type de document"
                value={documentType}
                onChange={(e) => setDocumentType(e.target.value as DocumentTypeCode)}
              >
                {typeOptions.map((o) => (
                  <option key={o.code} value={o.code}>{o.label.fr}</option>
                ))}
              </Select>
            )}
          </Field>
        </div>
        <div className="min-w-[240px]">
          <Field label="Regroupement / Grouping">
            {({ controlId }) => (
              <Select
                id={controlId}
                aria-label="Regroupement de l'assemblage"
                value={grouping}
                onChange={(e) => setGrouping(e.target.value as GroupingCode)}
              >
                {groupingOptions.map((o) => (
                  <option key={o.code} value={o.code}>{o.label.fr}</option>
                ))}
              </Select>
            )}
          </Field>
        </div>
      </div>

      <div className="mt-5">
        {listState === 'loading' && (
          <Skeleton lines={3} variant="row" label="Chargement des inputs reçus" />
        )}

        {listState === 'ready' && (
          <div className="card">
            <fieldset className="m-0 border-0 p-0">
              <legend className="mb-3 text-[15px] font-semibold text-ink">
                Inputs reçus <span className="font-normal text-ink-soft">· Received inputs</span>
              </legend>
              <ul className="m-0 list-none p-0">
                {contributions.map((c) => {
                  const conf = confidentialityLabel(c.classification);
                  return (
                    <li key={c.contributionId} className="flex items-center gap-3 border-b border-stroke-soft py-2.5 last:border-b-0">
                      <label className="flex flex-1 items-center gap-3">
                        <input
                          type="checkbox"
                          className="h-4 w-4 accent-brand"
                          checked={selectedIds.includes(c.contributionId)}
                          onChange={() => toggle(c.contributionId)}
                        />
                        <span>
                          {c.departmentCode} — {c.deliverableLabel ?? documentTypeLabel(c.deliverableType ?? '').fr}
                        </span>
                      </label>
                      {conf.tone !== 'none' && (
                        <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>
                          {conf.fr}
                        </StatusBadge>
                      )}
                    </li>
                  );
                })}
              </ul>
            </fieldset>
          </div>
        )}

        {/* US-041 — Ordre des sections (réordonnancement clavier) + Aperçu léger in-app (ADR-028). Rendus
            dès qu'au moins une contribution est retenue ; l'ordre affiché EST celui envoyé à l'assemblage. */}
        {listState === 'ready' && orderedSelection.length > 0 && (
          <div className="mt-5 grid grid-cols-1 gap-4 lg:grid-cols-2">
            <SectionOrder items={orderedSelection} onMove={move} />
            <AssemblyPreview items={orderedSelection} documentType={documentType} grouping={grouping} />
          </div>
        )}

        {listState === 'empty' && (
          <div className="card">
            <div className="py-4 text-center text-ink-soft" role="status">
              <h4 className="m-0 mb-1.5 text-[15px] text-ink">Aucun input reçu pour l'instant <span className="font-normal text-ink-soft">· No inputs received yet</span></h4>
              <p className="m-0 mb-4">Les contributions apparaîtront ici dès leur soumission par les Directions.</p>
              {onGoToRequests && (
                <button type="button" className="btn primary" onClick={onGoToRequests}>Voir le suivi des demandes</button>
              )}
            </div>
          </div>
        )}

        {listState === 'error' && (
          <ErrorState
            title="Erreur de chargement"
            description="Impossible de charger les inputs reçus."
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        )}

        {listState === 'forbidden' && (
          <PermissionDeniedState
            title="Accès non autorisé"
            description="Cette mission n'est pas accessible avec votre profil. Le serveur reste l'autorité."
            action={{ label: 'Retour à l’espace mission', onClick: () => onGoToRequests?.() }}
          />
        )}
      </div>

      {/* Barre d'actions basse : assemblage puis (après génération) soumission au sign-off. */}
      {listState === 'ready' && (
        <div className="mt-4">
          <button type="button" className="btn primary" disabled={!canGenerate} onClick={() => void generate()}>
            {IconAssemble}Assembler / Generate Document
          </button>

          {genState === 'generating' && (
            <div role="status" aria-live="polite" aria-busy="true" className="mt-3 text-ink-soft">
              Génération du document final…
            </div>
          )}

          {genState === 'error' && (
            <div role="alert" className="errorstate mt-3 !py-4 !text-left" style={{ padding: '12px 16px' }}>
              <h4 className="!mb-1">Échec de l'assemblage</h4>
              <p className="!mb-3">Votre sélection est conservée.</p>
              <button type="button" className="btn" onClick={() => void generate()}>Réessayer</button>
            </div>
          )}

          {genState === 'done' && receipt && (
            <div role="status" aria-live="polite" className="mt-3">
              <p className="mb-2 font-semibold text-ink">Document final généré.</p>
              {/* Version faisant foi candidate (non signée) -> badge « en attente d'approbation ». */}
              <SourceOfTruthBadge
                state={receipt.isCurrentSourceOfTruth ? 'PendingApproval' : 'Superseded'}
                ordinal={receipt.ordinal}
              />
              <div className="mt-3">
                <button type="button" className="btn primary" onClick={() => void submitForSignOff()}>
                  {IconSubmit}Soumettre au sign-off / Submit for sign-off
                </button>
              </div>
            </div>
          )}
        </div>
      )}

      {/* US-042 — Upload manuel d'un Final Document (alternative à l'assemblage). Indépendant de la liste
          des inputs ; masqué seulement en « forbidden » (permission refusée). Le refus reste appliqué
          serveur (un upload sur mission non habilitée renverrait 403). */}
      {listState !== 'forbidden' && (
        <UploadFinalDocument
          api={api}
          missionId={missionId}
          documentType={documentType}
          grouping={grouping}
          onSubmittedForSignOff={onSubmittedForSignOff}
        />
      )}
    </section>
  );
}

/** Libellé « Direction source + deliverable » d'une contribution retenue (réutilisé ordre + aperçu). */
function sectionLabel(c: ContributionOptionView): string {
  const deliverable = c.deliverableLabel ?? documentTypeLabel(c.deliverableType ?? '').fr;
  return `${c.departmentCode} — ${deliverable}`;
}

export interface SectionOrderProps {
  /** Contributions retenues DANS L'ORDRE d'assemblage. */
  items: ContributionOptionView[];
  /** Déplace la section à `index` d'un cran (dir=-1 monter, +1 descendre). */
  onMove: (index: number, dir: -1 | 1) => void;
}

/**
 * US-041 — Zone « Ordre des sections ». Réordonnancement opérable CLAVIER (vrais boutons monter/descendre)
 * + annonce `aria-live` de la nouvelle composition. Composant PUR (testable SSR). Le drag & drop est une
 * commodité optionnelle ; l'alternative clavier (boutons) est la voie a11y de référence (R3, spec l.94).
 */
export function SectionOrder({ items, onMove }: SectionOrderProps) {
  return (
    <section className="card" aria-labelledby="section-order-title">
      <h2 id="section-order-title" className="m-0 mb-1 text-[15px] font-semibold text-ink">
        Ordre des sections <span className="font-normal text-ink-soft">· Section order</span>
      </h2>
      <p className="m-0 mb-3 text-xs text-ink-soft">
        Ajustez l’ordre des sections du document final. L’ordre ci-dessous est celui de l’assemblage.
      </p>
      <ol className="m-0 flex list-none flex-col gap-2 p-0">
        {items.map((c, i) => (
          <li
            key={c.contributionId}
            className="flex items-center gap-3 rounded-m border border-stroke px-3 py-2.5"
          >
            <span
              className="flex h-6 w-6 flex-none items-center justify-center rounded-s bg-brand-subtle text-xs font-semibold text-brand"
              aria-hidden="true"
            >
              {i + 1}
            </span>
            <span className="flex-1 text-[13px] text-ink">{sectionLabel(c)}</span>
            <div className="flex flex-none gap-1">
              <button
                type="button"
                className="btn ghost !px-2 !py-1"
                disabled={i === 0}
                onClick={() => onMove(i, -1)}
                aria-label={`Monter la section ${i + 1} : ${sectionLabel(c)}`}
              >
                <span aria-hidden="true">↑</span>
              </button>
              <button
                type="button"
                className="btn ghost !px-2 !py-1"
                disabled={i === items.length - 1}
                onClick={() => onMove(i, 1)}
                aria-label={`Descendre la section ${i + 1} : ${sectionLabel(c)}`}
              >
                <span aria-hidden="true">↓</span>
              </button>
            </div>
          </li>
        ))}
      </ol>
      {/* Région live : annonce la composition ordonnée après chaque déplacement (R3, spec l.94). */}
      <p role="status" aria-live="polite" className="visually-hidden">
        Ordre des sections : {items.map((c, i) => `${i + 1}. ${sectionLabel(c)}`).join(' ; ')}.
      </p>
    </section>
  );
}

export interface AssemblyPreviewProps {
  items: ContributionOptionView[];
  documentType: DocumentTypeCode;
  grouping: GroupingCode;
}

/**
 * US-041 — Aperçu LÉGER in-app (ADR-028) : récapitulatif ORDONNÉ des sections retenues (rang + Direction
 * source + libellé). Le rendu binaire complet du document reste un seam M365/SharePoint (résidence des
 * données, G0 q8) — non récupéré ni envoyé à un service externe. Composant PUR (testable SSR).
 */
export function AssemblyPreview({ items, documentType, grouping }: AssemblyPreviewProps) {
  return (
    <section className="card" aria-labelledby="assembly-preview-title" aria-live="polite">
      <h2 id="assembly-preview-title" className="m-0 mb-1 text-[15px] font-semibold text-ink">
        Aperçu <span className="font-normal text-ink-soft">· Preview</span>
      </h2>
      <p className="m-0 mb-3 text-xs text-ink-soft">
        {documentTypeLabel(documentType).fr} · {groupingLabel(grouping).fr} — {items.length} section
        {items.length > 1 ? 's' : ''}.
      </p>
      <ol className="m-0 flex list-none flex-col gap-1.5 p-0">
        {items.map((c, i) => (
          <li key={c.contributionId} className="flex items-baseline gap-2 text-[13px]">
            <span className="text-ink-soft">{i + 1}.</span>
            <span className="text-ink">{sectionLabel(c)}</span>
          </li>
        ))}
      </ol>
      <p className="m-0 mt-3 text-xs text-ink-soft">
        Aperçu rendu dans la plateforme (M365/SharePoint) — aucun contenu n’est envoyé à un service externe.
      </p>
    </section>
  );
}
