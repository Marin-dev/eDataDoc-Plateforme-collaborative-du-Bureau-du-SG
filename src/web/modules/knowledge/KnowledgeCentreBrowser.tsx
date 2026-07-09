// BC-06 · Écran Knowledge Centre — Parcours par catégories (US-081) + Réutiliser un contenu antérieur (US-082).
// Réf. maquette : livrables/02-ui/prototypes/knowledge-centre.html ; spec : livrables/02-ui/ecrans/knowledge-centre.md.
//
// REFONTE UI (ADR-024) : reconstruit en fondation eDataDoc (Tailwind + DaisyUI, thème « edatadoc »). Plus
// AUCUN @fluentui/react-components : la couche partagée (index.css : .card, .badge, .btn, .empty/.errorstate,
// .skeleton, .select, .field) + les composants fondation portent le rendu. La LOGIQUE et le CÂBLAGE sont
// conservés : `knowledgeCentreApi` (browse / reuse / listEditableMissions) contre le back local (:5000).
//
// Deux zones :
//   • Parcours (US-081) : entrées habilitées regroupées par catégorie (Rapports de mission, Références, Modèles,
//     Lignes directrices, Documents corporate clés). Seul le contenu autorisé pour l'Access Profile courant est
//     rendu (R-SRC-02, cloisonnement CÔTÉ SERVEUR — une entrée hors périmètre n'existe pas dans la réponse) ;
//     un Mission Report n'apparaît que s'il est Published (R-REP-02).
//   • Réemploi (US-082) : sélection d'une entrée → aperçu + « Réutiliser dans une mission », RENDU uniquement
//     pour un rôle habilité (P03) — R5 : non rendu (pas grisé) pour les autres rôles. Le choix de la mission
//     cible s'ouvre dans une MODALE accessible (composant fondation `Dialog` : focus piégé, Échap = annuler,
//     retour du focus à l'ouvrant — spec knowledge-centre.md l.42/96, R-AUDIT-09). Cible = SÉLECTEUR des
//     missions ÉDITABLES filtrées serveur (zéro cul-de-sac).
//
// Couverture d'états (R2) : Chargement / Vide (sortie vers la recherche) / Succès / Erreur (reprise) /
// Permission refusée (accès direct non habilité → 404 neutre serveur). A11y (R3) : régions live, badges
// jamais couleur seule (icône + libellé), focus visible, libellés FR + canonique EN (R4).

import { useCallback, useEffect, useRef, useState } from 'react';
import { Dialog, EmptyState, ErrorState, Skeleton, StatusBadge, Tabs, type TabItem } from '../../src/foundation';
import type {
  EditableMissionView,
  KnowledgeCentreApi,
  KnowledgeCentreEntryView,
  KnowledgeCentreView,
} from './knowledgeCentreApi';
import { knowledgeCategoryLabel, knowledgeCentreEntityLabels } from './knowledgeCentreLabels';
import { confidentialityLabel } from './knowledgeLabels';
import { DataDocWallPanel } from './DataDocWallPanel';
import { DirectoryPanel } from './DirectoryPanel';
import { DocumentViewer, type DocumentViewerSource, type ViewerConfidentiality } from '../documents/DocumentViewer';

/** Confidentialité (code serveur) → confidentialité visuelle du visualiseur E4 (filigrane + badge). */
const VIEWER_CONF: Record<string, ViewerConfidentiality> = {
  PublicInternal: 'public',
  Confidential: 'confidential',
  HighlyConfidential: 'highly',
};

type Phase = 'loading' | 'ready' | 'error';

