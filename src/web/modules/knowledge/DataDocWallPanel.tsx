// BC-06 · O4 — Sous-onglet « DataDoc Wall » du Knowledge Centre. Fil d'annonces / d'actualités du Bureau du
// SG (consultation pour tous les habilités) + publication réservée P03/P07 (R5 : CTA masqué sinon, la garde
// reste SERVEUR). Réf. spec : livrables/02-ui/ecrans/knowledge-centre-datadoc-wall.md.
//
// Couverture d'états (R2) : Chargement / Vide (sortie : publier si habilité) / Succès / Erreur (reprise).
// Le cloisonnement (R-ACC-04) est appliqué CÔTÉ SERVEUR : une annonce hors périmètre n'existe pas dans la
// réponse. Le corps est rendu comme TEXTE (React échappe au sink — anti-XSS). Badges jamais couleur seule (R3).

import { useCallback, useEffect, useRef, useState } from 'react';
import { Dialog, EmptyState, ErrorState, Field, Input, Select, Skeleton, StatusBadge, Textarea } from '../../src/foundation';
import type {
  ConfidentialityCode,
} from './knowledgeLabels';
import type { KnowledgeCentreApi, WallPostCategoryCode, WallPostView, WallView } from './knowledgeCentreApi';
import { directoryFieldLabels, wallCategoryLabel } from './knowledgeCentreLabels';
import { confidentialityLabel } from './knowledgeLabels';

type Phase = 'loading' | 'ready' | 'error';

export interface DataDocWallPanelProps {
  api: KnowledgeCentreApi;
  /** O4 : publication réservée P03/P07 (R5). Le serveur reste l'autorité — ceci ne conditionne que le RENDU. */
  canPublish: boolean;
}

const CATEGORY_OPTIONS: WallPostCategoryCode[] = ['Announcement', 'Reminder', 'Information'];
const CONFIDENTIALITY_OPTIONS: ConfidentialityCode[] = ['PublicInternal', 'Confidential', 'HighlyConfidential'];

function formatDate(iso: string): string {
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleDateString('fr-FR', { year: 'numeric', month: 'long', day: 'numeric' });
}

export function DataDocWallPanel({ api, canPublish }: DataDocWallPanelProps) {
  const [phase, setPhase] = useState<Phase>('loading');
  const [view, setView] = useState<WallView | null>(null);
  const [composerOpen, setComposerOpen] = useState(false);
  const [receipt, setReceipt] = useState<string | null>(null);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setPhase('loading');
    const result = await api.listWallPosts(controller.signal);
    if (controller.signal.aborted) return;
    if (result.kind === 'ok') {
      setView(result.value);
      setPhase('ready');
    } else {
      setPhase('error');
    }
  }, [api]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  return (
    <div lang="fr">
      <div className="pagehead-row">
        <div>
          <h2 className="m-0 text-lg font-semibold" title="Bureau's news wall">
            DataDoc Wall <span className="v text-ink-soft">· Mur d’actualités du Bureau</span>
          </h2>
          <p className="m-0 text-sm text-ink-soft">
            Actualités, rappels et informations du Bureau du SG, filtrés selon votre profil d’accès.
          </p>
        </div>
        {/* O4 — CTA « Publier une annonce » RENDU P03/P07 uniquement (masqué sinon, R5). */}
        {canPublish && (
          <div className="actions">
            <button type="button" className="btn primary" onClick={() => setComposerOpen(true)} aria-haspopup="dialog">
              {directoryFieldLabels.publish.fr}
            </button>
          </div>
        )}
      </div>

      {receipt && (
        <div role="status" aria-live="polite" className="mt-3">
          <div className="rounded-m border border-success bg-success-bg p-3 text-[13px] text-success">
            <strong>Annonce publiée.</strong> {receipt}
          </div>
        </div>
      )}

      <div className="mt-4" role="status" aria-live="polite">
        {phase === 'loading' && (
          <div className="card" aria-busy="true">
            <Skeleton lines={4} label="Chargement du DataDoc Wall" />
          </div>
        )}

        {phase === 'error' && (
          <div className="card">
            <ErrorState
              title="DataDoc Wall momentanément indisponible"
              description="Une erreur est survenue lors du chargement du fil d’annonces. Vous pouvez réessayer."
              action={{ label: 'Réessayer', onClick: () => void load() }}
            />
          </div>
        )}

        {phase === 'ready' && view && view.isEmpty && (
          <div className="card">
            <EmptyState
              title="Aucune annonce pour l’instant"
              description={
                canPublish
                  ? 'Aucune annonce n’a encore été publiée. Vous pouvez publier la première.'
                  : 'Aucune annonce n’est disponible dans votre périmètre pour l’instant.'
              }
              action={
                canPublish
                  ? { label: directoryFieldLabels.publish.fr, onClick: () => setComposerOpen(true) }
                  : { label: 'Actualiser', onClick: () => void load() }
              }
              glyph="📣"
            />
          </div>
        )}
      </div>

      {phase === 'ready' && view && !view.isEmpty && (
        <ul className="dl mt-4 flex list-none flex-col gap-3 p-0" aria-label="Fil d’annonces (anté-chronologique)">
          {view.posts.map((p) => (
            <li key={p.postId}>
              <WallPostCard post={p} />
            </li>
          ))}
        </ul>
      )}

      {canPublish && (
        <WallComposer
          api={api}
          open={composerOpen}
          onClose={() => setComposerOpen(false)}
          onPublished={(post) => {
            setReceipt(`« ${post.title} » ajoutée au fil.`);
            setComposerOpen(false);
            void load();
          }}
        />
      )}
    </div>
  );
}

