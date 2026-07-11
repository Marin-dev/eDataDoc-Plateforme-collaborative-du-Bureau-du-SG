// BC-01 · US-095 / ADR-036 — Écran « Request Calendar » (surface entrante Department-facing).
//
// DEUX FACES d'un même flux, choisies selon le rôle courant (résolu serveur ; les props ne font que RENDRE,
// jamais autoriser — la garde serveur reste l'autorité) :
//  · Face A (P04/P06, demandeur) : soumettre une demande + suivre « Mes demandes » + lire le commentaire de décision.
//  · Face B (P02/P05, décideur)  : file « Demandes à décider » + décider (Approuver/Refuser), commentaire
//    OBLIGATOIRE au refus (R-PRQ-03).
//
// Réutilise la FONDATION (Skeleton / EmptyState / ErrorState / PermissionDeniedState / StatusBadge / Field /
// Input / Textarea) — aucun CSS recopié. Couverture d'états (R2, zéro cul-de-sac) : Chargement / Vide (CTA) /
// Succès / Erreur (reprise, saisie conservée) / Permission refusée (neutre, aucune fuite — R5). Cloisonnement
// (R-PRQ-04) : une demande hors périmètre n'est jamais listée ; un accès direct hors périmètre → 404 neutre.
// A11y (R3) : statut doublé libellé + icône (jamais couleur seule), régions live, focus, aria FR + EN canonique.

import { useCallback, useEffect, useState, type KeyboardEvent, type ReactNode } from 'react';
import {
  EmptyState,
  ErrorState,
  Field,
  Input,
  PermissionDeniedState,
  Skeleton,
  StatusBadge,
  Textarea,
  type StatusTone,
} from '../../src/foundation';
import type {
  ParticipationApi,
  ParticipationRequestDetail,
  ParticipationRequestListItem,
} from './participationApi';
import { participationEntityLabel, participationStatusLabel } from './participationLabels';

// Pluriel CORRECT du label d'entité (« Demandes de participation »), au lieu de l'ajout naïf d'un « s »
// en fin de chaîne qui produisait « Demande de participations » (mauvais accord dans les fils d'Ariane).
const participationEntityLabelPlural = 'Demandes de participation';

export interface RequestCalendarDepartmentProps {
  api: ParticipationApi;
  /** Rôle habilité à soumettre (P04/P06) → Face A. */
  canSubmit: boolean;
  /** Rôle habilité à décider (P02/P05) → Face B. */
  canDecide: boolean;
}

const STATUS_TONE: Record<'info' | 'success' | 'neutral', StatusTone> = {
  info: 'info',
  success: 'success',
  neutral: 'neutral',
};

function fmtDay(iso: string): string {
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleDateString('fr-FR', { dateStyle: 'medium' });
}
function fmt(iso: string): string {
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleString('fr-FR', { dateStyle: 'medium', timeStyle: 'short' });
}

const IconPlus = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M12 5v14M5 12h14" /></svg>
);
const IconChevron = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true" className="h-[18px] w-[18px] text-ink-soft"><path d="M9 6l6 6-6 6" /></svg>
);
const IconCheck = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M20 6L9 17l-5-5" /></svg>
);
const IconCross = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M18 6 6 18M6 6l12 12" /></svg>
);

/** Badge de statut de participation (libellé FR + icône + EN en title — jamais couleur seule, R3). */
function ParticipationStatusBadge({ code }: { code: string }) {
  const s = participationStatusLabel(code);
  return (
    <StatusBadge tone={STATUS_TONE[s.tone]} en={s.en}>
      <span aria-hidden="true">{s.glyph} </span>
      {s.fr}
    </StatusBadge>
  );
}

