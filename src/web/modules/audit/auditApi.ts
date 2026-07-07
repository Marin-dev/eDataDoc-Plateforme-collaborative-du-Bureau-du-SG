// BC-10 — Client de lecture du journal d'audit (US-004).
// Lecture seule : aucune fonction d'écriture n'est exposée (le journal est alimenté en
// interne côté serveur via l'outbox). Distingue explicitement le refus d'accès (403) des
// autres erreurs pour piloter l'état « Permission refusée » sans révéler de contenu.

export interface AuditEventView {
  eventId: string;
  eventTypeCode: string;
  actorId: string;
  actorRole: string;
  actorDisplayName?: string | null;
  targetType: string;
  targetId: string;
  version?: string | null;
  occurredAt: string; // ISO 8601, horodatage serveur (SEC-REQ-17)
  recordedAt: string;
  summary: string;
}

export type AuditTrailResult =
  | { kind: 'ok'; entries: AuditEventView[] }
  | { kind: 'forbidden' } // 403 — accès refusé, aucun contenu révélé
  | { kind: 'error'; status?: number };

export interface AuditTrailQuery {
  missionId?: string;
  targetId?: string;
  /** US-053 (R-AUDIT-09) : filtre serveur par VERSION figée exacte (rechargement, borné/validé serveur). */
  version?: string;
  /** US-053 (R-AUDIT-09) : filtre serveur par ÉTAPE = code d'événement du catalogue fermé (validé serveur). */
  eventType?: string;
  maxResults?: number;
}

/**
 * Appelle l'API lecture du journal. La session (cookie httpOnly) porte l'identité serveur ;
 * aucune identité/horodatage n'est envoyé par le client (AB-09).
 */
export async function fetchAuditTrail(
  query: AuditTrailQuery = {},
  signal?: AbortSignal,
): Promise<AuditTrailResult> {
  const params = new URLSearchParams();
  if (query.missionId) params.set('missionId', query.missionId);
  if (query.targetId) params.set('targetId', query.targetId);
  if (query.version) params.set('version', query.version);
  if (query.eventType) params.set('eventType', query.eventType);
  if (query.maxResults) params.set('maxResults', String(query.maxResults));

  try {
    const response = await fetch(`/api/v1/audit?${params.toString()}`, {
      method: 'GET',
      credentials: 'same-origin',
      headers: { Accept: 'application/json' },
      signal,
    });

    if (response.status === 403) return { kind: 'forbidden' };
    if (!response.ok) return { kind: 'error', status: response.status };

    const entries = (await response.json()) as AuditEventView[];
    return { kind: 'ok', entries };
  } catch {
    return { kind: 'error' };
  }
}
