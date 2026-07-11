// BC-03 · US-036 — Logique PURE de filtrage / tri / KPI du suivi des demandes.
//
// Séparée du composant pour être testable (preuve L3 logique) et réutilisable. IMPORTANT (sécurité) :
// ces filtres s'appliquent UNIQUEMENT à des lignes DÉJÀ autorisées et cloisonnées CÔTÉ SERVEUR
// (RequestTrackingReader) : une demande hors périmètre n'est jamais reçue par le front (R-ACC / R-INP-06).
// Le filtrage client est donc une commodité de vue, jamais une frontière de sécurité. « En retard »
// (Overdue) est un statut DÉRIVÉ SERVEUR, jamais recalculé ici (pas d'horloge client).

import type { RequestLineView } from './requestsApi';
import type { DerivedDraftStatusCode } from './requestsLabels';

/** Filtre d'échéance (US-036) — commodité de vue calculée à partir de l'échéance serveur SendBy + « maintenant ». */
export type DeadlineFilter = 'all' | 'overdue' | 'dueSoon' | 'later';

export interface TrackingFilters {
  /** Filtre par statut dérivé, ou 'all'. */
  status: DerivedDraftStatusCode | 'all';
  /** Filtre par code Department, ou 'all'. */
  department: string | 'all';
  /** US-036 : filtre par mission (id), ou 'all'. */
  mission: string | 'all';
  /** US-036 : filtre par échéance (retard / bientôt dû / plus tard). */
  deadline: DeadlineFilter;
  /** US-036 : recherche rapide (titre / livrable / Direction / mission). Insensible à la casse/accents. */
  query: string;
}

export const emptyTrackingFilters: TrackingFilters = {
  status: 'all',
  department: 'all',
  mission: 'all',
  deadline: 'all',
  query: '',
};

/** Fenêtre « bientôt dû » : échéance dans les 3 jours (non encore en retard). Commodité de vue, pas une règle métier. */
const DUE_SOON_MS = 3 * 24 * 60 * 60 * 1000;

/** Normalise pour une recherche insensible à la casse et aux accents (diacritiques U+0300–U+036F retirés). */
function normalize(text: string): string {
  return text.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();
}

/** Missions présentes dans le jeu de lignes (pour peupler le filtre Mission sans en inventer). */
export function missionsPresent(rows: readonly RequestLineView[]): string[] {
  return Array.from(new Set(rows.map((r) => r.missionId).filter((m): m is string => Boolean(m)))).sort(
    (a, b) => a.localeCompare(b, 'fr'),
  );
}

/** Compteurs KPI par statut dérivé (remplace le suivi Excel — US-036). */
export interface TrackingKpis {
  total: number;
  pending: number;
  submitted: number;
  overdue: number;
  noInputs: number;
  cancelled: number;
}

export function computeKpis(rows: readonly RequestLineView[]): TrackingKpis {
  const kpi: TrackingKpis = { total: rows.length, pending: 0, submitted: 0, overdue: 0, noInputs: 0, cancelled: 0 };
  for (const r of rows) {
    switch (r.status) {
      case 'Pending':
        kpi.pending += 1;
        break;
      case 'Submitted':
        kpi.submitted += 1;
        break;
      case 'Overdue':
        kpi.overdue += 1;
        break;
      case 'NoInputsIntended':
        kpi.noInputs += 1;
        break;
      case 'CancelledByDataDoc':
        kpi.cancelled += 1;
        break;
      default:
        break;
    }
  }
  return kpi;
}

/** Directions présentes dans le jeu de lignes (pour peupler le filtre Department sans en inventer). */
export function departmentsPresent(rows: readonly RequestLineView[]): string[] {
  return Array.from(new Set(rows.map((r) => r.departmentCode))).sort((a, b) => a.localeCompare(b, 'fr'));
}

/**
 * Applique filtres puis tri « retard d'abord, puis échéance croissante » (tri par défaut US-036).
 * Ne mute pas l'entrée. Le tri reproduit l'ordre serveur pour rester cohérent après filtrage client.
 */
export function applyTracking(
  rows: readonly RequestLineView[],
  filters: TrackingFilters,
  now: number = Date.now(),
): RequestLineView[] {
  const q = normalize(filters.query.trim());
  const filtered = rows.filter((r) => {
    if (filters.status !== 'all' && r.status !== filters.status) return false;
    if (filters.department !== 'all' && r.departmentCode !== filters.department) return false;
    if (filters.mission !== 'all' && (r.missionId ?? '') !== filters.mission) return false;
    if (!matchesDeadline(r, filters.deadline, now)) return false;
    if (q.length > 0) {
      const haystack = normalize([r.title, r.deliverable, r.departmentCode, r.missionId ?? ''].join(' '));
      if (!haystack.includes(q)) return false;
    }
    return true;
  });

  return filtered.slice().sort((a, b) => {
    const aOverdue = a.status === 'Overdue' ? 1 : 0;
    const bOverdue = b.status === 'Overdue' ? 1 : 0;
    if (aOverdue !== bOverdue) return bOverdue - aOverdue; // Overdue en tête
    return new Date(a.sendBy).getTime() - new Date(b.sendBy).getTime(); // puis échéance croissante
  });
}

/** Applique le filtre d'échéance à une ligne. « Overdue » vient du serveur (statut dérivé), jamais recalculé. */
function matchesDeadline(row: RequestLineView, filter: DeadlineFilter, now: number): boolean {
  if (filter === 'all') return true;
  const overdue = row.status === 'Overdue';
  if (filter === 'overdue') return overdue;
  // Les lignes déjà terminées (Submitted / NoInputs / Cancelled) ne sont ni « bientôt dû » ni « plus tard ».
  const pendingLike = row.status === 'Pending' || row.status === 'Overdue';
  if (!pendingLike) return false;
  if (overdue) return false; // en retard traité par 'overdue' uniquement
  const delta = new Date(row.sendBy).getTime() - now;
  if (filter === 'dueSoon') return delta >= 0 && delta <= DUE_SOON_MS;
  if (filter === 'later') return delta > DUE_SOON_MS;
  return true;
}
