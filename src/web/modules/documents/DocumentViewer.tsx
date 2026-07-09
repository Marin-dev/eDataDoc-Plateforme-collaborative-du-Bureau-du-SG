// BC-04 / transverse — VISUALISEUR DE DOCUMENT in-app (E4, refonte Stitch « visualiseur_de_document »).
//
// OBJET : voir RÉELLEMENT un contenu dans l'application (le manque central du POC). Composant RÉUTILISABLE,
// en DEUX formes : modale plein écran (`variant="modal"` / `DocumentViewerModal`) et panneau docké à droite
// (`variant="docked"`). Réutilisé par : E1 (pièces jointes d'une contribution), E2/E3 (aperçu du document
// assemblé), E5 (aperçu d'une ressource Knowledge), et la consultation SG.
//
// SÉCURITÉ (non négociable) :
//   - L'ACCÈS RESTE 100 % GARDÉ SERVEUR. Le composant charge une URL (relative) fournie par l'appelant
//     (ex. `requestsApi.attachmentContentUrl(...)`, ADR-039). Un 403/404 → état « Accès refusé » NEUTRE,
//     sans révéler l'existence ni le contenu (aucune décision d'accès côté client).
//   - AUCUN `dangerouslySetInnerHTML` : le texte/markdown est rendu comme CONTENU TEXTE React (échappé au
//     sink, ADR-013) — jamais de HTML/script exécuté depuis un contenu de contribution.
//   - PDF/image affichés depuis un OBJECT URL de Blob (`fetch` → `blob()`), révoqué au démontage : aucune
//     donnée n'est envoyée à un service externe (résidence G0 q8). Jamais de redirection externe forcée.
//   - Filigrane « MODE SIMULÉ / Confidentiel » quand la classification l'exige.
//
// États complets (R2, aucun cul-de-sac) : Chargement (skeleton) / Rendu OK / Type non prévisualisable
// (message + télécharger) / Erreur de rendu (Réessayer) / Accès refusé (neutre). A11y (R3) : la forme modale
// est un `role="dialog"` (Dialog fondation : focus piégé, Échap, retour focus) ; toolbar au clavier ; région
// live ; badge de confidentialité doublé (icône + libellé) ; `lang` correct.

import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Dialog, Skeleton, StatusBadge } from '../../src/foundation';
import { formatFileSize } from '../requests/attachmentView';

/** Classe de rendu déterminée à partir du type MIME (aucune I/O). */
export type ViewerKind = 'text' | 'image' | 'pdf' | 'unsupported';

/** Confidentialité visuelle → filigrane + badge (jamais couleur seule). */
export type ViewerConfidentiality = 'public' | 'confidential' | 'highly';

export interface DocumentViewerSource {
  /** Nom de fichier affiché dans la toolbar. */
  filename: string;
  /** Type MIME (pilote la classe de rendu). */
  contentType: string;
  /** Taille en octets (affichée lisible ; « Taille inconnue » si absente). */
  sizeBytes?: number | null;
  /**
   * URL RELATIVE du contenu réel (octets), servie derrière la garde serveur (ADR-039). Quand absente, le
   * visualiseur ne tente aucun rendu binaire (métadonnées seules → état « non prévisualisable »).
   */
  contentUrl?: string | null;
  /**
   * Texte déjà disponible côté client (ex. aperçu structuré déjà chargé) : rendu SANS aucun appel réseau,
   * échappé au sink. Utilisé pour les types texte/markdown.
   */
  inlineText?: string | null;
  /** Confidentialité — pilote le filigrane et le badge. */
  confidentiality?: ViewerConfidentiality;
}

