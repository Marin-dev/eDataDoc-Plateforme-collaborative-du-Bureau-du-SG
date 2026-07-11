// BC-09 — Client du centre de notifications (US-005 / US-037).
//
// Notifications PLATEFORME uniquement (DEC-0015) : aucun appel e-mail/externe. Le client ne fait
// que LIRE le centre (regroupé par mission, filtré serveur selon le PermissionScope) et POSTer un
// accusé de lecture — deux actions qui restent DANS la plateforme (SEC-REQ-25). La session (cookie
// httpOnly) porte l'identité serveur ; aucun identité/portée n'est envoyée par le client.

export interface NotificationView {
  notificationId: string;
  typeCode: string; // code canonique EN -> libellé FR calculé par notificationLabels
  missionId: string;
  missionLabel: string; // métadonnée non sensible (R-NOT-01)
  occurredAt: string; // ISO 8601, horodatage serveur
  createdAt: string;
  isRead: boolean;
}

export interface MissionNotificationGroupView {
  missionId: string;
  missionLabel: string;
  unreadCount: number;
  latestAt: string;
  notifications: NotificationView[];
}

export type NotificationCenterResult =
  | { kind: 'ok'; groups: MissionNotificationGroupView[] }
  | { kind: 'unauthorized' } // 401 — non authentifié
  | { kind: 'error'; status?: number };

export type MarkReadResult =
  | { kind: 'ok' }
  | { kind: 'notfound' } // 404 neutre (anti-IDOR : hors périmètre OU inexistante)
  | { kind: 'unauthorized' }
  | { kind: 'error'; status?: number };

export interface NotificationCenterQuery {
  missionId?: string;
  maxResults?: number;
}

/** Lit le centre de notifications regroupé par mission. */
export async function fetchNotifications(
  query: NotificationCenterQuery = {},
  signal?: AbortSignal,
): Promise<NotificationCenterResult> {
  const params = new URLSearchParams();
  if (query.missionId) params.set('missionId', query.missionId);
  if (query.maxResults) params.set('maxResults', String(query.maxResults));

  try {
    const response = await fetch(`/api/v1/notifications?${params.toString()}`, {
      method: 'GET',
      credentials: 'same-origin',
      headers: { Accept: 'application/json' },
      signal,
    });

    if (response.status === 401) return { kind: 'unauthorized' };
    if (!response.ok) return { kind: 'error', status: response.status };

    const groups = (await response.json()) as MissionNotificationGroupView[];
    return { kind: 'ok', groups };
  } catch {
    return { kind: 'error' };
  }
}

/**
 * Marque une notification comme lue (accusé de lecture, reste dans la plateforme).
 * Un 404 est NEUTRE : il ne révèle pas si la notification n'existe pas ou est hors périmètre.
 */
export async function markNotificationRead(
  notificationId: string,
  signal?: AbortSignal,
): Promise<MarkReadResult> {
  try {
    const response = await fetch(`/api/v1/notifications/${encodeURIComponent(notificationId)}/read`, {
      method: 'POST',
      credentials: 'same-origin',
      headers: { Accept: 'application/json' },
      signal,
    });

    if (response.status === 204) return { kind: 'ok' };
    if (response.status === 401) return { kind: 'unauthorized' };
    if (response.status === 404) return { kind: 'notfound' };
    return { kind: 'error', status: response.status };
  } catch {
    return { kind: 'error' };
  }
}
