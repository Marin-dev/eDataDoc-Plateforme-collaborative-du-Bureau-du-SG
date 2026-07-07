// BC-09 — Écran « Centre de notifications » (NotificationCenter), US-005 / US-037.
//
// REFONTE UI (ADR-024) : reconstruit en Tailwind + DaisyUI (thème « edatadoc ») sur le patron du
// PILOTE MissionWorkspace. Plus aucun @fluentui/react-components : on assemble la FONDATION reskinnée
// (Skeleton, EmptyState, ErrorState, PermissionDeniedState, StatusBadge) + les classes globales
// (.crumb, .pagehead-row, .card, .btn, badges) et des utilitaires Tailwind à tokens là où la maquette
// diverge. Cible visuelle : livrables/02-ui/prototypes/notifications.html.
//
// La LOGIQUE et le CÂBLAGE sont conservés à l'identique : fetchNotifications / markNotificationRead
// (notificationsApi, non modifié). Kinds gérés inchangés : ok / unauthorized / error, et notfound sur
// markRead (404 NEUTRE anti-IDOR — ne divulgue pas l'existence, on rafraîchit depuis le serveur).
//
// DEC-0015 : notifications PLATEFORME uniquement — aucun libellé/affordance e-mail ou externe
// (SEC-REQ-25 anti shadow IT). Anti-surcharge RUX6 : notifications regroupées PAR MISSION.
// États (R2, zéro cul-de-sac) : Chargement (skeleton) / Vide (guidant + sortie) / Succès (liste
// groupée) / Erreur (reprise) / Session expirée (état neutre, sortie). Libellés de TYPE réutilisés
// depuis notificationLabels (DEC-0021, R4) — jamais recalculés. A11y (R3) : région live role="status",
// non-lu doublé d'un point + libellé (jamais couleur seule), FR affiché + EN canonique en title/aria.

import { useCallback, useEffect, useRef, useState } from 'react';
import { EmptyState, ErrorState, PermissionDeniedState, Skeleton, StatusBadge } from '../../src/foundation';
import {
  type MissionNotificationGroupView,
  type NotificationCenterQuery,
  fetchNotifications,
  markNotificationRead,
} from './notificationsApi';
import { labelForNotification } from './notificationLabels';

type ViewState = 'loading' | 'ready' | 'empty' | 'unauthorized' | 'error';

export interface NotificationCenterProps {
  query?: NotificationCenterQuery;
  /** Action de sortie proposée dans les états vide/erreur/non authentifié (jamais un cul-de-sac). */
  onExit?: () => void;
  /** Ouvrir la mission concernée — action DANS la plateforme (jamais un lien externe, SEC-REQ-25). */
  onOpenMission?: (missionId: string) => void;
}

export function NotificationCenter({ query, onExit, onOpenMission }: NotificationCenterProps) {
  const [state, setState] = useState<ViewState>('loading');
  const [groups, setGroups] = useState<MissionNotificationGroupView[]>([]);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;

    setState('loading');
    const result = await fetchNotifications(query, controller.signal);
    if (controller.signal.aborted) return;

    switch (result.kind) {
      case 'ok':
        setGroups(result.groups);
        setState(result.groups.length === 0 ? 'empty' : 'ready');
        break;
      case 'unauthorized':
        setState('unauthorized');
        break;
      default:
        setState('error');
        break;
    }
  }, [query]);

  useEffect(() => {
    void load();
    return () => abortRef.current?.abort();
  }, [load]);

  const onMarkRead = useCallback(
    async (notificationId: string) => {
      const result = await markNotificationRead(notificationId);
      // 404 NEUTRE (anti-IDOR) ou succès : on rafraîchit l'état depuis le serveur (source de vérité).
      if (result.kind === 'ok' || result.kind === 'notfound') {
        await load();
      } else if (result.kind === 'unauthorized') {
        setState('unauthorized');
      } else {
        setState('error');
      }
    },
    [load],
  );

  const totalUnread = groups.reduce((sum, g) => sum + g.unreadCount, 0);

  return (
    <section aria-labelledby="notifications-title" lang="fr">
      {/* Fil d'Ariane + en-tête d'écran (patron maquette : .crumb / .pagehead-row) */}
      <div className="crumb">
        <a href="#/accueil">Mon espace</a> › Notifications
      </div>
      <div className="pagehead-row">
        <div>
          <h1 id="notifications-title" className="m-0 text-[26px] font-semibold text-ink">
            Centre de notifications
            {state === 'ready' && totalUnread > 0 ? (
              <StatusBadge tone="info" en={`${totalUnread} unread`}>
                <span className="ml-3 align-middle">{totalUnread} non lues</span>
              </StatusBadge>
            ) : null}
          </h1>
          <p className="mt-2 text-[13px] text-ink-soft">
            Alertes <b>plateforme</b> (pas d'e-mail au MVP), <b>groupées par mission</b> et priorisées.
            Chaque alerte renvoie vers l'objet concerné, dans la plateforme.
          </p>
        </div>
      </div>

      {/* Région live : annonce les changements d'état (arrivée, accusé de lecture) aux lecteurs d'écran (R3). */}
      <div role="status" aria-live="polite" className="mt-4">
        {state === 'loading' ? (
          <Skeleton lines={4} variant="row" label="Chargement des notifications" />
        ) : state === 'empty' ? (
          <EmptyState
            title="Aucune notification"
            description="Vous êtes à jour. Les nouvelles alertes de vos missions apparaîtront ici, regroupées par mission."
            action={{ label: 'Voir mes missions', onClick: () => onExit?.() }}
          />
        ) : state === 'unauthorized' ? (
          <PermissionDeniedState
            title="Session expirée"
            description="Reconnectez-vous pour consulter vos notifications. Aucun détail n'est exposé."
            action={{ label: "Revenir à l'accueil", onClick: () => onExit?.() }}
          />
        ) : state === 'error' ? (
          <ErrorState
            title="Notifications indisponibles"
            description="Le centre de notifications n'a pas pu être chargé. Réessayez dans un instant."
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        ) : (
          <MissionGroups groups={groups} onMarkRead={onMarkRead} onOpenMission={onOpenMission} />
        )}
      </div>
    </section>
  );
}

