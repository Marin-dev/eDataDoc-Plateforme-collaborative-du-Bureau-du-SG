// Doubles de test BC-06 (F4). Ne prennent AUCUNE décision d'autorisation : le fake ne fait que renvoyer des
// résultats préprogrammés, exactement comme le vrai client renverrait ce que le serveur décide.
import type {
  ApiResult,
  ArchivedMissionView,
  DecisionRecordView,
  KnowledgeApi,
  MissionReportView,
} from './knowledgeApi';

const ok = <T>(value: T): Promise<ApiResult<T>> => Promise.resolve({ kind: 'ok', value });

export const emptyReport: MissionReportView = {
  reportId: 'REP-0001',
  missionId: 'MIS-DEMO-01',
  lifecycle: 'Created',
  publicationStatus: 'Unpublished',
  confidentiality: 'PublicInternal',
  isEmpty: true,
  peopleCount: 0,
};

export const enrichedReport: MissionReportView = {
  ...emptyReport,
  lifecycle: 'Enriched',
  isEmpty: false,
  eventTitle: 'Sommet économique régional',
  country: 'France',
  location: 'Paris',
  peopleCount: 2,
};

export const sampleDecision: DecisionRecordView = {
  decisionRecordId: 'DEC-0001',
  missionId: 'MIS-DEMO-01',
  type: 'Decision',
  description: 'Valider la position sur la coopération économique régionale.',
  owner: 'Direction des Finances',
  dueDate: '2026-08-15T00:00:00Z',
  capturedBy: 'P03',
  capturedAt: '2026-07-03T09:00:00Z',
};

export const sampleArchive: ArchivedMissionView = {
  archiveId: 'ARC-0001',
  missionId: 'MIS-DEMO-01',
  confidentiality: 'PublicInternal',
  finalDocumentCount: 0,
  archivedBy: 'P03',
  archivedAt: '2026-07-03T10:00:00Z',
  calendarLinkRedirected: true,
  retentionYears: 10,
};

/** Fabrique un KnowledgeApi fake ; surcharge partielle des méthodes pour piloter un scénario. */
export function makeKnowledgeApi(over: Partial<KnowledgeApi> = {}): KnowledgeApi {
  return {
    listDecisions: () => ok<DecisionRecordView[]>([]),
    captureDecision: (_missionId, _payload) => ok(sampleDecision),
    getReport: () => ok(emptyReport),
    enrichReport: () => ok(enrichedReport),
    publishReport: () => ok({ ...enrichedReport, publicationStatus: 'Published', publishedBy: 'P07', publishedAt: '2026-07-03T11:00:00Z' }),
    unpublishReport: () => ok(enrichedReport),
    getArchiveStatus: () => ok({ archived: false }),
    archiveMission: () => ok(sampleArchive),
    ...over,
  };
}