export function RequestCalendarDepartment({ api, canSubmit, canDecide }: RequestCalendarDepartmentProps) {
  // Face B (décision) prime si le rôle décide ; sinon Face A (demande) ; sinon accès refusé neutre.
  if (canDecide) return <DecisionFace api={api} />;
  if (canSubmit) return <DepartmentFace api={api} />;

  return (
    <section aria-labelledby="rc-title" lang="fr">
      <h1 id="rc-title" className="visually-hidden">{participationEntityLabel.fr}</h1>
      <PermissionDeniedState
        title="Accès non autorisé"
        description="Vous n'avez pas les droits pour la Request Calendar. Aucune information n'est révélée."
        action={{ label: "Retour à l'accueil", onClick: () => { window.location.hash = '#/'; } }}
      />
    </section>
  );
}

// ================================================================================================
//  FACE A — Department (demandeur P04/P06) : soumettre + suivre « Mes demandes » + lire le commentaire.
// ================================================================================================

type ListState = 'loading' | 'ready' | 'unavailable' | 'error' | 'denied';

function DepartmentFace({ api }: { api: ParticipationApi }) {
  const [view, setView] = useState<'list' | 'new' | 'detail'>('list');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [state, setState] = useState<ListState>('loading');
  const [items, setItems] = useState<ParticipationRequestListItem[]>([]);
  const [flash, setFlash] = useState<string | null>(null);

  const load = useCallback(
    async (signal?: AbortSignal) => {
      setState('loading');
      const res = await api.listMine(signal);
      if (signal?.aborted) return;
      switch (res.kind) {
        case 'ok': setItems(res.value); setState('ready'); return;
        case 'forbidden': setState('denied'); return;
        case 'unavailable': setState('unavailable'); return;
        default: setState('error');
      }
    },
    [api],
  );

  useEffect(() => {
    if (view !== 'list') return;
    const ctrl = new AbortController();
    void load(ctrl.signal);
    return () => ctrl.abort();
  }, [load, view]);

  if (view === 'new') {
    return (
      <NewRequestForm
        api={api}
        onSubmitted={(ref) => {
          setFlash(`Votre demande de participation a été enregistrée (En attente) — référence ${ref}.`);
          setView('list');
        }}
        onCancel={() => setView('list')}
      />
    );
  }

  if (view === 'detail' && selectedId) {
    return <DepartmentDetail api={api} id={selectedId} onBack={() => setView('list')} />;
  }

  const header = (
    <>
      <div className="crumb"><a href="#/">Accueil</a> › {participationEntityLabelPlural}</div>
      <div className="pagehead pagehead-row">
        <div>
          {/* La file est cloisonnée par DIRECTION (R-PRQ-04), pas par auteur : deux contributeurs d'une même
              Direction voient les mêmes demandes. Le titre « Mes demandes… » induisait une portée « auteur »
              erronée → reformulé « … de ma Direction ». Accord du fil d'Ariane corrigé (« Demandes de participation »). */}
          <h1
            id="rc-title"
            className="m-0 text-[26px] font-semibold text-brand"
            title={participationEntityLabel.en}
            aria-label={`Demandes de participation de ma Direction — ${participationEntityLabel.en}`}
          >
            Demandes de participation de ma Direction
          </h1>
          <p className="mt-1 text-ink-soft" title={participationEntityLabel.en}>
            Soumettre une demande de participation du Secrétaire Général et en suivre le statut, pour votre Direction.
          </p>
        </div>
        <div className="actions">
          <button type="button" className="btn primary" onClick={() => setView('new')}>
            {IconPlus}Soumettre une demande
          </button>
        </div>
      </div>
    </>
  );

  return (
    <section aria-labelledby="rc-title" lang="fr">
      {header}

      {flash ? (
        <div className="mt-2" role="status" aria-live="polite">
          <div className="errorstate !border-0 !py-3 !text-left" style={{ background: 'var(--brand-subtle, #eef4fb)' }}>
            <span aria-hidden="true">✓ </span>{flash}
          </div>
        </div>
      ) : null}

      {state === 'loading' && (
        <div className="card mt-2 !p-4" aria-label="Chargement de mes demandes">
          <Skeleton lines={1} label="Chargement de mes demandes de participation…" />
          <Skeleton lines={4} variant="row" label="Chargement de mes demandes de participation…" />
        </div>
      )}

      {state === 'denied' && (
        <div className="mt-2">
          <PermissionDeniedState
            title="Accès non autorisé"
            description="Vous n'avez pas les droits pour consulter cet espace. Aucune information n'est révélée."
            action={{ label: "Retour à l'accueil", onClick: () => { window.location.hash = '#/'; } }}
          />
        </div>
      )}

      {(state === 'unavailable' || state === 'error') && (
        <div className="mt-2">
          <ErrorState
            title="Impossible de charger vos demandes"
            description={state === 'unavailable'
              ? 'Le service est momentanément indisponible. Réessayez dans un instant.'
              : "Le service n'a pas répondu. Réessayez dans un instant."}
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        </div>
      )}

      {state === 'ready' && items.length === 0 && (
        <div className="mt-2">
          <EmptyState
            title="Aucune demande de participation pour l'instant"
            description="Soumettez une première demande pour solliciter la participation du Secrétaire Général."
            action={{ label: 'Soumettre une demande', onClick: () => setView('new') }}
            glyph="📨"
          />
        </div>
      )}

      {state === 'ready' && items.length > 0 && (
        <RequestTable
          items={items}
          showDepartment={false}
          onOpen={(id) => { setSelectedId(id); setView('detail'); }}
        />
      )}
    </section>
  );
}

