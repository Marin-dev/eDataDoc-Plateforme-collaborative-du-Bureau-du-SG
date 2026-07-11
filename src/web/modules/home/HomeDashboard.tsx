// BC-08/03/02 · transverse — Accueil ROLE-AWARE « Mes tâches / demandes » (#1, US-002 + accueil-role.md).
//
// REFONTE UI (ADR-024) : reconstruit en Tailwind + DaisyUI (thème « edatadoc »), sans @fluentui. Il
// ASSEMBLE la fondation reskinnée (Skeleton, ErrorState, StatusBadge) + les classes partagées d'index.css
// (.card, .btn, .dl, .howto, table, .rowcta) et des utilitaires Tailwind à tokens là où la maquette diverge.
// Cible visuelle : prototypes/accueil-role.html + qualité de finition prototypes/espace-mission-workspace.html.
//
// MODERNISATION MESURÉE (UR5/W2, DANS le design-system — R1) : en-tête d'écran soigné (filet + hiérarchie),
// carte « Action prioritaire » signalée par un filet OR décoratif + pastille, raccourcis à survol raffiné,
// et surtout l'état Vide REFONDU (UR4/W1) : plus de checklist générique à ronds creux « wireframe », mais
// un CTA fort + un mini-guide CONCRET « comment ça marche » numéroté (piloté par homeContent.ts, par persona).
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
import type { HomeCta, HomeRoleContent, HomeShortcut } from './homeContent';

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

  // Colonne latérale du cockpit : CTA de rôle (masqué, pas grisé, si null) + raccourcis FILTRÉS.
  // TOUJOURS rendue (sauf skeleton de chargement) → le cockpit reste utile même si la file échoue (R2).
  const aside = (
    <>
      {cta ? <CtaCard cta={cta} onNavigate={onNavigate} /> : null}
      <ShortcutsCard shortcuts={content.shortcuts} onNavigate={onNavigate} className={cta ? 'mt-6' : ''} />
    </>
  );

  return (
    <section aria-label="Accueil — cockpit de rôle" lang="fr">
      <div className="border-b border-stroke-soft pb-5 pt-6">
        <p className="m-0 flex items-center gap-2 text-xs font-bold uppercase tracking-[0.08em] text-ink-soft">
          <span aria-hidden="true" className="inline-block h-3 w-[3px] rounded-sm bg-accent" />
          Tableau de bord personnel
        </p>
        <h1 className="mb-1.5 mt-2 text-[30px] font-semibold leading-[1.15] text-brand">Bonjour — {roleLabel}</h1>
        <p className="m-0 text-[15px] text-ink-soft">{sub}</p>
      </div>

      {/* US-006 — bloc « qui vous êtes / vos responsabilités » : résolu SYNCHRONE depuis le profil actif
          (front mapping verrouillé sur la table d'accès serveur), donc rendu IMMÉDIATEMENT dans TOUS les
          états — la file de tâches charge indépendamment (NFR : le cockpit ne bloque pas sur la file). */}
      <RoleResponsibilitiesBlock roleLabel={roleLabel} content={content} />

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
          // La file a son propre état d'erreur ; le cockpit (rôle + CTA + raccourcis) reste utile (R2, zéro cul-de-sac).
          <HomeGrid
            main={
              <div className="card">
                <ErrorState
                  title="Impossible de charger vos tâches"
                  description="Le service n’a pas répondu. Vérifiez votre connexion, puis réessayez."
                  action={{ label: 'Réessayer', onClick: () => void load() }}
                />
              </div>
            }
            aside={aside}
          />
        ) : state === 'empty' ? (
          // État Vide utile : onboarding guidant (bloc rôle au-dessus déjà rendu) + CTA/raccourcis latéraux
          // FILTRÉS par rôle (jamais une sortie vers une rubrique refusée — corrige l'ancien lien Knowledge
          // Centre en dur, cul-de-sac pour P04/P06). Le CTA vit dans la carte d'onboarding, non dupliqué à droite.
          <HomeGrid main={<OnboardCard content={content} onNavigate={onNavigate} />} aside={<ShortcutsCard shortcuts={content.shortcuts} onNavigate={onNavigate} />} />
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
            aside={aside}
          />
        )}
      </div>
    </section>
  );
}

/**
 * US-006 — Bloc « Vous êtes [rôle] » + responsabilités explicites du rôle. Contenu STATIQUE dérivé de
 * personas.md (aucune donnée de portée/Department, aucun contenu confidentiel — R5) : rendu synchrone,
 * même en chargement/erreur de la file. Bilingue (R4 : libellé FR + canonique EN en title/aria). Chaque
 * responsabilité est doublée d'une puce ET d'un libellé (jamais couleur seule — R3).
 */