/** Détermine la classe de rendu à partir du type MIME + nom de fichier. Pure (testable SSR). */
export function classifyViewerKind(contentType: string, filename = ''): ViewerKind {
  const ct = (contentType || '').toLowerCase();
  const name = filename.toLowerCase();
  if (ct.startsWith('image/')) return 'image';
  if (ct === 'application/pdf' || name.endsWith('.pdf')) return 'pdf';
  if (
    ct.startsWith('text/') ||
    ct === 'application/json' ||
    ct === 'application/xml' ||
    name.endsWith('.md') ||
    name.endsWith('.markdown') ||
    name.endsWith('.txt')
  ) {
    return 'text';
  }
  return 'unsupported';
}

type LoadState = 'loading' | 'ready' | 'unsupported' | 'error' | 'forbidden';

const CONF_BADGE: Record<Exclude<ViewerConfidentiality, 'public'>, { fr: string; en: string }> = {
  confidential: { fr: 'Confidentiel', en: 'Confidential' },
  highly: { fr: 'Fortement confidentiel', en: 'Highly confidential' },
};

const IconClose = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
    <path d="M6 6l12 12M18 6L6 18" />
  </svg>
);
const IconZoomIn = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
    <circle cx="11" cy="11" r="7" /><path d="m21 21-4.3-4.3M11 8v6M8 11h6" />
  </svg>
);
const IconZoomOut = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
    <circle cx="11" cy="11" r="7" /><path d="m21 21-4.3-4.3M8 11h6" />
  </svg>
);
const IconDownload = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
    <path d="M12 3v12M7 10l5 5 5-5M5 21h14" />
  </svg>
);

export interface DocumentViewerProps {
  /** Métadonnées + adressage du contenu à rendre. */
  source: DocumentViewerSource;
  /** Forme : `modal` (plein écran) ou `docked` (panneau in-page). */
  variant?: 'modal' | 'docked';
  /** Titre accessible de la fenêtre (défaut : nom du fichier). */
  title?: string;
  /** Fermeture (rend le bouton fermer de la toolbar ; masqué si absent). */
  onClose?: () => void;
  /**
   * Chargeur binaire injectable (par défaut `fetch` → Blob). La garde d'accès reste SERVEUR : ce chargeur ne
   * fait qu'émettre la requête et mapper 403/404 → « forbidden ». Injectable pour tester sans réseau réel.
   */
  fetchContent?: (url: string, signal: AbortSignal) => Promise<ViewerFetchResult>;
}

/** Résultat du chargeur binaire (mappe l'autorité serveur sur des états neutres). */
export type ViewerFetchResult =
  | { kind: 'ok'; blob: Blob; contentType?: string }
  | { kind: 'forbidden' }
  | { kind: 'error' };

/** Chargeur par défaut : `fetch` same-origin → Blob. 403/404 = refus NEUTRE ; toute autre erreur = « error ». */
export async function defaultFetchContent(url: string, signal: AbortSignal): Promise<ViewerFetchResult> {
  try {
    const res = await fetch(url, { method: 'GET', credentials: 'same-origin', signal });
    if (res.status === 403 || res.status === 404) return { kind: 'forbidden' };
    if (!res.ok) return { kind: 'error' };
    const blob = await res.blob();
    return { kind: 'ok', blob, contentType: res.headers.get('Content-Type') ?? undefined };
  } catch {
    return { kind: 'error' };
  }
}

/**
 * VISUALISEUR (coquille : toolbar + zone de rendu). Le chargement binaire est géré par `useViewerContent`.
 * En `variant="modal"`, un overlay `role="dialog"` enveloppe la coquille ; en `docked`, la coquille remplit
 * son conteneur (hauteur fournie par l'appelant).
 */
