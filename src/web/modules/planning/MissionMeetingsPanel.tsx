// BC-01 / ADR-037 (T-MTG-01) — Onglet « Réunions » de l'espace mission = SURFACE DE GESTION.
//
// Avant (B5) : simple compteur + renvoi « Gérer les réunions sur l'invitation liée ». ADR-037 : la mission
// gère désormais SES réunions in situ. Ce panneau LISTE l'union (réunions héritées de l'engagement au
// provisioning R-MTG-03 + réunions mission-only R-MTG-04) et permet AJOUTER / ÉDITER / SUPPRIMER une réunion
// DE LA MISSION, contre le vrai back (missionMeetingsApi). Le renvoi vers l'invitation est RETIRÉ.
//
// Sécurité : le serveur reste seul juge (P03/P05). `canManage` masque (R5, pas grise) les actions d'écriture
// hors rôle habilité. Un 403/404 est NEUTRE (non-divulgation R5). États (R2) : Chargement (skeleton) / Vide
// (avec action d'ajout) / Succès / Erreur (reprise) / Permission refusée (neutre). a11y (R3) : role="status"
// live, libellés + terme canonique EN en title, focus-visible sur les contrôles.

import { useCallback, useEffect, useRef, useState } from 'react';
import { ErrorState, Skeleton } from '../../src/foundation';
import type { MissionMeetingInput, MissionMeetingView, MissionMeetingsApi } from './missionMeetingsApi';

type ViewState = 'loading' | 'ready' | 'empty' | 'notfound' | 'error';

export interface MissionMeetingsPanelProps {
  api: MissionMeetingsApi;
  /** Mission dont on gère les réunions (ADR-037). */
  missionId: string;
  /** R5 — écriture réservée aux rôles DataDoc (P03/P05). Le serveur revalide toujours. Défaut : lecture seule. */
  canManage?: boolean;
}

const dateFmt = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium', timeStyle: 'short' });

/** Convertit une valeur d'input datetime-local (heure locale) en ISO 8601 (le serveur reçoit un instant). */
function toIso(local: string): string {
  const d = new Date(local);
  return Number.isNaN(d.getTime()) ? '' : d.toISOString();
}
/** Convertit un ISO 8601 en valeur d'input datetime-local (yyyy-MM-ddThh:mm) pour l'édition. */
function toLocalInput(iso: string): string {
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return '';
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

type Draft = { meetingId?: string; title: string; start: string; end: string };
const emptyDraft: Draft = { title: '', start: '', end: '' };

export function MissionMeetingsPanel({ api, missionId, canManage = false }: MissionMeetingsPanelProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [meetings, setMeetings] = useState<MissionMeetingView[]>([]);
  const [draft, setDraft] = useState<Draft | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setState('loading');

    const result = await api.list(missionId, controller.signal);
    if (controller.signal.aborted) return;

    switch (result.kind) {
      case 'ok':
        setMeetings(result.value);
        setState(result.value.length === 0 ? 'empty' : 'ready');
        break;
      case 'forbidden':
      case 'notfound':
        setState('notfound'); // neutre (R5)
        break;
      default:
        setState('error');
    }
  }, [api, missionId]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  const openAdd = () => {
    setFormError(null);
    setDraft({ ...emptyDraft });
  };
  const openEdit = (m: MissionMeetingView) => {
    setFormError(null);
    setDraft({ meetingId: m.meetingId, title: m.title, start: toLocalInput(m.start), end: toLocalInput(m.end) });
  };
  const cancel = () => {
    setDraft(null);
    setFormError(null);
  };

  const submit = async () => {
    if (!draft) return;
    setFormError(null);
    const startIso = toIso(draft.start);
    const endIso = toIso(draft.end);
    if (!draft.title.trim()) return setFormError('Intitulé requis.');
    if (!startIso || !endIso) return setFormError('Créneau requis (début et fin).');
    if (new Date(endIso) <= new Date(startIso)) return setFormError("L'heure de fin doit être postérieure au début.");

    const input: MissionMeetingInput = {
      missionId,
      meetingId: draft.meetingId,
      title: draft.title.trim(),
      start: startIso,
      end: endIso,
    };
    setBusy(true);
    const result = draft.meetingId ? await api.update(input, undefined) : await api.add(input, undefined);
    setBusy(false);

    switch (result.kind) {
      case 'ok':
        setDraft(null);
        await load();
        break;
      case 'invalid':
        setFormError(result.message);
        break;
      case 'forbidden':
        setFormError("Vous n'êtes pas habilité à gérer les réunions de cette mission.");
        break;
      case 'notfound':
        setFormError('Réunion introuvable sur cette mission.');
        break;
      default:
        setFormError('Action indisponible pour le moment. Réessayez.');
    }
  };

  const remove = async (m: MissionMeetingView) => {
    setFormError(null);
    setBusy(true);
    const result = await api.remove(missionId, m.meetingId, undefined);
    setBusy(false);
    if (result.kind === 'ok') {
      await load();
    } else if (result.kind === 'forbidden') {
      setFormError("Vous n'êtes pas habilité à supprimer cette réunion.");
    } else if (result.kind === 'notfound') {
      // Réunion héritée de l'engagement : se gère côté engagement, pas ici (404 neutre serveur).
      setFormError('Cette réunion est portée par l\'invitation liée et ne se supprime pas depuis la mission.');
    } else {
      setFormError('Suppression indisponible pour le moment. Réessayez.');
    }
  };

  const addBtn = canManage ? (
    <button type="button" className="btn primary" onClick={openAdd} disabled={busy}>Ajouter une réunion</button>
  ) : null;

  return (
    <div className="card">
      <div className="sectionhead">
        <h3 title="Meetings">Réunions de la mission</h3>
        {addBtn}
      </div>

      {formError ? (
        <div role="status" aria-live="assertive" className="mb-3">
          <p className="!mb-0 text-danger">{formError}</p>
        </div>
      ) : null}

      {draft ? (
        <MeetingForm draft={draft} busy={busy} onChange={setDraft} onSubmit={() => void submit()} onCancel={cancel} />
      ) : null}

      <div role="status" aria-live="polite">
        {state === 'loading' ? <Skeleton lines={3} variant="row" label="Chargement des réunions" /> : null}
        {state === 'notfound' ? (
          <div className="denied" role="status">
            <span className="ill" aria-hidden="true">⦸</span>
            <h4>Réunions non disponibles</h4>
            <p>Les réunions de cette mission ne sont pas accessibles avec votre profil.</p>
          </div>
        ) : null}
        {state === 'empty' && !draft ? (
          <div className="py-4 text-center text-ink-soft">
            <h4 className="m-0 mb-1.5 text-[15px] text-ink">Aucune réunion</h4>
            <p className="m-0 mb-3">
              {canManage
                ? 'Ajoutez une première réunion à cette mission.'
                : 'Aucune réunion n\'est encore rattachée à cette mission.'}
            </p>
            {addBtn}
          </div>
        ) : null}
        {state === 'error' ? (
          <ErrorState
            title="Réunions indisponibles"
            description="Impossible de charger les réunions de cette mission."
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        ) : null}
      </div>

      {state === 'ready' ? (
        <MissionMeetingsList meetings={meetings} canManage={canManage} busy={busy} onEdit={openEdit} onRemove={(m) => void remove(m)} />
      ) : null}
    </div>
  );
}