export function RoleResponsibilitiesBlock({ roleLabel, content }: { roleLabel: string; content: HomeRoleContent }) {
  return (
    <div className="card mt-4 border-l-[6px] border-l-brand">
      <p className="m-0 text-xs font-bold uppercase tracking-[0.06em] text-ink-soft">Votre rôle</p>
      <h2 className="m-0 mb-1 mt-1 text-[19px] font-semibold text-brand">
        Vous êtes <span title={content.roleEn} aria-label={`${roleLabel} (${content.roleEn})`}>{roleLabel}</span>
      </h2>
      <p className="m-0 mb-3 text-[13px] text-ink-soft">{content.roleSummary}</p>
      <p className="m-0 mb-2 text-xs font-semibold text-ink">Vos responsabilités</p>
      <ul className="m-0 grid list-none grid-cols-1 gap-x-5 gap-y-2.5 p-0 sm:grid-cols-2">
        {content.responsibilities.map((r) => (
          <li key={r.label} className="flex items-start gap-2.5 text-[13px] leading-snug text-ink">
            <span aria-hidden="true" className="mt-px inline-flex h-5 w-5 flex-none items-center justify-center rounded-full bg-brand-subtle text-brand">
              <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5} className="h-3 w-3">
                <path d="M5 12l4 4L19 6" />
              </svg>
            </span>
            <span title={r.en}>{r.label}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}

/** Carte CTA de rôle (action prioritaire). Extraite pour être réutilisée dans les états Succès et Erreur. */
function CtaCard({ cta, onNavigate }: { cta: HomeCta; onNavigate: (path: string) => void }) {
  return (
    <div className="card border-t-[3px] border-t-accent">
      <div className="mb-2 flex items-center gap-2.5">
        <span aria-hidden="true" className="inline-flex h-7 w-7 flex-none items-center justify-center rounded-full bg-brand-subtle text-brand">
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} className="h-4 w-4">
            <path d="M13 2L3 14h7l-1 8 10-12h-7l1-8z" />
          </svg>
        </span>
        <h3 className="m-0">Action prioritaire</h3>
      </div>
      <p className="m-0 mb-3.5 text-[13px] text-ink-soft">{cta.hint}</p>
      <button type="button" className="btn primary w-full justify-center" title={cta.en} onClick={() => onNavigate(cta.path)}>
        {IconPlus}
        {cta.label}
      </button>
    </div>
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

/**
 * État Vide / onboarding — REFONDU (UR4/W1, UR5/W2). Plus de checklist générique à ronds creux
 * « wireframe » : une carte en deux zones DANS le design-system. Zone haute = valeur du rôle +
 * message « vos … apparaîtront ici » + CTA FORT (jamais un cul-de-sac, R2/R5) ; zone basse (fond
 * canvas, filet) = mini-guide CONCRET « comment ça marche » NUMÉROTÉ, piloté par homeContent.ts
 * (par persona — jamais recalculé ici). Le numéro est décoratif (aria-hidden) ; l'ordre est porté
 * par <ol> pour les lecteurs d'écran.
 */
export function OnboardCard({ content, onNavigate }: { content: HomeRoleContent; onNavigate: (path: string) => void }) {
  const cta = content.primaryCta;
  return (
    <div className="card !overflow-hidden !p-0 border-l-[6px] border-l-accent">
      <div className="p-5 sm:p-6">
        <p className="m-0 text-xs font-bold uppercase tracking-[0.06em] text-ink-soft">Pour démarrer</p>
        <h3 className="m-0 mb-2 mt-1.5 text-[19px] leading-snug text-brand">{content.valueLine}</h3>
        <p className="m-0 text-[15px] text-ink-soft">{content.onboardLead}</p>
        {cta ? (
          <button type="button" className="btn primary mt-5" title={cta.en} onClick={() => onNavigate(cta.path)}>
            {IconPlus}
            {cta.label}
          </button>
        ) : null}
      </div>
      <div className="border-t border-stroke-soft bg-canvas p-5 sm:p-6">
        <p className="m-0 mb-3 text-xs font-bold uppercase tracking-[0.06em] text-ink-soft">Comment ça marche</p>
        <ol className="howto">
          {content.howItWorks.map((step, i) => (
            <li key={step.title}>
              <span className="n" aria-hidden="true">{i + 1}</span>
              <div>
                <div className="t">{step.title}</div>
                <div className="s">{step.sub}</div>
              </div>
            </li>
          ))}
        </ol>
      </div>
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
            <button
              type="button"
              className="group -mx-2 flex w-full items-center gap-3 rounded-m px-2 py-1 text-left transition-colors hover:bg-canvas"
              style={{ cursor: 'pointer', font: 'inherit' }}
              title={s.en}
              onClick={() => onNavigate(s.path)}
            >
              <span className="who">
                <span className="t block text-brand">{s.label}</span>
                <span className="s block">{s.group}</span>
              </span>
              <svg
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                strokeWidth={2}
                aria-hidden="true"
                className="ml-auto h-4 w-4 flex-none text-ink-soft transition-transform group-hover:translate-x-0.5 group-hover:text-brand"
              >
                <path d="M9 6l6 6-6 6" />
              </svg>
            </button>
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