// --- Formulaire de soumission (Face A) ---------------------------------------------------------

function NewRequestForm({
  api,
  onSubmitted,
  onCancel,
}: {
  api: ParticipationApi;
  onSubmitted: (reference: string) => void;
  onCancel: () => void;
}) {
  const [subject, setSubject] = useState('');
  const [targetReference, setTargetReference] = useState('');
  const [justification, setJustification] = useState('');
  const [departmentCode, setDepartmentCode] = useState('');
  const [busy, setBusy] = useState(false);
  const [fieldError, setFieldError] = useState<{ field: string; message: string } | null>(null);
  const [opError, setOpError] = useState<'error' | 'unavailable' | 'forbidden' | null>(null);

  const err = (f: string) => (fieldError?.field === f ? fieldError.message : undefined);

  const submit = async () => {
    setFieldError(null);
    setOpError(null);
    if (subject.trim().length === 0) { setFieldError({ field: 'subject', message: 'Renseignez le sujet de la demande.' }); return; }
    if (targetReference.trim().length === 0) { setFieldError({ field: 'targetReference', message: "Renseignez l'événement / la mission visé(e)." }); return; }
    if (justification.trim().length === 0) { setFieldError({ field: 'justification', message: 'Renseignez une justification.' }); return; }

    setBusy(true);
    const res = await api.submit({
      subject: subject.trim(),
      targetReference: targetReference.trim(),
      justification: justification.trim(),
      departmentCode: departmentCode.trim() || undefined,
    });
    setBusy(false);
    switch (res.kind) {
      case 'ok': onSubmitted(res.value.participationRequestId); return;
      case 'invalid': setFieldError({ field: res.field, message: res.message }); return;
      case 'forbidden': setOpError('forbidden'); return;
      case 'unavailable': setOpError('unavailable'); return;
      default: setOpError('error');
    }
  };

  return (
    <section aria-labelledby="rc-new-title" lang="fr">
      <div className="crumb">
        <a href="#/request-calendar">{participationEntityLabelPlural}</a> › Nouvelle demande
      </div>
      <h1 id="rc-new-title" className="m-0 mb-1 text-[26px] font-semibold text-brand" title="New ParticipationRequest">
        Soumettre une demande de participation
      </h1>
      <p className="mb-4 text-ink-soft">
        La demande est enregistrée à l'état « En attente » puis transmise au Bureau du SG.
      </p>

      <form
        className="card formcard"
        aria-label="Formulaire de demande de participation"
        onSubmit={(e) => { e.preventDefault(); void submit(); }}
      >
        <Field label="Sujet" required error={err('subject')}>
          {({ controlId, describedBy }) => (
            <Input id={controlId} aria-describedby={describedBy} value={subject} disabled={busy}
              onChange={(e) => setSubject(e.target.value)} aria-required="true"
              aria-label="Sujet de la demande de participation" />
          )}
        </Field>

        <Field label="Événement / Mission visé(e)" required error={err('targetReference')}>
          {({ controlId, describedBy }) => (
            <Input id={controlId} aria-describedby={describedBy} value={targetReference} disabled={busy}
              onChange={(e) => setTargetReference(e.target.value)} aria-required="true"
              aria-label="Événement ou mission visé(e)" />
          )}
        </Field>

        <Field label="Justification" required hint="Contexte et motif de la demande (borné, contenu neutralisé)." error={err('justification')}>
          {({ controlId, describedBy }) => (
            <Textarea id={controlId} aria-describedby={describedBy} value={justification} disabled={busy}
              rows={4} onChange={(e) => setJustification(e.target.value)} aria-required="true"
              aria-label="Justification de la demande" />
          )}
        </Field>

        <Field
          label="Direction émettrice (code)"
          hint="Optionnel — requis seulement si votre profil couvre plusieurs Directions."
          error={err('departmentCode')}
        >
          {({ controlId, describedBy }) => (
            <Input id={controlId} aria-describedby={describedBy} value={departmentCode} disabled={busy}
              onChange={(e) => setDepartmentCode(e.target.value)}
              aria-label="Code de la Direction émettrice (optionnel)" />
          )}
        </Field>

        <div role="status" aria-live="polite" aria-busy={busy}>
          {busy ? <p className="text-[13px] text-ink-soft">Enregistrement de la demande…</p> : null}
        </div>

        {opError ? (
          <div role="alert" className="mt-2">
            <div className="errorstate !py-4 !text-left">
              <h4 className="!mb-1">
                {opError === 'forbidden' ? 'Soumission refusée'
                  : opError === 'unavailable' ? 'Service momentanément indisponible'
                    : "L'enregistrement a échoué"}
              </h4>
              <p className="!mb-0">
                {opError === 'forbidden'
                  ? "Vous n'êtes pas autorisé à soumettre cette demande."
                  : 'Votre saisie est conservée ; réessayez.'}
              </p>
            </div>
          </div>
        ) : null}

        <div className="formfoot mt-4 flex gap-3">
          <button type="submit" className="btn primary" disabled={busy}>Soumettre</button>
          <button type="button" className="btn" disabled={busy} onClick={onCancel}>Annuler</button>
        </div>
      </form>
    </section>
  );
}

