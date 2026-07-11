// US-036 — Preuve L3 (logique) : filtres, tri « retard d'abord », et KPI du suivi des demandes.
import { describe, expect, it } from 'vitest';
import type { RequestLineView } from './requestsApi';
import { applyTracking, computeKpis, departmentsPresent, emptyTrackingFilters, missionsPresent } from './trackingView';

function row(over: Partial<RequestLineView>): RequestLineView {
  return {
    requestId: 'REQ-1',
    draftId: 'DRF-1',
    title: 'Demande',
    deliverable: 'Note',
    departmentCode: 'Finance',
    status: 'Pending',
    sendBy: '2026-08-01T00:00:00Z',
    classification: 'PublicInternal',
    ...over,
  };
}

const sample: RequestLineView[] = [
  row({ draftId: 'A', status: 'Pending', departmentCode: 'Finance', sendBy: '2026-08-10T00:00:00Z' }),
  row({ draftId: 'B', status: 'Overdue', departmentCode: 'HR', sendBy: '2026-07-01T00:00:00Z' }),
  row({ draftId: 'C', status: 'Submitted', departmentCode: 'Finance', sendBy: '2026-08-05T00:00:00Z' }),
  row({ draftId: 'D', status: 'NoInputsIntended', departmentCode: 'DeptB', sendBy: '2026-09-01T00:00:00Z' }),
];

describe('US-036 · trackingView', () => {
  it('trie « en retard » d’abord, puis par échéance croissante', () => {
    const ordered = applyTracking(sample, emptyTrackingFilters).map((r) => r.draftId);
    expect(ordered[0]).toBe('B'); // Overdue en tête
    // Les suivants triés par échéance croissante : C (08-05) avant A (08-10) avant D (09-01).
    expect(ordered.slice(1)).toEqual(['C', 'A', 'D']);
  });

  it('filtre par statut', () => {
    const result = applyTracking(sample, { ...emptyTrackingFilters, status: 'Submitted' });
    expect(result.map((r) => r.draftId)).toEqual(['C']);
  });

  it('filtre par Direction', () => {
    const result = applyTracking(sample, { ...emptyTrackingFilters, department: 'Finance' });
    expect(result.map((r) => r.draftId).sort()).toEqual(['A', 'C']);
  });

  it('combine les filtres statut + Direction', () => {
    const result = applyTracking(sample, { ...emptyTrackingFilters, status: 'Pending', department: 'Finance' });
    expect(result.map((r) => r.draftId)).toEqual(['A']);
  });

  it('filtre par mission', () => {
    const rows = [
      row({ draftId: 'A', missionId: 'MIS-001' }),
      row({ draftId: 'B', missionId: 'MIS-002', status: 'Overdue' }),
    ];
    const result = applyTracking(rows, { ...emptyTrackingFilters, mission: 'MIS-002' });
    expect(result.map((r) => r.draftId)).toEqual(['B']);
  });

  it('recherche rapide (titre / Direction / mission), insensible aux accents', () => {
    const rows = [
      row({ draftId: 'A', title: 'Synthèse budgétaire', departmentCode: 'Finance' }),
      row({ draftId: 'B', title: 'Note RH', departmentCode: 'HR', status: 'Overdue' }),
    ];
    // « budgetaire » (sans accent) doit matcher « budgétaire ».
    expect(applyTracking(rows, { ...emptyTrackingFilters, query: 'budgetaire' }).map((r) => r.draftId)).toEqual(['A']);
  });

  it('filtre par échéance : en retard vs bientôt dû vs plus tard', () => {
    const now = new Date('2026-07-06T00:00:00Z').getTime();
    const rows = [
      row({ draftId: 'LATE', status: 'Overdue', sendBy: '2026-07-01T00:00:00Z' }),
      row({ draftId: 'SOON', status: 'Pending', sendBy: '2026-07-07T00:00:00Z' }), // dans 1 j
      row({ draftId: 'FAR', status: 'Pending', sendBy: '2026-08-01T00:00:00Z' }), // > 3 j
    ];
    expect(applyTracking(rows, { ...emptyTrackingFilters, deadline: 'overdue' }, now).map((r) => r.draftId)).toEqual(['LATE']);
    expect(applyTracking(rows, { ...emptyTrackingFilters, deadline: 'dueSoon' }, now).map((r) => r.draftId)).toEqual(['SOON']);
    expect(applyTracking(rows, { ...emptyTrackingFilters, deadline: 'later' }, now).map((r) => r.draftId)).toEqual(['FAR']);
  });

  it('liste les missions présentes (sans en inventer)', () => {
    const rows = [row({ missionId: 'MIS-002' }), row({ missionId: 'MIS-001' }), row({ missionId: undefined })];
    expect(missionsPresent(rows)).toEqual(['MIS-001', 'MIS-002']);
  });

  it('calcule les KPI par statut dérivé', () => {
    const kpi = computeKpis(sample);
    expect(kpi).toEqual({ total: 4, pending: 1, submitted: 1, overdue: 1, noInputs: 1, cancelled: 0 });
  });

  it('liste les Directions présentes (sans en inventer)', () => {
    expect(departmentsPresent(sample)).toEqual(['DeptB', 'Finance', 'HR']);
  });

  it('ne mute pas le tableau source', () => {
    const before = sample.map((r) => r.draftId);
    applyTracking(sample, { ...emptyTrackingFilters, status: 'Overdue' });
    expect(sample.map((r) => r.draftId)).toEqual(before);
  });
});