export interface KnowledgeCentreBrowserProps {
  api: KnowledgeCentreApi;
  /** US-082 : réutilisation réservée P03 (R5). Le serveur reste l'autorité — ceci ne conditionne que le RENDU. */
  canReuse: boolean;
  /** O4 : publication d'annonce du DataDoc Wall réservée P03/P07 (R5). Ne conditionne que le RENDU du CTA. */
  canPublishWall?: boolean;
  /** O4 : gestion des annuaires réservée P05/P07 (R5). Ne conditionne que le RENDU de l'action. */
  canManageDirectory?: boolean;
  /** Sortie « zéro cul-de-sac » depuis l'état Vide (revenir à la recherche). */
  onExitToSearch?: () => void;
  /** Navigation vers la mission cible après un réemploi abouti (traçabilité de l'origine). */
  onOpenMission?: (missionId: string) => void;
}

const IconSearch = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
    <circle cx="11" cy="11" r="7" />
    <path d="m21 21-4.3-4.3" />
  </svg>
);

/**
 * O4 — Knowledge Centre en SOUS-ONGLETS (sobriété R6 : pas de nouvelle entrée de nav ; tout reste sous
 * `/knowledge-centre`). Trois sections : Parcourir (mémoire documentaire US-081/082, existant) · DataDoc Wall
 * (fil d'annonces O4) · Annuaires (répertoires Contacts / Hôtels O4). Le patron fondation `Tabs` porte le
 * `role="tablist"` (roving tabindex, flèches/Home/End — R3).
 */
export function KnowledgeCentreBrowser({
  api,
  canReuse,
  canPublishWall = false,
  canManageDirectory = false,
  onExitToSearch,
  onOpenMission,
}: KnowledgeCentreBrowserProps) {
  const sectionTabs: TabItem[] = [
    {
      id: 'parcourir',
      label: 'Parcourir',
      en: 'Browse',
      panel: (
        <ParcoursPanel api={api} canReuse={canReuse} onExitToSearch={onExitToSearch} onOpenMission={onOpenMission} />
      ),
    },
    {
      id: 'wall',
      label: 'DataDoc Wall',
      en: "Bureau's news wall",
      panel: <DataDocWallPanel api={api} canPublish={canPublishWall} />,
    },
    {
      id: 'annuaires',
      label: 'Annuaires',
      en: 'Directories',
      panel: <DirectoryPanel api={api} canManage={canManageDirectory} />,
    },
  ];

  return (
    <section aria-labelledby="kc-title" lang="fr">
      <div className="crumb">
        <a href="#/">Connaissance</a> › Knowledge Centre
      </div>
      <div className="pagehead">
        <div className="pagehead-row">
          <div>
            <h1 id="kc-title" title="Centre de connaissances">
              Knowledge Centre
            </h1>
            <div className="sub" title="Access Profile">
              Mémoire organisationnelle, actualités du Bureau et annuaires, filtrés selon votre profil d’accès.
              <span className="v">· Centre de connaissances</span>
            </div>
          </div>
          {/* Pont vers la Recherche (BC-07) — distinct du parcours. */}
          {onExitToSearch && (
            <div className="actions">
              <button type="button" className="btn" onClick={onExitToSearch}>
                {IconSearch}Rechercher
              </button>
            </div>
          )}
        </div>
      </div>

      <div className="mt-2">
        <Tabs label="Sections du Knowledge Centre" tabs={sectionTabs} />
      </div>
    </section>
  );
}

export interface ParcoursPanelProps {
  api: KnowledgeCentreApi;
  canReuse: boolean;
  onExitToSearch?: () => void;
  onOpenMission?: (missionId: string) => void;
}