// --- Détail lecture seule (Face A) -------------------------------------------------------------

type DetailState = 'loading' | 'ready' | 'notfound' | 'unavailable' | 'error';

function useDetail(api: ParticipationApi, id: string) {
  const [state, setState] = useState<DetailState>('loading');
  const [detail, setDetail] = useState<ParticipationRequestDetail | null>(null);

  const load = useCallback(async (signal?: AbortSignal) => {
    setState('loading');
    const res = await api.get(id, signal);
    if (signal?.aborted) return;
    switch (res.kind) {
      case 'ok': setDetail(res.value); setState('ready'); return;
      case 'notfound': case 'forbidden': setState('notfound'); return; // 404/403 identiques (non-divulgation)
      case 'unavailable': setState('unavailable'); return;
      default: setState('error');
    }
  }, [api, id]);

  useEffect(() => {
    const ctrl = new AbortController();
    void load(ctrl.signal);
    return () => ctrl.abort();
  }, [load]);

  return { state, detail, reload: load };
}

function RecapCard({ detail }: { detail: ParticipationRequestDetail }) {
  return (
    <div className="card">
      <h3 title="Request detail">Détail de la demande</h3>
      <dl className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <div className="sm:col-span-2">
          <dt className="text-[11px] font-semibold text-ink-soft">Sujet</dt>
          <dd className="mt-1 font-semibold text-ink">{detail.subject}</dd>
        </div>
        <div>
          <dt className="text-[11px] font-semibold text-ink-soft">Événement / Mission visé(e)</dt>
          <dd className="mt-1 font-semibold text-ink">{detail.targetReference}</dd>
        </div>
        <div>
          <dt className="text-[11px] font-semibold text-ink-soft">Soumise le</dt>
          <dd className="mt-1 font-semibold text-ink">{fmt(detail.submittedAtUtc)}</dd>
        </div>
        <div className="sm:col-span-2">
          <dt className="text-[11px] font-semibold text-ink-soft">Justification</dt>
          {/* Contenu rendu INERTE par React (échappement au sink — ADR-013, anti-XSS). */}
          <dd className="mt-1 whitespace-pre-wrap text-ink">{detail.justification}</dd>
        </div>
      </dl>
    </div>
  );
}

