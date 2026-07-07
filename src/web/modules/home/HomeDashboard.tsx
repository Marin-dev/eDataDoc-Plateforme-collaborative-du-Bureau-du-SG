// BC-08/03/02 · transverse — Accueil ROLE-AWARE « Mes tâches / demandes » (#1, US-002 + accueil-role.md).
//
// REFONTE UI (ADR-024) : reconstruit en Tailwind + DaisyUI (thème « edatadoc »), sans @fluentui. Il
// ASSEMBLE la fondation reskinnée (Skeleton, ErrorState, StatusBadge) + les classes partagées d'index.css
// (.card, .btn, .dl, table, .rowcta) et des utilitaires Tailwind à tokens là où la maquette diverge
// (.greet, .home-grid, .onboard, .checklist, .taskcard). Cible visuelle : prototypes/accueil-role.html.
//
// Le CÂBLAGE est conservé : la liste vient de requestsApi.myTasks (agrégation BC-03 demandes ↔ BC-09
// notifications), déjà FILTRÉE CÔTÉ SERVEUR par droits (R-ACC-06) — aucune tâche hors périmètre reçue.
// « En retard » est DÉRIVÉ SERVEUR (jamais recalculé, R4). Le rôle pilote UNIQUEMENT la présentation
// (salutation, CTA, onboarding, raccourcis) via `content` : aucune décision d'accès côté client (R5).
// États (R2, zéro cul-de-sac) : Chargement (skeleton) / Vide=Onboarding guidant / Succès / Erreur (reprise).

import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import { ErrorState, Skeleton, StatusBadge, type StatusTone } from '../../src/foundation';
import { type DashboardTaskView, type RequestsApi } from '../requests/requestsApi';
import { draftStatusLabel, departmentLabel, confidentialityLabel } from '../requests/requestsLabels';
import type { HomeRoleContent, HomeShortcut } from './homeContent';

type ViewState = 'loading' | 'ready' | 'empty' | 'error';

export interface HomeDashboardProps {
  api: RequestsApi;
  /** Libellé FR du rôle actif (salutation). */
  roleLabel: string;
  /** Contenu role-aware (CTA, onboarding, raccourcis) — cf. homeContent. */
  content: HomeRoleContent;
  /** Navigation interne (CTA + raccourcis). */
  onNavigate: (path: string) => void;
  /** Ouvrir une tâche (demande/notification) — action DANS la plateforme. */
  onOpenTask?: (task: DashboardTaskView) => void;
}

const IconPlus = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M12 5v14M5 12h14" /></svg>
);
const IconChevron = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M9 6l6 6-6 6" /></svg>
);