/** Sous-onglet « Parcourir » (US-081/082) : parcours par catégories + réemploi. Logique de l'écran d'origine. */
export function ParcoursPanel({ api, canReuse, onExitToSearch, onOpenMission }: ParcoursPanelProps) {
  const [phase, setPhase] = useState<Phase>('loading');
  const [view, setView] = useState<KnowledgeCentreView | null>(null);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setPhase('loading');

    const result = await api.browse(controller.signal);
    if (controller.signal.aborted) return;

    if (result.kind === 'ok') {
      setView(result.value);
      setPhase('ready');
      return;
    }
    // Le parcours ne renvoie jamais 403 (le cloisonnement filtre en amont) : toute non-réussite = Erreur récupérable.
    setPhase('error');
  }, [api]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  return (
    <div lang="fr">
      <div role="status" aria-live="polite">
        {phase === 'loading' && (
          <div aria-busy="true">
            <Skeleton lines={1} variant="row" label="Chargement du Knowledge Centre" />
            <div className="mt-4 grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-3">
              <div className="card">
                <Skeleton lines={4} />
              </div>
              <div className="card">
                <Skeleton lines={4} />
              </div>
              <div className="card">
                <Skeleton lines={4} />
              </div>
            </div>
          </div>
        )}

        {phase === 'error' && (
          <div className="card">
            <ErrorState
              title="Knowledge Centre momentanément indisponible"
              description="Une erreur est survenue lors du chargement. Vous pouvez réessayer."
              action={{ label: 'Réessayer', onClick: () => void load() }}
            />
          </div>
        )}

        {phase === 'ready' && view && (
          <span>
            {view.totalVisible} contenu{view.totalVisible > 1 ? 's' : ''} réutilisable
            {view.totalVisible > 1 ? 's' : ''} accessible{view.totalVisible > 1 ? 's' : ''}.
          </span>
        )}
      </div>

      {phase === 'ready' && view && (
        <KnowledgeCentreBody
          api={api}
          view={view}
          canReuse={canReuse}
          onExitToSearch={onExitToSearch}
          onOpenMission={onOpenMission}
        />
      )}
    </div>
  );
}

export interface KnowledgeCentreBodyProps {
  api: KnowledgeCentreApi;
  view: KnowledgeCentreView;
  canReuse: boolean;
  onExitToSearch?: () => void;
  onOpenMission?: (missionId: string) => void;
}

export function KnowledgeCentreBody({ api, view, canReuse, onExitToSearch, onOpenMission }: KnowledgeCentreBodyProps) {
  const [selected, setSelected] = useState<KnowledgeCentreEntryView | null>(null);

  // État Vide — aucune entrée habilitée. Sortie explicite (zéro cul-de-sac) ; aucune existence de contenu non
  // autorisé n'est suggérée (R5 / R-SRC-02).
  if (view.isEmpty) {
    return (
      <div className="card mt-4">
        <EmptyState
          title="Aucun contenu réutilisable pour votre profil"
          description="Aucune entrée du Knowledge Centre n’est accessible avec votre Access Profile pour l’instant."
          action={{ label: 'Revenir à la recherche', onClick: () => onExitToSearch?.() }}
          glyph="📚"
        />
      </div>
    );
  }

  // US-081 — Navigation PAR CATÉGORIES en `.catnav` role=tablist (patron fondation Tabs : roving tabindex,
  // flèches ←/→, Home/End) avec COMPTEUR par catégorie. Une catégorie = un onglet ; son panneau = la grille
  // de cartes. Réutilise le composant fondation (aucun tablist ad hoc, R1). Chaque tab porte son EN canonique.
  const categoryTabs: TabItem[] = view.categories.map((group) => {
    const cat = knowledgeCategoryLabel(group.category);
    return {
      id: group.category,
      label: `${cat.fr} (${group.entries.length})`,
      en: cat.en,
      panel: (
        <ul
          aria-label={`${cat.fr} (${cat.en}) — ${group.entries.length} élément${group.entries.length > 1 ? 's' : ''}`}
          className="grid grid-cols-1 gap-4 md:grid-cols-2"
        >
          {group.entries.map((e) => (
            <li key={e.entryId}>
              <EntryCard
                entry={e}
                selected={selected?.entryId === e.entryId}
                canReuse={canReuse}
                onSelect={() => setSelected(e)}
              />
            </li>
          ))}
        </ul>
      ),
    };
  });

  return (
    <div className="mt-4 flex flex-wrap items-start gap-6">
      {/* Zone parcours par catégories (US-081) — navigation clavier par onglets + compteurs. */}
      <div className="catnav flex min-w-[320px] flex-[2_1_420px] flex-col gap-4">
        <Tabs label="Catégories du Knowledge Centre" tabs={categoryTabs} />

        {onExitToSearch && (
          <div>
            <button type="button" className="btn ghost" onClick={onExitToSearch}>
              ← Revenir à la recherche
            </button>
          </div>
        )}
      </div>

      {/* Zone aperçu + réemploi (US-082). */}
      <aside className="sticky top-4 min-w-[280px] flex-[1_1_300px]" aria-label="Aperçu et réutilisation">
        <ReusePanel api={api} entry={selected} canReuse={canReuse} onOpenMission={onOpenMission} />
      </aside>
    </div>
  );
}