function DetailShell({
  title, children, onBack,
}: { title: string; children: ReactNode; onBack: () => void }) {
  return (
    <section aria-labelledby="rc-detail-title" lang="fr">
      <div className="crumb"><a href="#/request-calendar">{participationEntityLabelPlural}</a> › Détail</div>
      <h1 id="rc-detail-title" className="visually-hidden">{title}</h1>
      {children}
      <div className="mt-6">
        <button type="button" className="btn ghost" onClick={onBack}>Retour à la liste</button>
      </div>
    </section>
  );
}

function DepartmentDetail({ api, id, onBack }: { api: ParticipationApi; id: string; onBack: () => void }) {
  const { state, detail, reload } = useDetail(api, id);

  if (state === 'loading') {
    return (
      <DetailShell title="Détail de la demande" onBack={onBack}>
        <div aria-busy="true"><Skeleton lines={4} label="Chargement de la demande…" /></div>
      </DetailShell>
    );
  }
  if (state === 'notfound') {
    return (
      <DetailShell title="Demande introuvable" onBack={onBack}>
        <div className="card">
          <PermissionDeniedState
            title="Cette demande est introuvable"
            description="Cette demande n'existe pas dans votre périmètre. Aucune information n'est révélée."
            action={{ label: 'Retour à mes demandes', onClick: onBack }}
          />
        </div>
      </DetailShell>
    );
  }
  if (state === 'unavailable' || state === 'error' || !detail) {
    return (
      <DetailShell title="Détail de la demande" onBack={onBack}>
        <div className="card">
          <ErrorState
            title={state === 'unavailable' ? 'Service momentanément indisponible' : 'Impossible de charger la demande'}
            description="Réessayez pour afficher la demande."
            action={{ label: 'Réessayer', onClick: () => void reload() }}
          />
        </div>
      </DetailShell>
    );
  }

  const decided = detail.decision.status !== 'Pending';
  return (
    <DetailShell title={detail.subject} onBack={onBack}>
      <div className="pagehead-row border-b border-stroke pb-3">
        <h1 className="m-0 text-[26px] font-semibold text-brand" title={participationEntityLabel.en}
          aria-label={`${detail.subject} — ${participationEntityLabel.en}`}>{detail.subject}</h1>
        <div className="actions"><ParticipationStatusBadge code={detail.status} /></div>
      </div>

      <div className="mt-5 grid gap-5 md:grid-cols-[1.6fr_1fr]">
        <RecapCard detail={detail} />

        <div className="card">
          <h3 title="Decision">Décision</h3>
          {!decided ? (
            <div className="empty" role="status">
              <span className="ill" aria-hidden="true">◔</span>
              <h4>En attente de décision</h4>
              <p>Le Bureau du SG n'a pas encore traité votre demande. Le statut et le commentaire apparaîtront ici.</p>
            </div>
          ) : (
            <div role="status" aria-live="polite">
              <ParticipationStatusBadge code={detail.decision.status} />
              <p className="mt-2 text-[13px] text-ink-soft">
                {detail.decision.decidedByProfileId
                  ? `Décidé par ${detail.decision.decidedByProfileId}${detail.decision.decidedAtUtc ? ` le ${fmt(detail.decision.decidedAtUtc)}` : ''}.`
                  : 'Décision enregistrée et tracée.'}
              </p>
              {detail.decision.comment ? (
                <div className="mt-3">
                  <h4 className="mb-1 mt-0 text-[13px] font-semibold text-ink">Commentaire de décision</h4>
                  {/* Commentaire rendu INERTE (échappement au sink — ADR-013). */}
                  <p className="whitespace-pre-wrap text-ink">{detail.decision.comment}</p>
                </div>
              ) : null}
            </div>
          )}
        </div>
      </div>
    </DetailShell>
  );
}