export function HomeDashboard({ api, roleLabel, content, onNavigate, onOpenTask }: HomeDashboardProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [tasks, setTasks] = useState<DashboardTaskView[]>([]);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setState('loading');

    const result = await api.myTasks(controller.signal);
    if (controller.signal.aborted) return;

    switch (result.kind) {
      case 'ok':
        setTasks(result.value);
        setState(result.value.length === 0 ? 'empty' : 'ready');
        break;
      // Neutre (R5) : un refus ne divulgue rien — l'accueil reste accessible, contenu simplement vide.
      case 'forbidden':
        setTasks([]);
        setState('empty');
        break;
      default:
        setState('error');
    }
  }, [api]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  const overdueCount = tasks.filter((t) => t.overdue).length;
  const cta = content.primaryCta;

  // Salutation : sous-titre dynamique en état « prêt », phrase de valeur du rôle sinon.
  const sub =
    state === 'ready'
      ? `Vous avez ${tasks.length} tâche${tasks.length > 1 ? 's' : ''} prioritaire${tasks.length > 1 ? 's' : ''}${
          overdueCount > 0 ? ` — dont ${overdueCount} en retard` : ''
        }.`
      : content.sub;

  return (
    <section aria-label="Accueil — Mes tâches / demandes" lang="fr">
      <div className="pt-5 pb-1">
        <p className="m-0 text-xs font-bold uppercase tracking-[0.06em] text-ink-soft">Tableau de bord personnel</p>
        <h1 className="mb-1 mt-1.5 text-[28px] font-semibold leading-tight text-brand">Bonjour — {roleLabel}</h1>
        <p className="m-0 text-ink-soft">{sub}</p>
      </div>

      <div role="status" aria-live="polite">
        {state === 'loading' ? (
          <HomeGrid
            main={
              <div className="card !p-5">
                <Skeleton lines={1} label="Chargement de vos tâches" />
                <Skeleton lines={4} variant="row" label="Chargement de vos tâches" />
              </div>
            }
            aside={
              <>
                <div className="card"><Skeleton lines={2} /></div>
                <div className="card mt-6"><Skeleton lines={3} /></div>
              </>
            }
          />
        ) : state === 'error' ? (
          <div className="card">
            <ErrorState
              title="Impossible de charger votre tableau de bord"
              description="Le service n’a pas répondu. Vérifiez votre connexion, puis réessayez."
              action={{ label: 'Réessayer', onClick: () => void load() }}
            />
          </div>
        ) : state === 'empty' ? (
          <HomeGrid
            main={<OnboardCard content={content} onNavigate={onNavigate} />}
            aside={
              <div className="card">
                <h3 className="mt-0">Besoin d’aide&nbsp;?</h3>
                <p className="text-[13px] text-ink-soft">
                  Parcourez le Knowledge Centre pour réutiliser un modèle existant, ou consultez le calendrier des missions.
                </p>
                <button type="button" className="btn w-full justify-center" onClick={() => onNavigate('/knowledge-centre')}>
                  Ouvrir le Knowledge Centre
                </button>
              </div>
            }
          />
        ) : (
          <HomeGrid
            main={
              <div className="card !overflow-hidden !p-0">
                <header className="flex items-center justify-between border-b border-stroke px-5 py-4">
                  <h3 className="m-0 text-[15px] text-brand">Mes tâches / demandes</h3>
                  {overdueCount > 0 ? (
                    <StatusBadge tone="danger" en="Overdue">{overdueCount} en retard</StatusBadge>
                  ) : null}
                </header>
                <HomeTaskTable tasks={tasks} onOpenTask={onOpenTask} />
              </div>
            }
            aside={
              <>
                {cta ? (
                  <div className="card">
                    <h3 className="mt-0">Action prioritaire</h3>
                    <p className="m-0 mb-3.5 text-[13px] text-ink-soft">{cta.hint}</p>
                    <button
                      type="button"
                      className="btn primary w-full justify-center"
                      title={cta.en}
                      onClick={() => onNavigate(cta.path)}
                    >
                      {IconPlus}
                      {cta.label}
                    </button>
                  </div>
                ) : null}
                <ShortcutsCard shortcuts={content.shortcuts} onNavigate={onNavigate} className={cta ? 'mt-6' : ''} />
              </>
            }
          />
        )}
      </div>
    </section>
  );
}

/** Grille 2 colonnes de l'accueil (principale + latérale) — patron maquette « .home-grid ». */
function HomeGrid({ main, aside }: { main: ReactNode; aside: ReactNode }) {
  return (
    <div className="mt-6 grid items-start gap-6 lg:grid-cols-[1fr_320px]">
      <div>{main}</div>
      <div>{aside}</div>
    </div>
  );
}

/** Carte d'onboarding 1re visite / état vide — jamais un cul-de-sac (CTA du rôle présent). */
export function OnboardCard({ content, onNavigate }: { content: HomeRoleContent; onNavigate: (path: string) => void }) {
  const cta = content.primaryCta;
  return (
    <div className="card border-l-[6px] border-l-accent">
      <h3 className="m-0 mb-2 text-[18px] text-brand">{content.valueLine}</h3>
      <p className="m-0 mb-4 text-ink-soft">{content.onboardLead}</p>
      <ul className="m-0 mb-4 flex list-none flex-col gap-3 p-0">
        {content.checklist.map((item) => (
          <li key={item.title} className="flex items-start gap-3">
            <svg
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth={2}
              aria-hidden="true"
              className={`h-5 w-5 flex-none ${item.done ? 'text-brand' : 'text-stroke'}`}
            >
              <circle cx="12" cy="12" r="9" />
              {item.done ? <path d="M8 12l3 3 5-5" /> : null}
            </svg>
            <div>
              <div className="text-[13px] font-semibold text-ink">{item.title}</div>
              <div className="text-xs text-ink-soft">{item.sub}</div>
            </div>
          </li>
        ))}
      </ul>
      {cta ? (
        <button type="button" className="btn primary" title={cta.en} onClick={() => onNavigate(cta.path)}>
          {IconPlus}
          {cta.label}
        </button>
      ) : null}
    </div>
  );
}

/** Raccourcis de section (masqués si le rôle n'y a pas accès — la liste est déjà filtrée par rôle). */
function ShortcutsCard({
  shortcuts,
  onNavigate,
  className = '',
}: {
  shortcuts: HomeShortcut[];
  onNavigate: (path: string) => void;
  className?: string;
}) {
  if (shortcuts.length === 0) return null;
  return (
    <div className={`card ${className}`}>
      <h3 className="mt-0">Raccourcis</h3>
      <ul className="dl">
        {shortcuts.map((s) => (
          <li key={s.path}>
            <div className="who">
              <div className="t">
                <button
                  type="button"
                  className="border-none bg-transparent p-0 font-semibold text-brand"
                  style={{ cursor: 'pointer', font: 'inherit' }}
                  title={s.en}
                  onClick={() => onNavigate(s.path)}
                >
                  {s.label}
                </button>
              </div>
              <div className="s">{s.group}</div>
            </div>
          </li>
        ))}
      </ul>
    </div>
  );
}