/** Carte d'une annonce : titre, auteur + date (serveur), corps INERTE, badge de confidentialité (R3). */
function WallPostCard({ post }: { post: WallPostView }) {
  const cat = wallCategoryLabel(post.category);
  const conf = confidentialityLabel(post.confidentiality);
  const toneClass: Record<'brand' | 'warning' | 'info', 'info' | 'warning' | 'success'> = {
    brand: 'success',
    warning: 'warning',
    info: 'info',
  };
  return (
    <article className="card flex flex-col gap-2">
      <div className="flex flex-wrap items-center gap-2">
        <span aria-label={`Catégorie : ${cat.fr} (${cat.en})`}>
          <StatusBadge tone={toneClass[cat.tone]} en={cat.en}>
            {cat.fr}
          </StatusBadge>
        </span>
        {conf.tone !== 'none' && (
          <span aria-label={`Confidentialité : ${conf.fr} (${conf.en})`}>
            <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>
              <span aria-hidden="true">🔒 </span>
              {conf.fr}
            </StatusBadge>
          </span>
        )}
        {post.department && (
          <span className="text-xs text-ink-soft" title="Department">
            <span aria-label={`Direction : ${post.department} (Department)`}>Direction : {post.department}</span>
          </span>
        )}
      </div>
      <h3 className="m-0 text-[15px] font-semibold">{post.title}</h3>
      {/* Corps rendu comme TEXTE : React échappe (anti-XSS au sink). */}
      <p className="m-0 text-sm text-ink">{post.body}</p>
      <p className="m-0 text-xs text-ink-soft">
        {directoryFieldLabels.publishedBy.fr} : {post.publishedBy} · {directoryFieldLabels.publishedAt.fr} :{' '}
        {formatDate(post.publishedAt)}
        {post.relatedMissionId ? ` · Mission : ${post.relatedMissionId}` : ''}
      </p>
    </article>
  );
}

export interface WallComposerProps {
  api: KnowledgeCentreApi;
  open: boolean;
  onClose: () => void;
  onPublished: (post: WallPostView) => void;
}

/** Formulaire léger de publication d'une annonce (O4) — dans une MODALE accessible. Garde SERVEUR P03/P07. */
export function WallComposer({ api, open, onClose, onPublished }: WallComposerProps) {
  const [title, setTitle] = useState('');
  const [bodyText, setBodyText] = useState('');
  const [category, setCategory] = useState<WallPostCategoryCode>('Announcement');
  const [confidentiality, setConfidentiality] = useState<ConfidentialityCode>('PublicInternal');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const submit = async () => {
    setError(null);
    if (title.trim().length === 0 || bodyText.trim().length === 0) {
      setError('Le titre et le corps de l’annonce sont requis.');
      return;
    }
    setBusy(true);
    const result = await api.publishWallPost({ title: title.trim(), body: bodyText.trim(), category, confidentiality });
    setBusy(false);
    switch (result.kind) {
      case 'ok':
        setTitle('');
        setBodyText('');
        setCategory('Announcement');
        setConfidentiality('PublicInternal');
        onPublished(result.value);
        break;
      case 'invalid':
        setError(result.message ?? 'Annonce invalide.');
        break;
      case 'forbidden':
        setError('Publication non autorisée : votre profil ne permet pas de publier une annonce.');
        break;
      default:
        setError('La publication a échoué. Vous pouvez réessayer.');
    }
  };

  return (
    <Dialog
      open={open}
      onClose={onClose}
      title="Publier une annonce"
      footer={
        <>
          <button type="button" className="btn ghost" onClick={onClose} disabled={busy}>
            Annuler
          </button>
          <button type="button" className="btn primary" onClick={() => void submit()} disabled={busy}>
            {directoryFieldLabels.publish.fr}
          </button>
        </>
      }
    >
      <div className="flex flex-col gap-3">
        {error && (
          <div className="errorstate !py-3 !text-left" role="alert">
            <p className="!m-0 text-danger">{error}</p>
          </div>
        )}
        <Field label="Titre" required>
          {({ controlId, describedBy }) => (
            <Input
              id={controlId}
              aria-describedby={describedBy}
              value={title}
              disabled={busy}
              maxLength={200}
              onChange={(e) => setTitle(e.target.value)}
            />
          )}
        </Field>
        <Field label="Corps de l’annonce" required hint="Texte court. Rendu inerte à l’affichage (aucune exécution).">
          {({ controlId, describedBy }) => (
            <Textarea
              id={controlId}
              aria-describedby={describedBy}
              value={bodyText}
              disabled={busy}
              rows={4}
              maxLength={2000}
              onChange={(e) => setBodyText(e.target.value)}
            />
          )}
        </Field>
        <Field label="Catégorie">
          {({ controlId }) => (
            <Select
              id={controlId}
              value={category}
              disabled={busy}
              onChange={(e) => setCategory(e.target.value as WallPostCategoryCode)}
            >
              {CATEGORY_OPTIONS.map((c) => (
                <option key={c} value={c}>
                  {wallCategoryLabel(c).fr}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Confidentialité">
          {({ controlId }) => (
            <Select
              id={controlId}
              value={confidentiality}
              disabled={busy}
              onChange={(e) => setConfidentiality(e.target.value as ConfidentialityCode)}
            >
              {CONFIDENTIALITY_OPTIONS.map((c) => (
                <option key={c} value={c}>
                  {confidentialityLabel(c).fr}
                </option>
              ))}
            </Select>
          )}
        </Field>
      </div>
    </Dialog>
  );
}