// ================================================================================================
//  FACE B — Bureau du SG (décideur P02/P05) : file « à décider » + décision.
// ================================================================================================

function DecisionFace({ api }: { api: ParticipationApi }) {
  const [view, setView] = useState<'list' | 'detail'>('list');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [state, setState] = useState<ListState>('loading');
  const [items, setItems] = useState<ParticipationRequestListItem[]>([]);

  const load = useCallback(async (signal?: AbortSignal) => {
    setState('loading');
    const res = await api.listIncoming(signal);
    if (signal?.aborted) return;
    switch (res.kind) {
      case 'ok': setItems(res.value); setState('ready'); return;
      case 'forbidden': setState('denied'); return;
      case 'unavailable': setState('unavailable'); return;
      default: setState('error');
    }
  }, [api]);

  useEffect(() => {
    if (view !== 'list') return;
    const ctrl = new AbortController();
    void load(ctrl.signal);
    return () => ctrl.abort();
  }, [load, view]);

  if (view === 'detail' && selectedId) {
    return <DecisionDetail api={api} id={selectedId} onBack={() => setView('list')} />;
  }

  const pendingCount = items.filter((i) => i.status === 'Pending').length;

  return (
    <section aria-labelledby="rc-title" lang="fr">
      <div className="crumb"><a href="#/">Accueil</a> › Demandes à décider</div>
      <div className="pagehead pagehead-row">
        <div>
          <h1 id="rc-title" className="m-0 text-[26px] font-semibold text-brand"
            title={participationEntityLabel.en}
            aria-label={`Demandes de participation à décider — ${participationEntityLabel.en}`}>
            Demandes à décider
          </h1>
          <p className="mt-1 text-ink-soft" title={participationEntityLabel.en}>
            File des demandes de participation entrantes
            {state === 'ready' ? ` · ${pendingCount} en attente` : ''}.
          </p>
        </div>
      </div>

      {state === 'loading' && (
        <div className="card mt-2 !p-4" aria-label="Chargement des demandes à décider">
          <Skeleton lines={1} label="Chargement des demandes à décider…" />
          <Skeleton lines={4} variant="row" label="Chargement des demandes à décider…" />
        </div>
      )}

      {state === 'denied' && (
        <div className="mt-2">
          <PermissionDeniedState
            title="Accès non autorisé"
            description="La décision de participation est réservée au Bureau du SG habilité. Aucune information n'est révélée."
            action={{ label: "Retour à l'accueil", onClick: () => { window.location.hash = '#/'; } }}
          />
        </div>
      )}

      {(state === 'unavailable' || state === 'error') && (
        <div className="mt-2">
          <ErrorState
            title="Impossible de charger la file"
            description={state === 'unavailable'
              ? 'Le service est momentanément indisponible. Réessayez dans un instant.'
              : "Le service n'a pas répondu. Réessayez dans un instant."}
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        </div>
      )}

      {state === 'ready' && items.length === 0 && (
        <div className="mt-2">
          <EmptyState
            title="Aucune demande à décider"
            description="Aucune demande de participation entrante pour l'instant."
            action={{ label: 'Voir le calendrier', onClick: () => { window.location.hash = '#/calendrier'; } }}
            glyph="✅"
          />
        </div>
      )}

      {state === 'ready' && items.length > 0 && (
        <RequestTable
          items={items}
          showDepartment
          onOpen={(id) => { setSelectedId(id); setView('detail'); }}
        />
      )}
    </section>
  );
}