/** Carte d'entrée (patron maquette « .kcard ») : titre + confidentialité (jamais couleur seule, R3) + réemploi. */
function EntryCard({
  entry,
  selected,
  canReuse,
  onSelect,
}: {
  entry: KnowledgeCentreEntryView;
  selected: boolean;
  canReuse: boolean;
  onSelect: () => void;
}) {
  const conf = confidentialityLabel(entry.confidentiality);
  return (
    <article
      className={`card flex h-full flex-col gap-3 ${selected ? 'border-brand shadow-raised' : ''}`}
      aria-current={selected ? 'true' : undefined}
    >
      <div className="flex items-start justify-between gap-2.5">
        <span
          className="flex h-10 w-10 flex-none items-center justify-center rounded-s bg-brand-subtle text-brand [&>svg]:h-[22px] [&>svg]:w-[22px]"
          aria-hidden="true"
        >
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
            <path d="M6 2h9l5 5v15H6z" />
            <path d="M14 2v6h6" />
          </svg>
        </span>
        {conf.tone !== 'none' && (
          <span aria-label={`Confidentialité : ${conf.fr} (${conf.en})`}>
            <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>
              <span aria-hidden="true">🔒 </span>
              {conf.fr}
            </StatusBadge>
          </span>
        )}
      </div>

      <h3 className="m-0 text-[15px] font-semibold">{entry.title}</h3>
      {/* Département affiché « Direction » (ADR-023 / design-system) ; EN canonique en title/aria (R4). */}
      {entry.department && (
        <p className="m-0 text-xs text-ink-soft" title="Department">
          <span aria-label={`Direction : ${entry.department} (Department)`}>Direction : {entry.department}</span>
        </p>
      )}

      <div className="mt-auto flex items-center justify-between gap-2 border-t border-stroke-soft pt-3">
        <span className="text-xs text-ink-soft">
          {knowledgeCentreEntityLabels.reuseCount.fr} : {entry.reuseCount}
        </span>
        <div className="flex gap-1.5">
          <button
            type="button"
            className="btn ghost"
            onClick={onSelect}
            aria-pressed={selected}
            aria-label={`Aperçu de « ${entry.title} »`}
          >
            Aperçu
          </button>
          {/* US-082 — « Réutiliser » RÉSERVÉ P03 : non rendu (pas grisé) pour les autres rôles (R5). Sélectionne
              l'entrée → aperçu latéral, d'où le déclencheur ouvre la MODALE de choix de mission cible (Dialog). */}
          {canReuse && (
            <button type="button" className="btn primary" onClick={onSelect} title={knowledgeCentreEntityLabels.reuse.en}>
              Réutiliser
            </button>
          )}
        </div>
      </div>
    </article>
  );
}

export interface ReusePanelProps {
  api: KnowledgeCentreApi;
  entry: KnowledgeCentreEntryView | null;
  canReuse: boolean;
  onOpenMission?: (missionId: string) => void;
}

