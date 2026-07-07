// BC-01 — Liste des invitations / décisions d'engagement (point d'entrée du Parcours 1). Alimente
// l'écran de décision (US-012) et l'enregistrement (US-011). Seuls des engagements VISIBLES côté
// serveur sont reçus (cloisonnement R-ENG-03 : un engagement hors périmètre n'est jamais matérialisé
// — non-rendu, pas de grisage).
//
// REFONTE UI (ADR-024) : reconstruit sur le PATRON PILOTE (MissionWorkspace). Plus aucun
// @fluentui/react-components : la couche FONDATION (Skeleton / ErrorState / PermissionDeniedState /
// StatusBadge / Pager) + les classes sémantiques de src/index.css (.card .btn .crumb .pagehead-row
// .actions .badge .empty .pager + table nue) + des utilitaires Tailwind là où la maquette diverge
// (livrables/02-ui/prototypes/invitations-liste.html). LA LOGIQUE et le CÂBLAGE sont
// conservés : la liste est chargée via engagementApi.list ; le libellé de statut vient des fichiers
// labels (jamais recalculé — R4), doublé du libellé FR + EN canonique en title (jamais couleur seule
// — R3).
//
// États (R2, zéro cul-de-sac) : Chargement (skeleton) / Vide (guidant, sortie) / Succès (liste +
// filtres + pagination) / Erreur (reprise) / Accès refusé (neutre, sortie). Gating par rôle (R5) :
// le CTA « Enregistrer une invitation » n'est RENDU que pour P05 (prop canRegister) — masqué (pas
// grisé) sinon ; le serveur reste seul juge.

import { useCallback, useEffect, useMemo, useState, type KeyboardEvent } from 'react';
import {
  ErrorState,
  Pager,
  PermissionDeniedState,
  Skeleton,
  StatusBadge,
  type StatusTone,
} from '../../src/foundation';
import type { EngagementApi, EngagementListItem } from './engagementApi';
import type { DecisionStatusCode } from './planningLabels';
import { confidentialityLabel, decisionStatusLabel, engagementTypeLabel, planningEntityLabels } from './planningLabels';

export interface InvitationsListProps {
  api: EngagementApi;
  /** Rôle habilité à enregistrer une invitation (P05) : affiche le bouton d'enregistrement (R5). */
  canRegister: boolean;
  onOpen: (engagementId: string) => void;
  onRegister?: () => void;
}

type State = 'loading' | 'ready' | 'unavailable' | 'error' | 'denied';

/** Ton du StatusBadge fondation à partir du ton design-system EngagementDecision (info/success/neutral). */
const STATUS_TONE: Record<'info' | 'success' | 'neutral', StatusTone> = {
  info: 'info',
  success: 'success',
  neutral: 'neutral',
};

/** Filtres de statut (maquette) — libellés depuis le mapping design-system, jamais recalculés (R4). */
type Filter = 'all' | DecisionStatusCode;
const FILTERS: { code: Filter; label: string }[] = [
  { code: 'all', label: 'Toutes' },
  { code: 'Pending', label: decisionStatusLabel('Pending').fr },
  { code: 'Approved', label: `${decisionStatusLabel('Approved').fr}s` },
  { code: 'Declined', label: `${decisionStatusLabel('Declined').fr}s` },
];

const PAGE_SIZE = 8;

function fmtDay(iso: string): string {
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleDateString('fr-FR', { dateStyle: 'medium' });
}

/** Initiales de l'émetteur pour la pastille « source » (décoratif — aria-hidden). */
function initials(label: string): string {
  const parts = label.trim().split(/\s+/).filter(Boolean);
  return (parts[0]?.[0] ?? '') + (parts[1]?.[0] ?? '');
}

const IconPlus = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M12 5v14M5 12h14" /></svg>
);
const IconChevron = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true" className="h-[18px] w-[18px] text-ink-soft"><path d="M9 6l6 6-6 6" /></svg>
);