function DecisionDetail({ api, id, onBack }: { api: ParticipationApi; id: string; onBack: () => void }) {
  const { state, detail, reload } = useDetail(api, id);
  const [comment, setComment] = useState('');
  const [busy, setBusy] = useState(false);
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [opError, setOpError] = useState<'error' | 'unavailable' | 'forbidden' | null>(null);
  const [flash, setFlash] = useState<string | null>(null);

  const decide = async (action: 'Approve' | 'Decline') => {
    setFieldError(null);
    setOpError(null);
    // R-PRQ-03 : commentaire OBLIGATOIRE pour refuser (validé aussi côté serveur).
    if (action === 'Decline' && comment.trim().length === 0) {
      setFieldError('Un commentaire est obligatoire pour refuser la demande.');
      return;
    }
    setBusy(true);
    const res = await api.decide({ participationRequestId: id, action, comment: comment.trim() || undefined });
    setBusy(false);
    switch (res.kind) {
      case 'ok':
        setFlash(action === 'Approve' ? 'Demande approuvée. La décision est visible côté demandeur.' : 'Demande refusée. Le commentaire est visible côté demandeur.');
        setComment('');
        await reload();
        return;
      case 'invalid': setFieldError(res.message); return;
      case 'forbidden': setOpError('forbidden'); return;
      case 'unavailable': setOpError('unavailable'); return;
      default: setOpError('error');
    }
  };

  if (state === 'loading') {
    return (
      <DetailShell title="Demande à décider" onBack={onBack}>
        <div aria-busy="true"><Skeleton lines={4} label="Chargement de la demande…" /></div>
      </DetailShell>
    );
  }
  if (state === 'notfound') {
    return (
      <DetailShell title="Demande introuvable" onBack={onBack}>
        <div className="card">
          <PermissionDeniedState
            title="Cette demande est introuvable"
            description="Cette demande n'est pas disponible. Aucune information n'est révélée."
            action={{ label: 'Retour à la file', onClick: onBack }}
          />
        </div>
      </DetailShell>
    );
  }
  if (state === 'unavailable' || state === 'error' || !detail) {
    return (
      <DetailShell title="Demande à décider" onBack={onBack}>
        <div className="card">
          <ErrorState
            title={state === 'unavailable' ? 'Service momentanément indisponible' : 'Impossible de charger la demande'}
            description="Réessayez pour afficher la demande."
            action={{ label: 'Réessayer', onClick: () => void reload() }}
          />
        </div>
      </DetailShell>
    );
  }

  const isPending = detail.status === 'Pending';
  return (
    <DetailShell title={detail.subject} onBack={onBack}>
      <div className="pagehead-row border-b border-stroke pb-3">
        <div>
          <h1 className="m-0 text-[26px] font-semibold text-brand" title={participationEntityLabel.en}
            aria-label={`${detail.subject} — ${participationEntityLabel.en}`}>{detail.subject}</h1>
          <p className="mt-1 text-[13px] text-ink-soft">Direction émettrice : {detail.requestingDepartment}</p>
        </div>
        <div className="actions"><ParticipationStatusBadge code={detail.status} /></div>
      </div>

      <div className="mt-5 grid gap-5 md:grid-cols-[1.6fr_1fr]">
        <RecapCard detail={detail} />

        <div className="card">
          <h3 title="Participation decision">Décision de participation</h3>

          {flash ? (
            <div role="status" aria-live="polite" className="mb-3">
              <span aria-hidden="true">✓ </span>{flash}
            </div>
          ) : null}

          {!isPending ? (
            <div role="status" aria-live="polite">
              <ParticipationStatusBadge code={detail.decision.status} />
              <p className="mt-2 text-[13px] text-ink-soft">
                {detail.decision.decidedByProfileId
                  ? `Décidé par ${detail.decision.decidedByProfileId}${detail.decision.decidedAtUtc ? ` le ${fmt(detail.decision.decidedAtUtc)}` : ''}.`
                  : 'Décision enregistrée et tracée.'}
              </p>
              {detail.decision.comment ? (
                <p className="mt-2 whitespace-pre-wrap text-ink">Commentaire : {detail.decision.comment}</p>
              ) : null}
              <p className="mt-3 text-[11px] text-ink-soft">Décision immuable et tracée au journal d'audit (BC-10).</p>
            </div>
          ) : (
            <>
              <Field
                label="Commentaire de décision"
                hint="Obligatoire pour refuser ; recommandé pour approuver. Visible par la Direction demandeuse."
                error={fieldError ?? undefined}
              >
                {({ controlId, describedBy }) => (
                  <Textarea id={controlId} aria-describedby={describedBy} value={comment} disabled={busy}
                    rows={4} onChange={(e) => setComment(e.target.value)}
                    aria-label="Commentaire de décision (canonical: Decision comment)" />
                )}
              </Field>

              <div role="status" aria-live="polite" aria-busy={busy}>
                {busy ? <p className="mt-2 text-[13px] text-ink-soft">Enregistrement de la décision…</p> : null}
              </div>

              {opError ? (
                <div role="alert" className="mt-3">
                  <div className="errorstate !py-4 !text-left">
                    <h4 className="!mb-1">
                      {opError === 'forbidden' ? 'Décision refusée'
                        : opError === 'unavailable' ? 'Service momentanément indisponible'
                          : "L'enregistrement a échoué"}
                    </h4>
                    <p className="!mb-0">
                      {opError === 'forbidden'
                        ? "Vous n'êtes pas autorisé à décider de cette demande. L'état n'a pas changé."
                        : "L'état de la demande n'a pas changé. Réessayez."}
                    </p>
                  </div>
                </div>
              ) : null}

              <div className="mt-4 flex flex-wrap gap-3">
                <button type="button" className="btn primary flex-1 justify-center min-w-[160px]" disabled={busy}
                  onClick={() => void decide('Approve')} aria-label="Approuver (canonical: Approve)">
                  {IconCheck}Approuver
                </button>
                <button type="button" className="btn danger flex-1 justify-center min-w-[160px]" disabled={busy}
                  onClick={() => void decide('Decline')} aria-label="Refuser (canonical: Decline)">
                  {IconCross}Refuser
                </button>
              </div>
            </>
          )}
        </div>
      </div>
    </DetailShell>
  );
}