export function DocumentViewer({ source, variant = 'docked', title, onClose, fetchContent }: DocumentViewerProps) {
  const kind = useMemo(() => classifyViewerKind(source.contentType, source.filename), [source.contentType, source.filename]);
  const { state, objectUrl, text, reload } = useViewerContent(source, kind, fetchContent ?? defaultFetchContent);
  const [zoom, setZoom] = useState(1);

  const conf = source.confidentiality ?? 'public';
  const showWatermark = conf !== 'public';
  const displayTitle = title ?? source.filename;

  const body = (
    <div className="flex h-full min-h-0 flex-col" lang="fr">
      {/* Toolbar : nom · type · taille · badge confidentialité · zoom · télécharger · (fermer). */}
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-stroke bg-surface px-3 py-2">
        <div className="flex min-w-0 items-center gap-2">
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true" className="h-5 w-5 shrink-0 text-brand">
            <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" /><path d="M14 2v6h6" />
          </svg>
          <div className="min-w-0">
            <p className="m-0 truncate text-[13px] font-semibold text-ink" title={source.filename}>{source.filename}</p>
            <p className="m-0 text-xs text-ink-soft">
              {source.contentType || 'type inconnu'} · {formatFileSize(source.sizeBytes)}
            </p>
          </div>
          {conf !== 'public' ? (
            <span aria-label={`Confidentialité : ${CONF_BADGE[conf].fr} (${CONF_BADGE[conf].en})`}>
              <StatusBadge tone={conf === 'highly' ? 'danger' : 'conf'} en={CONF_BADGE[conf].en}>
                <span aria-hidden="true">🔒 </span>{CONF_BADGE[conf].fr}
              </StatusBadge>
            </span>
          ) : null}
        </div>

        <div className="flex items-center gap-1">
          {(kind === 'image' || kind === 'pdf') && state === 'ready' ? (
            <div className="flex items-center gap-0.5 rounded-s border border-stroke px-1" role="group" aria-label="Zoom">
              <button type="button" className="btn ghost !px-2 !py-1" onClick={() => setZoom((z) => Math.max(0.5, z - 0.25))} aria-label="Zoom arrière" title="Zoom out">
                {IconZoomOut}
              </button>
              <span className="min-w-[3ch] text-center text-xs text-ink-soft" aria-live="polite">{Math.round(zoom * 100)}%</span>
              <button type="button" className="btn ghost !px-2 !py-1" onClick={() => setZoom((z) => Math.min(3, z + 0.25))} aria-label="Zoom avant" title="Zoom in">
                {IconZoomIn}
              </button>
            </div>
          ) : null}
          {source.contentUrl ? (
            <a className="btn ghost !px-2 !py-1" href={source.contentUrl} download={source.filename} title="Download" aria-label={`Télécharger ${source.filename}`}>
              {IconDownload}
            </a>
          ) : null}
          {onClose ? (
            <button type="button" className="btn ghost !px-2 !py-1" onClick={onClose} aria-label="Fermer le visualiseur" title="Close">
              {IconClose}
            </button>
          ) : null}
        </div>
      </div>

      {/* Zone de rendu (région live pour annoncer l'état). */}
      <div
        className="relative min-h-0 flex-1 overflow-auto bg-surface-alt"
        role="status"
        aria-live="polite"
        aria-busy={state === 'loading'}
      >
        {/* Filigrane discret « MODE SIMULÉ » quand la classification l'exige (décoratif, non lu). */}
        {showWatermark && state === 'ready' ? (
          <div className="pointer-events-none absolute inset-0 z-0 flex select-none items-center justify-center overflow-hidden" aria-hidden="true">
            <span className="rotate-[-30deg] whitespace-nowrap text-[64px] font-bold text-ink opacity-[0.05]">
              MODE SIMULÉ · MODE SIMULÉ
            </span>
          </div>
        ) : null}

        <div className="relative z-10 p-4">
          {state === 'loading' ? (
            <Skeleton lines={6} variant="row" label="Chargement du document" />
          ) : null}

          {state === 'forbidden' ? (
            <div className="denied" role="status">
              <span className="ill" aria-hidden="true">⦸</span>
              <h4>Aperçu non disponible</h4>
              <p>Ce document n'est pas accessible avec votre profil. Le serveur reste l'autorité.</p>
            </div>
          ) : null}

          {state === 'error' ? (
            <div className="errorstate" role="alert">
              <span className="ill" aria-hidden="true">!</span>
              <h4>Erreur de rendu du document</h4>
              <p>Impossible d'afficher ce document.</p>
              <button type="button" className="btn" onClick={() => void reload()}>Réessayer</button>
            </div>
          ) : null}

          {state === 'unsupported' ? (
            <div className="empty" role="status">
              <span className="ill" aria-hidden="true">📄</span>
              <h4>Aperçu non disponible pour ce type de fichier</h4>
              <p>Ce format ne peut pas être prévisualisé dans l'application.</p>
              {source.contentUrl ? (
                <a className="btn primary" href={source.contentUrl} download={source.filename}>Télécharger le fichier</a>
              ) : null}
            </div>
          ) : null}

          {state === 'ready' ? (
            <ViewerContent kind={kind} source={source} objectUrl={objectUrl} text={text} zoom={zoom} />
          ) : null}
        </div>
      </div>
    </div>
  );

  if (variant === 'modal') {
    return (
      <div className="viewer-modal fixed inset-0 z-[6] flex items-center justify-center bg-[rgba(0,0,0,.4)] p-4" role="presentation">
        <div
          className="flex h-full max-h-[92vh] w-full max-w-6xl flex-col overflow-hidden rounded-l border border-stroke bg-surface shadow-over"
          role="dialog"
          aria-modal="true"
          aria-label={displayTitle}
        >
          {body}
        </div>
      </div>
    );
  }

  // Forme dockée : coquille in-page (l'appelant fournit la hauteur via son conteneur).
  return (
    <div className="flex h-full flex-col overflow-hidden rounded-l border border-stroke bg-surface" aria-label={displayTitle}>
      {body}
    </div>
  );
}