export function MissionGroups({
  groups,
  onMarkRead,
  onOpenMission,
}: {
  groups: MissionNotificationGroupView[];
  onMarkRead: (notificationId: string) => void;
  onOpenMission?: (missionId: string) => void;
}) {
  const dateFmt = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium', timeStyle: 'short' });

  return (
    <ul aria-label="Notifications regroupées par mission" className="m-0 list-none p-0">
      {groups.map((group) => (
        <li key={group.missionId} className="mb-6">
          {/* En-tête de groupe = mission (RUX6). Ouvrir reste DANS la plateforme (pas de lien externe). */}
          <div className="mb-2 flex items-center gap-2.5 px-1">
            {onOpenMission ? (
              <button
                type="button"
                className="btn ghost !px-1 text-[13px] font-bold text-brand"
                onClick={() => onOpenMission(group.missionId)}
                title="Mission Workspace"
                aria-label={`Ouvrir la mission ${group.missionLabel || group.missionId} (Mission Workspace)`}
              >
                {group.missionLabel || group.missionId}
              </button>
            ) : (
              <h3
                className="m-0 text-[13px] font-bold text-brand"
                title="Mission Workspace"
                aria-label={`Mission ${group.missionLabel || group.missionId} (Mission Workspace)`}
              >
                {group.missionLabel || group.missionId}
              </h3>
            )}
            {group.unreadCount > 0 ? (
              <StatusBadge tone="info" en={`${group.unreadCount} unread`}>
                {group.unreadCount} non {group.unreadCount > 1 ? 'lues' : 'lue'}
              </StatusBadge>
            ) : null}
            <span className="h-px flex-1 bg-stroke-soft" aria-hidden="true" />
          </div>

          <ul className="m-0 list-none p-0">
            {group.notifications.map((n) => {
              const label = labelForNotification(n.typeCode);
              return (
                <li
                  key={n.notificationId}
                  className={`mb-2 flex items-start justify-between gap-3 rounded-m border border-stroke px-3.5 py-3 ${
                    n.isRead ? 'bg-surface' : 'border-l-[3px] border-l-brand bg-brand-subtle'
                  }`}
                >
                  <div className="min-w-0 flex-1">
                    {/* FR affiché + canonique EN en title/aria-label (DEC-0021, R4). Non lu doublé d'un
                        POINT + libellé « non lue » (jamais couleur/graisse seule — R3). */}
                    <span
                      className={`flex flex-wrap items-center gap-2 ${n.isRead ? 'font-medium text-ink-soft' : 'font-semibold text-ink'}`}
                      title={label.en}
                      aria-label={`${label.fr} (${label.en})${n.isRead ? '' : ' — non lue'}`}
                    >
                      {!n.isRead ? (
                        <span className="inline-block h-1.5 w-1.5 rounded-full bg-brand" aria-hidden="true" />
                      ) : null}
                      {label.fr}
                      {!n.isRead ? (
                        <span className="rounded-pill bg-brand px-1.5 py-px text-[10px] font-bold uppercase tracking-wide text-white">
                          Nouveau
                        </span>
                      ) : null}
                    </span>
                    <div className="mt-1.5 flex flex-wrap items-center gap-2 text-[11px] text-ink-soft">
                      <StatusBadge tone="neutral" en={label.en}>
                        {label.fr}
                      </StatusBadge>
                      <span className="inline-block h-[3px] w-[3px] rounded-full bg-stroke" aria-hidden="true" />
                      <time dateTime={n.createdAt}>{dateFmt.format(new Date(n.createdAt))}</time>
                    </div>
                  </div>
                  {!n.isRead ? (
                    <button
                      type="button"
                      className="btn ghost"
                      onClick={() => onMarkRead(n.notificationId)}
                      aria-label={`Marquer « ${label.fr} » comme lue`}
                    >
                      Marquer lu
                    </button>
                  ) : null}
                </li>
              );
            })}
          </ul>
        </li>
      ))}
    </ul>
  );
}