/** Panneau d'aperçu d'une entrée + action de réutilisation (US-082). */
export function ReusePanel({ api, entry, canReuse, onOpenMission }: ReusePanelProps) {
  const [target, setTarget] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [receipt, setReceipt] = useState<{ missionId: string; newReuseCount: number } | null>(null);
  // US-082 (R-AUDIT-09) : le choix de la mission cible se fait dans une MODALE accessible (spec
  // knowledge-centre.md l.42/96 : focus piégé, Échap = annuler, retour du focus à l'ouvrant). Le composant
  // fondation `Dialog` porte ce comportement (aucune modale ad hoc — R1).
  const [pickerOpen, setPickerOpen] = useState(false);

  // F5 / US-082 — Missions ÉDITABLES par l'utilisateur : SÉLECTEUR alimenté CÔTÉ SERVEUR (remplace la saisie
  // d'ID libre, source d'erreurs de frappe / d'ID inexistant). Chaque option est réellement acceptée par la
  // réutilisation (pas de cul-de-sac). Chargé une seule fois quand le réemploi est ouvert au rôle courant.
  const [targets, setTargets] = useState<EditableMissionView[]>([]);
  const [targetsPhase, setTargetsPhase] = useState<'loading' | 'ready' | 'error'>('loading');

  const loadTargets = useCallback(
    async (signal?: AbortSignal) => {
      setTargetsPhase('loading');
      const result = await api.listEditableMissions(signal);
      if (signal?.aborted) return;
      if (result.kind === 'ok') {
        setTargets(result.value);
        // Présélectionne la première mission éditable (conserve la sélection courante si toujours valide).
        setTarget((t) => (t && result.value.some((m) => m.missionId === t) ? t : result.value[0]?.missionId ?? ''));
        setTargetsPhase('ready');
      } else {
        setTargetsPhase('error');
      }
    },
    [api],
  );

  useEffect(() => {
    if (!canReuse) return;
    const ctrl = new AbortController();
    void loadTargets(ctrl.signal);
    return () => ctrl.abort();
  }, [canReuse, loadTargets]);

  // Réinitialise l'accusé/erreur quand on change d'entrée (via l'identité de l'entrée sélectionnée).
  const entryId = entry?.entryId ?? null;
  useEffect(() => {
    setError(null);
    setReceipt(null);
    setPickerOpen(false); // referme la modale de réemploi quand on change d'entrée sélectionnée.
  }, [entryId]);

  if (!entry) {
    return (
      <div className="card">
        <p className="m-0 text-ink-soft">Sélectionnez un contenu pour l’aperçu{canReuse ? ' et le réemploi.' : '.'}</p>
      </div>
    );
  }

  const cat = knowledgeCategoryLabel(entry.category);
  const conf = confidentialityLabel(entry.confidentiality);

  // E5 — Source de l'aperçu VISUALISEUR E4 (panneau docké) de la ressource sélectionnée. Le contenu binaire
  // du Knowledge n'est pas encore servi (chantier back E5 / IReuseTargetGateway — cahier §7) : on rend donc un
  // aperçu TEXTE lisible (métadonnées + provenance) via `inlineText`, échappé au sink par React. Dès que le
  // back exposera un `contentUrl`, il suffira de le brancher ici pour un rendu binaire réel (image/PDF).
  const viewerSource: DocumentViewerSource = {
    filename: entry.title,
    contentType: 'text/plain',
    confidentiality: VIEWER_CONF[entry.confidentiality] ?? 'public',
    inlineText:
      `${entry.title}\n` +
      `Catégorie : ${cat.fr}\n` +
      (entry.department ? `Direction : ${entry.department}\n` : '') +
      `Confidentialité : ${conf.fr}\n` +
      `${knowledgeCentreEntityLabels.reuseCount.fr} : ${entry.reuseCount}\n\n` +
      `Aperçu de la ressource du Knowledge Centre. Le contenu détaillé est consultable dans la mission ` +
      `après réutilisation ; l'origine (provenance) est tracée.`,
  };

  const reuse = async () => {
    setError(null);
    if (target.trim().length === 0) {
      setError('Sélectionnez la mission cible avant de réutiliser le contenu.');
      return;
    }
    setBusy(true);
    const result = await api.reuse(entry.entryId, { targetMissionId: target.trim() });
    setBusy(false);
    switch (result.kind) {
      case 'ok':
        setReceipt({ missionId: result.value.targetMissionId, newReuseCount: result.value.newReuseCount });
        setPickerOpen(false); // réemploi abouti → ferme la modale, l'accusé s'affiche dans le panneau.
        break;
      case 'invalid':
        setError(result.message ?? 'Mission cible invalide.');
        break;
      case 'forbidden':
        // Refus NEUTRE : hors droits (rôle, cloisonnement de la source, ou mission non éditable).
        setError('Réutilisation non autorisée : contenu hors de votre périmètre ou mission cible non éditable.');
        break;
      case 'notfound':
        setError('Ce contenu n’est plus disponible.');
        break;
      default:
        setError('La réutilisation a échoué. Aucune modification n’a été enregistrée, vous pouvez réessayer.');
    }
  };

  return (
    <div className="card flex flex-col gap-3">
      <div>
        <p className="m-0 text-xs text-ink-soft" title={cat.en}>
          {cat.fr}
        </p>
        <p className="m-0 mt-0.5 font-semibold">{entry.title}</p>
      </div>

      <div className="flex flex-wrap gap-2">
        {conf.tone !== 'none' && (
          <span aria-label={`Confidentialité : ${conf.fr} (${conf.en})`}>
            <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>
              <span aria-hidden="true">🔒 </span>
              {conf.fr}
            </StatusBadge>
          </span>
        )}
        <span aria-label={`${knowledgeCentreEntityLabels.reuseCount.fr} : ${entry.reuseCount}`}>
          <StatusBadge tone="info" en={knowledgeCentreEntityLabels.reuseCount.en}>
            {knowledgeCentreEntityLabels.reuseCount.fr} : {entry.reuseCount}
          </StatusBadge>
        </span>
      </div>

      {/* E5 — Panneau d'aperçu VISUALISEUR E4 (docké) de la ressource sélectionnée. Toolbar + confidentialité +
          filigrane si classifié. Le rendu du contenu reste in-app (aucune redirection externe). */}
      <div className="h-[320px]">
        <DocumentViewer source={viewerSource} variant="docked" title={`Aperçu — ${entry.title}`} />
      </div>

      <p className="m-0 text-xs text-ink-soft">
        Aperçu rendu dans la plateforme — aucun contenu n’est envoyé à un service externe (résidence des données).
      </p>

      {receipt && (
        <div role="status" aria-live="polite">
          <div className="rounded-m border border-success bg-success-bg p-3 text-[13px] text-success">
            <strong>Contenu réutilisé.</strong> Élément ajouté à la mission {receipt.missionId}. Réutilisations :{' '}
            {receipt.newReuseCount}. L’origine est tracée.
            {onOpenMission && (
              <div className="mt-2">
                <button type="button" className="btn ghost" onClick={() => onOpenMission(receipt.missionId)}>
                  Ouvrir la mission
                </button>
              </div>
            )}
          </div>
        </div>
      )}

      {error && (
        <div className="errorstate !py-3 !text-left" role="alert">
          <p className="!m-0 text-danger">{error}</p>
        </div>
      )}

      {/* US-082 — Action RÉSERVÉE P03 : non rendue (pas grisée) pour les autres rôles (R5). Le choix de la
          mission cible s'ouvre dans une MODALE accessible (focus piégé, Échap = annuler) — spec l.42/96. */}
      {canReuse ? (
        !receipt && (
          <>
            <button
              type="button"
              className="btn primary"
              onClick={() => setPickerOpen(true)}
              title={knowledgeCentreEntityLabels.reuse.en}
              aria-haspopup="dialog"
            >
              {knowledgeCentreEntityLabels.reuse.fr}
            </button>
            <Dialog
              open={pickerOpen}
              onClose={() => setPickerOpen(false)}
              title="Réutiliser dans une mission cible"
              footer={
                <button type="button" className="btn ghost" onClick={() => setPickerOpen(false)}>
                  Annuler
                </button>
              }
            >
              <p className="m-0 mb-2 text-xs text-ink-soft" title={cat.en}>
                {entry.title} — choisissez la mission cible parmi vos missions éditables.
              </p>
              <ReuseTargetPicker
                phase={targetsPhase}
                targets={targets}
                target={target}
                busy={busy}
                onSelectTarget={setTarget}
                onReuse={() => void reuse()}
                onRetry={() => void loadTargets()}
              />
            </Dialog>
          </>
        )
      ) : (
        <>
          <hr className="border-stroke-soft" />
          <p className="m-0 text-xs text-ink-soft">La réutilisation dans une mission est réservée à l’Advisor / DSG.</p>
        </>
      )}
    </div>
  );
}