/**
 * Modale plein écran a11y : réutilise le `Dialog` fondation (focus piégé, Échap ferme, retour du focus à
 * l'ouvrant) avec, à l'intérieur, un `DocumentViewer variant="docked"`. Préférer ce composant pour ouvrir le
 * visualiseur en overlay depuis un bouton (« Aperçu »).
 */
export interface DocumentViewerModalProps extends Omit<DocumentViewerProps, 'variant'> {
  open: boolean;
  onClose: () => void;
}

export function DocumentViewerModal({ open, onClose, source, title, fetchContent }: DocumentViewerModalProps) {
  const displayTitle = title ?? source.filename;
  return (
    <Dialog open={open} onClose={onClose} title={displayTitle}>
      <div className="h-[70vh] min-h-[320px]">
        <DocumentViewer source={source} variant="docked" onClose={onClose} title={displayTitle} fetchContent={fetchContent} />
      </div>
    </Dialog>
  );
}

/** Rendu du contenu selon la classe. Le texte est échappé au sink (React) ; binaire via object URL. */
function ViewerContent({
  kind,
  source,
  objectUrl,
  text,
  zoom,
}: {
  kind: ViewerKind;
  source: DocumentViewerSource;
  objectUrl: string | null;
  /** Texte à rendre : `inlineText` fourni par l'appelant, ou texte récupéré du `contentUrl` par le hook. */
  text: string | null;
  zoom: number;
}) {
  if (kind === 'text') {
    // Texte / markdown : rendu comme CONTENU TEXTE React (échappé — ADR-013). Pas de parseur HTML actif.
    const value = source.inlineText ?? text ?? '';
    return (
      <pre className="m-0 max-w-[820px] whitespace-pre-wrap break-words rounded-m border border-stroke bg-surface p-6 font-sans text-[13px] leading-relaxed text-ink">
        {value.trim().length > 0 ? value : 'Ce document ne contient pas de texte à afficher.'}
      </pre>
    );
  }
  if (kind === 'image' && objectUrl) {
    return (
      <div className="flex justify-center">
        <img
          src={objectUrl}
          alt={`Aperçu de ${source.filename}`}
          className="max-w-full origin-top rounded-m border border-stroke bg-surface"
          style={{ transform: `scale(${zoom})` }}
        />
      </div>
    );
  }
  if (kind === 'pdf' && objectUrl) {
    return (
      <div className="flex justify-center">
        {/* Rendu PDF in-app via le lecteur natif du navigateur (object URL Blob same-origin) — jamais de
            redirection externe. Le zoom pilote la largeur du cadre (le lecteur natif gère sa pagination). */}
        <iframe
          src={objectUrl}
          title={`Aperçu PDF de ${source.filename}`}
          className="h-[70vh] w-full max-w-[900px] rounded-m border border-stroke bg-surface"
          style={{ width: `${Math.round(zoom * 100)}%`, maxWidth: '900px' }}
        />
      </div>
    );
  }
  // Sécurité : jamais atteint (state=ready implique un rendu possible) — repli lisible.
  return <p className="m-0 text-[13px] text-ink-soft">Aperçu indisponible.</p>;
}