/** Formulaire d'ajout/édition (pur, contrôlé). a11y : labels associés, focus-visible fondation. */
function MeetingForm({
  draft,
  busy,
  onChange,
  onSubmit,
  onCancel,
}: {
  draft: Draft;
  busy: boolean;
  onChange: (d: Draft) => void;
  onSubmit: () => void;
  onCancel: () => void;
}) {
  const isEdit = Boolean(draft.meetingId);
  return (
    <form
      className="mb-4 rounded-m border border-stroke bg-surface-alt p-4"
      onSubmit={(e) => {
        e.preventDefault();
        onSubmit();
      }}
      aria-label={isEdit ? 'Modifier une réunion' : 'Ajouter une réunion'}
    >
      <div className="mb-3">
        <label htmlFor="mtg-title" className="mb-1 block text-[13px] text-ink">Intitulé</label>
        <input
          id="mtg-title"
          type="text"
          className="input w-full"
          value={draft.title}
          maxLength={200}
          onChange={(e) => onChange({ ...draft, title: e.target.value })}
        />
      </div>
      <div className="mb-3 grid gap-3 sm:grid-cols-2">
        <div>
          <label htmlFor="mtg-start" className="mb-1 block text-[13px] text-ink">Début</label>
          <input id="mtg-start" type="datetime-local" className="input w-full" value={draft.start} onChange={(e) => onChange({ ...draft, start: e.target.value })} />
        </div>
        <div>
          <label htmlFor="mtg-end" className="mb-1 block text-[13px] text-ink">Fin</label>
          <input id="mtg-end" type="datetime-local" className="input w-full" value={draft.end} onChange={(e) => onChange({ ...draft, end: e.target.value })} />
        </div>
      </div>
      <div className="flex gap-2">
        <button type="submit" className="btn primary" disabled={busy}>{isEdit ? 'Enregistrer' : 'Ajouter'}</button>
        <button type="button" className="btn" onClick={onCancel} disabled={busy}>Annuler</button>
      </div>
    </form>
  );
}

/** Liste (SSR-testable) des réunions : objet + créneau + actions gérables selon rôle. */
export function MissionMeetingsList({
  meetings,
  canManage = false,
  busy = false,
  onEdit,
  onRemove,
}: {
  meetings: MissionMeetingView[];
  canManage?: boolean;
  busy?: boolean;
  onEdit?: (m: MissionMeetingView) => void;
  onRemove?: (m: MissionMeetingView) => void;
}) {
  return (
    <ul className="dl" aria-label="Réunions de la mission" style={{ listStyle: 'none', margin: 0, padding: 0 }}>
      {meetings.map((m) => (
        <li key={m.meetingId}>
          <div className="who">
            <div className="t">{m.title}</div>
            <div className="s">
              <time dateTime={m.start}>{dateFmt.format(new Date(m.start))}</time>
              {' — '}
              <time dateTime={m.end}>{dateFmt.format(new Date(m.end))}</time>
              {!m.isMissionOnly ? (
                <span className="ml-2 text-xs text-ink-soft" title="Inherited from the linked invitation">
                  (issue de l&apos;invitation liée)
                </span>
              ) : null}
            </div>
          </div>
          {canManage && (onEdit || onRemove) ? (
            <div className="actions">
              {onEdit ? (
                <button type="button" className="btn" onClick={() => onEdit(m)} disabled={busy}>Modifier</button>
              ) : null}
              {/* Seule une réunion mission-only se supprime ici ; une réunion héritée se gère côté invitation. */}
              {onRemove && m.isMissionOnly ? (
                <button type="button" className="btn" onClick={() => onRemove(m)} disabled={busy}>Supprimer</button>
              ) : null}
            </div>
          ) : null}
        </li>
      ))}
    </ul>
  );
}