// ================================================================================================
//  Liste partagée (Face A « mes demandes » / Face B « à décider »).
// ================================================================================================

function RequestTable({
  items, showDepartment, onOpen,
}: {
  items: ParticipationRequestListItem[];
  showDepartment: boolean;
  onOpen: (id: string) => void;
}) {
  const onRowKey = (event: KeyboardEvent<HTMLTableRowElement>, id: string) => {
    if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); onOpen(id); }
  };
  return (
    <div className="card mt-3 !p-1.5">
      <table>
        <caption className="visually-hidden">Demandes de participation et leur statut</caption>
        <thead>
          <tr>
            {showDepartment ? <th scope="col">Direction émettrice</th> : null}
            <th scope="col">Sujet</th>
            <th scope="col">Événement / Mission visé(e)</th>
            <th scope="col">Soumise le</th>
            <th scope="col">Statut</th>
            <th scope="col"><span className="visually-hidden">Ouvrir</span></th>
          </tr>
        </thead>
        <tbody>
          {items.map((i) => {
            const s = participationStatusLabel(i.status);
            return (
              <tr key={i.participationRequestId} className="cursor-pointer" role="link" tabIndex={0}
                aria-label={`Ouvrir la demande : ${i.subject} — état ${s.fr}`}
                onClick={() => onOpen(i.participationRequestId)}
                onKeyDown={(e) => onRowKey(e, i.participationRequestId)}>
                {showDepartment ? <td className="v">{i.requestingDepartment}</td> : null}
                <td><b className="text-ink">{i.subject}</b>{i.decision ? <span className="v mt-0.5 block text-[11px]">Commentaire disponible</span> : null}</td>
                <td className="v">{i.targetReference}</td>
                <td className="v">{fmtDay(i.submittedAtUtc)}</td>
                <td><ParticipationStatusBadge code={i.status} /></td>
                <td className="rowcta">{IconChevron}</td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
