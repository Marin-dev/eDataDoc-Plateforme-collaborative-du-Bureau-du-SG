// BC-01 / ADR-037 (T-MTG-01) — Client HTTP de GESTION des réunions DEPUIS l'espace mission.
//
// La réunion porte deux liens optionnels (Engagement ET/OU Mission). Cette surface gère les réunions
// D'UNE MISSION : union des réunions HÉRITÉES de l'engagement au provisioning (R-MTG-03) et des réunions
// MISSION-ONLY (R-MTG-04). La gestion PRÉ-MISSION (engagement non provisionné) reste sur engagementApi.
//
// IMPORTANT (sécurité) : le client N'AUTORISE RIEN. La garde serveur décide (P03/P05 gèrent). Le client ne
// fournit NI auteur NI horodatage (résolus serveur). Un 403/404 est NEUTRE (non-divulgation). Les 422
// portent un champ pour un message ciblé sans perte de saisie.

/** Réunion d'une mission (union héritées + mission-only). `isMissionOnly` = pas de lien engagement (R-MTG-04). */
export interface MissionMeetingView {
  meetingId: string;
  title: string;
  start: string; // ISO 8601
  end: string; // ISO 8601
  engagementId: string | null;
  isMissionOnly: boolean;
}

/** Saisie d'ajout/édition d'une réunion sur la mission. `meetingId` présent en édition. */
export interface MissionMeetingInput {
  missionId: string;
  meetingId?: string;
  title: string;
  start: string; // ISO 8601
  end: string; // ISO 8601
}

export type ReadResult<T> =
  | { kind: 'ok'; value: T }
  | { kind: 'forbidden' }
  | { kind: 'notfound' }
  | { kind: 'unavailable' }
  | { kind: 'error'; status?: number };

export type WriteResult<T> =
  | { kind: 'ok'; value: T }
  | { kind: 'invalid'; field: string; message: string }
  | { kind: 'forbidden' }
  | { kind: 'notfound' }
  | { kind: 'unavailable' }
  | { kind: 'error'; status?: number };

async function readRead<T>(response: Response): Promise<ReadResult<T>> {
  if (response.status === 403) return { kind: 'forbidden' };
  if (response.status === 404) return { kind: 'notfound' };
  if (response.status === 503) return { kind: 'unavailable' };
  if (!response.ok) return { kind: 'error', status: response.status };
  return { kind: 'ok', value: (await response.json()) as T };
}

async function readWrite<T>(response: Response): Promise<WriteResult<T>> {
  if (response.status === 403) return { kind: 'forbidden' };
  if (response.status === 404) return { kind: 'notfound' };
  if (response.status === 422) {
    const body = (await response.json().catch(() => ({}))) as { field?: string; message?: string };
    return { kind: 'invalid', field: body.field ?? '(global)', message: body.message ?? 'Saisie invalide.' };
  }
  if (response.status === 503) return { kind: 'unavailable' };
  if (!response.ok) return { kind: 'error', status: response.status };
  return { kind: 'ok', value: (await response.json()) as T };
}

const jsonInit = (method: string, body: unknown, signal?: AbortSignal): RequestInit => ({
  method,
  credentials: 'same-origin',
  headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
  body: JSON.stringify(body),
  signal,
});

export interface MissionMeetingsApi {
  list(missionId: string, signal?: AbortSignal): Promise<ReadResult<MissionMeetingView[]>>;
  add(input: MissionMeetingInput, signal?: AbortSignal): Promise<WriteResult<{ meetingId: string }>>;
  update(input: MissionMeetingInput, signal?: AbortSignal): Promise<WriteResult<{ meetingId: string }>>;
  remove(missionId: string, meetingId: string, signal?: AbortSignal): Promise<WriteResult<Record<string, never>>>;
}

export function createHttpMissionMeetingsApi(baseUrl = ''): MissionMeetingsApi {
  const url = (path: string) => `${baseUrl.replace(/\/$/, '')}${path}`;
  const base = (missionId: string) => `/api/v1/missions/${encodeURIComponent(missionId)}/meetings`;
  return {
    list: async (missionId, signal) => {
      try {
        return await readRead<MissionMeetingView[]>(
          await fetch(url(base(missionId)), { method: 'GET', credentials: 'same-origin', headers: { Accept: 'application/json' }, signal }),
        );
      } catch {
        return { kind: 'error' };
      }
    },
    add: async (input, signal) => {
      try {
        return await readWrite(await fetch(url(base(input.missionId)), jsonInit('POST', input, signal)));
      } catch {
        return { kind: 'error' };
      }
    },
    update: async (input, signal) => {
      try {
        const path = `${base(input.missionId)}/${encodeURIComponent(input.meetingId ?? '')}`;
        return await readWrite(await fetch(url(path), jsonInit('PUT', input, signal)));
      } catch {
        return { kind: 'error' };
      }
    },
    remove: async (missionId, meetingId, signal) => {
      try {
        const path = `${base(missionId)}/${encodeURIComponent(meetingId)}`;
        return await readWrite(await fetch(url(path), { method: 'DELETE', credentials: 'same-origin', signal }));
      } catch {
        return { kind: 'error' };
      }
    },
  };
}