/**
 * Liste priorisée « Mes tâches / demandes » (exportée pour la preuve L3/UI). Ordre serveur conservé
 * (en retard d'abord). Statut DÉRIVÉ serveur, jamais couleur seule (StatusBadge = point + libellé + EN).
 */
export function HomeTaskTable({
  tasks,
  onOpenTask,
}: {
  tasks: DashboardTaskView[];
  onOpenTask?: (task: DashboardTaskView) => void;
}) {
  const dateFmt = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium' });
  return (
    <table>
      <caption className="visually-hidden">Mes tâches et demandes, les plus urgentes d’abord</caption>
      <thead>
        <tr>
          <th scope="col">Sujet</th>
          <th scope="col">Origine / Direction</th>
          <th scope="col">Échéance</th>
          <th scope="col">Statut</th>
          <th scope="col"><span className="visually-hidden">Actions</span></th>
        </tr>
      </thead>
      <tbody>
        {tasks.map((task) => {
          const status = task.status ? draftStatusLabel(task.status) : null;
          const tone: StatusTone = task.overdue ? 'danger' : (status?.tone ?? 'neutral');
          const originLabel = task.origin === 'Notification' ? 'Notification' : 'Demande d’inputs';
          const context = task.departmentCode ? departmentLabel(task.departmentCode) : originLabel;
          // R-AUDIT-03 (US-002) : le contenu C2/C3 n'est jamais rendu EN CLAIR sur l'accueil (surface
          // d'agrégation transverse). Le titre d'une tâche confidentielle est ANONYMISÉ en libellé neutre
          // (le détail reste accessible sur l'écran dédié, où le serveur applique l'habilitation au contenu) ;
          // un marqueur de confidentialité cohérent (design-system, jamais couleur seule — R3) le signale.
          const confidential =
            task.classification === 'Confidential' || task.classification === 'HighlyConfidential';
          const conf = confidentialityLabel(task.classification);
          const displayTitle = confidential ? 'Élément confidentiel' : task.title;
          return (
            <tr key={`${task.origin}:${task.sourceId}`}>
              <td>
                <div className="font-semibold text-brand">
                  {onOpenTask ? (
                    <button
                      type="button"
                      className="border-none bg-transparent p-0 text-left font-semibold text-brand"
                      style={{ cursor: 'pointer', font: 'inherit' }}
                      onClick={() => onOpenTask(task)}
                    >
                      {displayTitle}
                    </button>
                  ) : (
                    displayTitle
                  )}
                </div>
                {confidential ? (
                  <div className="mt-0.5">
                    <span
                      className={`inline-flex items-center gap-1 rounded px-1.5 py-0.5 text-[11px] font-semibold ${
                        conf.tone === 'highly' ? 'bg-danger-bg text-danger' : 'bg-warning-bg text-warning'
                      }`}
                      title={conf.en}
                    >
                      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true" className="h-3 w-3">
                        <rect x="5" y="11" width="14" height="9" rx="1" />
                        <path d="M8 11V7a4 4 0 0 1 8 0v4" />
                      </svg>
                      {conf.fr}
                    </span>
                  </div>
                ) : null}
                <div className="text-xs text-ink-soft">{originLabel}</div>
              </td>
              <td className="v">{context}</td>
              <td className="v">
                {task.dueUtc ? <time dateTime={task.dueUtc}>{dateFmt.format(new Date(task.dueUtc))}</time> : '—'}
              </td>
              <td>
                {task.overdue ? (
                  <StatusBadge tone="danger" en="Overdue">
                    <span aria-hidden="true">⚠ </span>En retard
                  </StatusBadge>
                ) : status ? (
                  <StatusBadge tone={tone} en={status.en}>{status.fr}</StatusBadge>
                ) : (
                  <span className="text-ink-soft">—</span>
                )}
              </td>
              <td className="rowcta">
                {onOpenTask ? (
                  <button type="button" className="btn ghost" aria-label={`Ouvrir : ${displayTitle}`} onClick={() => onOpenTask(task)}>
                    {IconChevron}
                  </button>
                ) : null}
              </td>
            </tr>
          );
        })}
      </tbody>
    </table>
  );
}