export interface ReuseTargetPickerProps {
  phase: 'loading' | 'ready' | 'error';
  /** Missions éditables (filtrées serveur, F5) — chaque option est réellement acceptée par la réutilisation. */
  targets: EditableMissionView[];
  /** Identité de la mission cible actuellement sélectionnée. */
  target: string;
  busy: boolean;
  onSelectTarget: (missionId: string) => void;
  onReuse: () => void;
  onRetry: () => void;
}

/**
 * SÉLECTEUR de mission cible (F5 / US-082) — composant PUR (testable en SSR, sans I/O). Remplace la saisie
 * d'un ID de mission libre par un choix parmi les missions ÉDITABLES de l'utilisateur. Couvre les états
 * Chargement / Erreur (reprise) / Vide (zéro cul-de-sac) / Prêt. A11y (R3) : région live, libellés bilingues (R4).
 */
export function ReuseTargetPicker({ phase, targets, target, busy, onSelectTarget, onReuse, onRetry }: ReuseTargetPickerProps) {
  const selectId = 'reuse-target-select';
  return (
    <div className="flex flex-col gap-2">
      {phase === 'loading' && (
        <div role="status" aria-live="polite" className="text-[13px] text-ink-soft">
          Chargement de vos missions éditables…
        </div>
      )}

      {phase === 'error' && (
        <div className="errorstate !py-3 !text-left" role="alert">
          <h4 className="!mb-1">Missions éditables indisponibles</h4>
          <p className="!mb-2">Impossible de charger vos missions éditables. Vous pouvez réessayer.</p>
          <button type="button" className="btn primary" onClick={onRetry}>
            Réessayer
          </button>
        </div>
      )}

      {/* État Vide (zéro cul-de-sac) : aucune mission éditable → on ne propose pas une saisie qui échouerait. */}
      {phase === 'ready' && targets.length === 0 && (
        <div className="rounded-m border border-info bg-info-bg p-3 text-[13px] text-info" role="status">
          <strong>Aucune mission éditable.</strong> Vous n’avez pas de mission que vous pouvez éditer pour y réutiliser
          ce contenu.
        </div>
      )}

      {phase === 'ready' && targets.length > 0 && (
        <>
          {/* Sélecteur des missions éditables (F5) — remplace la saisie d'ID libre. Convention bilingue R4. */}
          <div className="field">
            <label htmlFor={selectId} title="Mission Workspace">
              Mission cible éditable
            </label>
            <select
              id={selectId}
              className="select"
              value={target}
              disabled={busy}
              onChange={(e) => onSelectTarget(e.target.value)}
              aria-label="Mission cible (Mission Workspace éditable)"
            >
              {targets.map((m) => (
                <option key={m.missionId} value={m.missionId}>
                  {m.label ?? m.missionId}
                </option>
              ))}
            </select>
          </div>
          <div>
            <button
              type="button"
              className="btn primary"
              disabled={busy || target.length === 0}
              onClick={onReuse}
              title={knowledgeCentreEntityLabels.reuse.en}
            >
              {knowledgeCentreEntityLabels.reuse.fr}
            </button>
          </div>
        </>
      )}
    </div>
  );
}