/**
 * Hook de chargement du contenu binaire. Pour un type TEXTE, aucun réseau n'est sollicité (rendu depuis
 * `inlineText`). Pour image/PDF, `fetchContent` récupère un Blob → object URL, révoqué au démontage /
 * rechargement (aucune fuite mémoire). Mappe l'autorité serveur (403/404) sur l'état « forbidden » neutre.
 */
export function useViewerContent(
  source: DocumentViewerSource,
  kind: ViewerKind,
  fetchContent: (url: string, signal: AbortSignal) => Promise<ViewerFetchResult>,
): { state: LoadState; objectUrl: string | null; text: string | null; reload: () => Promise<void> } {
  const [state, setState] = useState<LoadState>('loading');
  const [objectUrl, setObjectUrl] = useState<string | null>(null);
  const [text, setText] = useState<string | null>(null);
  const abortRef = useRef<AbortController | null>(null);
  const urlRef = useRef<string | null>(null);

  const revoke = useCallback(() => {
    if (urlRef.current) {
      URL.revokeObjectURL(urlRef.current);
      urlRef.current = null;
    }
  }, []);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    revoke();
    setObjectUrl(null);
    setText(null);

    if (kind === 'unsupported') {
      setState('unsupported');
      return;
    }
    // TEXTE : si un texte est déjà fourni (inlineText), rendu immédiat sans réseau. Sinon, si une URL de
    // contenu existe, on récupère le texte (Blob → text) derrière la garde serveur. Sans ni l'un ni l'autre,
    // rien à afficher : état « ready » avec repli lisible dans le rendu.
    if (kind === 'text') {
      if (source.inlineText != null || !source.contentUrl) {
        setState('ready');
        return;
      }
      const controller = new AbortController();
      abortRef.current = controller;
      setState('loading');
      const result = await fetchContent(source.contentUrl, controller.signal);
      if (controller.signal.aborted) return;
      if (result.kind === 'forbidden') {
        setState('forbidden');
        return;
      }
      if (result.kind !== 'ok') {
        setState('error');
        return;
      }
      const value = await result.blob.text();
      if (controller.signal.aborted) return;
      setText(value);
      setState('ready');
      return;
    }
    // Image / PDF : contenu binaire requis. Sans URL → non prévisualisable (métadonnées seules).
    if (!source.contentUrl) {
      setState('unsupported');
      return;
    }

    const controller = new AbortController();
    abortRef.current = controller;
    setState('loading');
    const result = await fetchContent(source.contentUrl, controller.signal);
    if (controller.signal.aborted) return;
    if (result.kind === 'forbidden') {
      setState('forbidden');
      return;
    }
    if (result.kind !== 'ok') {
      setState('error');
      return;
    }
    const url = URL.createObjectURL(result.blob);
    urlRef.current = url;
    setObjectUrl(url);
    setState('ready');
  }, [kind, source.contentUrl, source.inlineText, fetchContent, revoke]);

  useEffect(() => {
    void load();
    return () => {
      abortRef.current?.abort();
      revoke();
    };
  }, [load, revoke]);

  return { state, objectUrl, text, reload: load };
}
