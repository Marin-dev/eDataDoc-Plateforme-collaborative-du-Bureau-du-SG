// BC-01 — Client de lecture du calendrier des missions et de la recherche (US-010, US-013).
//
// IMPORTANT (sécurité) : ce client ne fait qu'APPELER le serveur. AUCUNE décision de visibilité
// n'est prise côté client. Le filtrage public/interne-confidentiel est appliqué CÔTÉ SERVEUR selon
// l'AccessProfile (R-ACC-02) : un engagement hors périmètre n'est jamais reçu par le front (non-rendu,
// pas de grisage — R-ENG-03 / SEC-REQ-08). La requête ne porte AUCUN paramètre « niveau d'accès » :
// le serveur ignorerait tout champ de ce type (non-divulgation, AB-06 / SEC-REQ-10).
//
// Source de vérité runtime (URLs) : /livrables/00-contexte/infrastructure-locale.md — pas d'URL en dur.

import type { ConfidentialityCode, DecisionStatusCode, EngagementTypeCode } from './planningLabels';

/** Item de calendrier tel qu'exposé au client — seulement des engagements que l'utilisateur peut voir. */
export interface EngagementCalendarItem {
  engagementId: string;
  /** « Mission » côté UI ; valeur déjà neutralisée (inerte) côté serveur. */
  title: string;
  type: EngagementTypeCode;
  start: string; // ISO 8601
  end: string; // ISO 8601
  decisionStatus: DecisionStatusCode;
  confidentiality: ConfidentialityCode;
  meetingCount: number;
  /**
   * MissionId canonique (MIS-NNNN) quand une mission est provisionnée pour cet engagement ET lisible par
   * le profil (projection cloisonnée côté serveur — R-ACC-02). La ligne ouvre alors l'espace mission
   * (US-021) par ce MissionId. Absent → la ligne route honnêtement vers l'espace engagement (US-012),
   * jamais un cul-de-sac (R2). Jamais renseigné pour une mission cloisonnée hors périmètre (non-divulgation).
   */
  missionId?: string;
}

/**
 * Résultat de lecture. `empty` est indistinguable d'une absence réelle (aucun compteur masqué).
 * `forbidden` = 403 neutre. `unavailable`/`error` pilotent l'état Erreur avec reprise.
 */
export type CalendarResult =
  | { kind: 'ok'; items: EngagementCalendarItem[] }
  | { kind: 'forbidden' }
  | { kind: 'unavailable' }
  | { kind: 'error'; status?: number };

export interface CalendarWindow {
  from: string; // ISO 8601
  to: string; // ISO 8601
}

/**
 * Filtres FilterBar (US-010, R-AUDIT-09) — type d'engagement + niveau de confidentialité. Ils RECHARGENT
 * la liste CÔTÉ SERVEUR (raffinage post-visibilité) : le serveur n'expose jamais un objet hors périmètre,
 * un filtre ne peut donc pas servir de contournement (R-ACC-06). Ensembles FERMÉS validés serveur.
 */
export interface CalendarFilters {
  type?: EngagementTypeCode;
  confidentiality?: ConfidentialityCode;
}

async function readResult(response: Response): Promise<CalendarResult> {
  if (response.status === 403) return { kind: 'forbidden' };
  if (response.status === 503) return { kind: 'unavailable' };
  if (!response.ok) return { kind: 'error', status: response.status };
  const items = (await response.json()) as EngagementCalendarItem[];
  return { kind: 'ok', items };
}

/** Contrat client BC-01 (calendrier + recherche). L'AppShell injecte une implémentation réelle (fetch). */
export interface CalendarApi {
  getCalendar(window: CalendarWindow, filters?: CalendarFilters, signal?: AbortSignal): Promise<CalendarResult>;
  search(term: string, signal?: AbortSignal): Promise<CalendarResult>;
}

export function createHttpCalendarApi(baseUrl = ''): CalendarApi {
  const url = (path: string) => `${baseUrl.replace(/\/$/, '')}${path}`;
  return {
    getCalendar: async ({ from, to }, filters, signal) => {
      const params = new URLSearchParams({ from, to });
      // US-010 : filtres serveur (raffinage post-visibilité). Absents → non transmis (aucune valeur vide).
      if (filters?.type) params.set('type', filters.type);
      if (filters?.confidentiality) params.set('confidentiality', filters.confidentiality);
      try {
        const res = await fetch(url(`/api/v1/calendar?${params.toString()}`), {
          method: 'GET',
          credentials: 'same-origin',
          headers: { Accept: 'application/json' },
          signal,
        });
        return await readResult(res);
      } catch {
        return { kind: 'error' };
      }
    },
    search: async (term, signal) => {
      // Le terme est le SEUL paramètre ; aucun « niveau d'accès » n'est transmis (R-ACC-02).
      const params = new URLSearchParams({ term });
      try {
        const res = await fetch(url(`/api/v1/calendar/search?${params.toString()}`), {
          method: 'GET',
          credentials: 'same-origin',
          headers: { Accept: 'application/json' },
          signal,
        });
        return await readResult(res);
      } catch {
        return { kind: 'error' };
      }
    },
  };
}