export function InvitationsList({ api, canRegister, onOpen, onRegister }: InvitationsListProps) {
  const [state, setState] = useState<State>('loading');
  const [items, setItems] = useState<EngagementListItem[]>([]);
  const [filter, setFilter] = useState<Filter>('all');
  const [page, setPage] = useState(1);

  const load = useCallback(
    async (signal?: AbortSignal) => {
      setState('loading');
      const res = await api.list(signal);
      if (signal?.aborted) return;
      switch (res.kind) {
        case 'ok':
          setItems(res.value);
          setState('ready');
          return;
        case 'forbidden':
          setState('denied'); // 403 neutre — aucune fuite d'existence (R5)
          return;
        case 'unavailable':
          setState('unavailable');
          return;
        default:
          setState('error');
      }
    },
    [api],
  );

  useEffect(() => {
    const ctrl = new AbortController();
    void load(ctrl.signal);
    return () => ctrl.abort();
  }, [load]);

  // Filtrage (côté client, sur les seules invitations déjà cloisonnées par le serveur) + pagination.
  const filtered = useMemo(
    () => (filter === 'all' ? items : items.filter((e) => e.decisionStatus === filter)),
    [items, filter],
  );
  const pageCount = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
  const safePage = Math.min(page, pageCount);
  const pageItems = filtered.slice((safePage - 1) * PAGE_SIZE, safePage * PAGE_SIZE);
  const from = filtered.length === 0 ? 0 : (safePage - 1) * PAGE_SIZE + 1;
  const to = Math.min(safePage * PAGE_SIZE, filtered.length);

  const onFilter = (code: Filter) => {
    setFilter(code);
    setPage(1);
  };

  const registerButton = canRegister && onRegister ? (
    <button type="button" className="btn primary" onClick={onRegister}>
      {IconPlus}Enregistrer une invitation
    </button>
  ) : null;

  // ---- En-tête d'écran commun (patron pilote : crumb + pagehead-row + actions) ----
  const header = (
    <>
      <div className="crumb">
        <a href="#/accueil">Accueil</a> › Invitations &amp; décisions
      </div>
      <div className="pagehead pagehead-row">
        <div>
          <h1 className="m-0 text-[26px] font-semibold text-brand">Invitations &amp; décisions</h1>
          <p className="mt-1 text-ink-soft">
            Centraliser les invitations reçues et suivre leur décision d'engagement{' '}
            <span lang="en" title={planningEntityLabels.engagement.en} className="text-ink-soft">
              (Engagement Decision)
            </span>
            .
          </p>
        </div>
        {/* CTA « Enregistrer une invitation » : RENDU seulement pour P05 (masqué, pas grisé — R5) */}
        {registerButton ? <div className="actions">{registerButton}</div> : null}
      </div>
    </>
  );

  // ---- État : Accès refusé (neutre, sortie — R5) --------------------------------
  if (state === 'denied') {
    return (
      <section aria-labelledby="inv-list-title" lang="fr">
        <h1 id="inv-list-title" className="visually-hidden">
          Invitations &amp; décisions
        </h1>
        <PermissionDeniedState
          title="Accès non autorisé"
          description="Vous n'avez pas les droits pour consulter cet espace. Aucune information n'est révélée."
          action={{
            label: "Retour à l'accueil",
            // Sortie neutre (jamais un cul-de-sac). Pas de prop de navigation dédiée sur ce composant :
            // on retourne à l'accueil par la route hash (cohérent avec le fil d'Ariane de l'en-tête).
            onClick: () => {
              window.location.hash = '#/accueil';
            },
          }}
        />
      </section>
    );
  }

  // Ouverture d'une ligne (clic ou clavier Entrée/Espace — patron maquette role="link").
  const openRow = (e: EngagementListItem) => onOpen(e.engagementId);
  const onRowKey = (event: KeyboardEvent<HTMLTableRowElement>, e: EngagementListItem) => {
    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault();
      openRow(e);
    }
  };

  return (
    <section aria-labelledby="inv-list-title" lang="fr">
      <h1 id="inv-list-title" className="visually-hidden">
        Invitations &amp; décisions d'engagement
      </h1>
      {header}

      {/* ---- État : Chargement (skeleton, jamais un cadre blanc — R2) ---- */}
      {state === 'loading' && (
        <div className="card mt-2 !p-4" aria-label="Chargement des invitations">
          <Skeleton lines={1} label="Chargement des invitations…" />
          <Skeleton lines={4} variant="row" label="Chargement des invitations…" />
        </div>
      )}

      {/* ---- État : Erreur / indisponible (reprise — R2) ---- */}
      {(state === 'unavailable' || state === 'error') && (
        <div className="mt-2">
          <ErrorState
            title="Impossible de charger les invitations"
            description={
              state === 'unavailable'
                ? "Le service est momentanément indisponible. Réessayez dans un instant."
                : "Le service n'a pas répondu. Réessayez dans un instant."
            }
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        </div>
      )}

      {/* ---- État : Vide (guidant, jamais un cul-de-sac — R2) ---- */}
      {state === 'ready' && items.length === 0 && (
        <div className="empty mt-2" role="status">
          <span className="ill" aria-hidden="true">
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}><path d="M4 4h16v12H8l-4 4z" /></svg>
          </span>
          <h4>Aucune invitation</h4>
          <p>
            {canRegister
              ? "Aucune invitation reçue pour l'instant. Enregistrez la première pour lancer une décision d'engagement."
              : "Aucune invitation à afficher pour l'instant."}
          </p>
          {registerButton}
        </div>
      )}

      {/* ---- État : Succès (filtres + liste + pagination) ---- */}
      {state === 'ready' && items.length > 0 && (
        <>
          <div className="my-3.5 flex flex-wrap items-center gap-2" role="group" aria-label="Filtrer par statut d'engagement">
            {FILTERS.map((f) => {
              const pressed = filter === f.code;
              return (
                <button
                  key={f.code}
                  type="button"
                  aria-pressed={pressed}
                  onClick={() => onFilter(f.code)}
                  className={`rounded-pill border px-3.5 py-1.5 text-[13px] font-semibold ${
                    pressed ? 'border-brand bg-brand-subtle text-brand' : 'border-stroke bg-surface text-ink-soft'
                  }`}
                >
                  {f.label}
                </button>
              );
            })}
          </div>

          {filtered.length === 0 ? (
            <div className="empty mt-2" role="status">
              <span className="ill" aria-hidden="true">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}><path d="M4 4h16v12H8l-4 4z" /></svg>
              </span>
              <h4>Aucune invitation pour ce filtre</h4>
              <p>Aucune invitation ne correspond au statut sélectionné.</p>
              <button type="button" className="btn" onClick={() => onFilter('all')}>
                Afficher toutes les invitations
              </button>
            </div>
          ) : (
            <div className="card !p-1.5">
              <table>
                <caption className="visually-hidden">
                  Invitations et leur statut de décision d'engagement
                </caption>
                <thead>
                  <tr>
                    <th scope="col">Objet de l'invitation</th>
                    <th scope="col">Période</th>
                    <th scope="col">Émetteur</th>
                    <th scope="col" className="num">Réunions</th>
                    <th scope="col">Statut d'engagement</th>
                    <th scope="col"><span className="visually-hidden">Ouvrir</span></th>
                  </tr>
                </thead>
                <tbody>
                  {pageItems.map((e) => {
                    const status = decisionStatusLabel(e.decisionStatus);
                    const typ = engagementTypeLabel(e.type);
                    const conf = confidentialityLabel(e.confidentiality);
                    return (
                      <tr
                        key={e.engagementId}
                        className="cursor-pointer"
                        role="link"
                        tabIndex={0}
                        aria-label={`Ouvrir la décision d'engagement : ${e.title} — état ${status.fr}`}
                        onClick={() => openRow(e)}
                        onKeyDown={(event) => onRowKey(event, e)}
                      >
                        <td>
                          <b className="text-ink">{e.title}</b>
                          <div className="v mt-0.5 flex flex-wrap items-center gap-2 text-[11px]">
                            <span aria-label={`${typ.fr} (${typ.en})`} title={typ.en}>{typ.fr}</span>
                            {conf.tone !== 'none' ? (
                              <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>
                                {conf.fr}
                              </StatusBadge>
                            ) : null}
                          </div>
                        </td>
                        <td className="v">
                          {fmtDay(e.start)} → {fmtDay(e.end)}
                        </td>
                        <td>
                          <span className="flex items-center gap-2">
                            <span
                              className="flex h-[26px] w-[26px] items-center justify-center rounded-s bg-brand-subtle text-[11px] font-bold text-brand"
                              aria-hidden="true"
                            >
                              {initials(typ.fr)}
                            </span>
                            {typ.fr}
                          </span>
                        </td>
                        <td className="num v">{e.meetingCount}</td>
                        <td>
                          <StatusBadge tone={STATUS_TONE[status.tone]} en={status.en}>
                            {status.fr}
                          </StatusBadge>
                        </td>
                        <td className="rowcta">{IconChevron}</td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
              <div className="pager">
                <span className="mr-auto text-ink-soft">
                  Affichage {from}–{to} sur {filtered.length} invitation{filtered.length > 1 ? 's' : ''}
                </span>
              </div>
              <Pager page={safePage} pageCount={pageCount} onPage={setPage} label="Pagination des invitations" />
            </div>
          )}
        </>
      )}
    </section>
  );
}
