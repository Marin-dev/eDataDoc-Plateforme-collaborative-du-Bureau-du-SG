// Doubles de test US-095 (non collecté par vitest : ne matche pas *.test.*). Fournit un ParticipationApi
// complet dont chaque méthode a un défaut inerte, surchargeable par test. Aucune I/O réelle.
import type {
  ParticipationApi,
  ParticipationRequestDetail,
  ParticipationRequestListItem,
} from './participationApi';
import type { ReadResult, WriteResult } from './engagementApi';

const okRead = <T>(value: T): Promise<ReadResult<T>> => Promise.resolve({ kind: 'ok', value });
const okWrite = <T>(value: T): Promise<WriteResult<T>> => Promise.resolve({ kind: 'ok', value });

export function fakeParticipationListItem(overrides: Partial<ParticipationRequestListItem> = {}): ParticipationRequestListItem {
  return {
    participationRequestId: 'PRQ-0001',
    subject: 'Participation du SG — Forum économique',
    targetReference: 'Forum économique régional',
    status: 'Pending',
    submittedAtUtc: '2026-07-08T09:00:00Z',
    requestingDepartment: null,
    decision: null,
    ...overrides,
  };
}

export function fakeParticipationDetail(overrides: Partial<ParticipationRequestDetail> = {}): ParticipationRequestDetail {
  return {
    participationRequestId: 'PRQ-0001',
    requestingDepartment: 'Finance',
    subject: 'Participation du SG — Forum économique',
    justification: 'La Direction Finance sollicite la participation du Secrétaire Général.',
    targetReference: 'Forum économique régional',
    relatedEngagementId: null,
    status: 'Pending',
    submittedAtUtc: '2026-07-08T09:00:00Z',
    decision: { status: 'Pending', decidedByProfileId: null, decidedAtUtc: null, comment: null },
    ...overrides,
  };
}

export function makeParticipationApi(overrides: Partial<ParticipationApi> = {}): ParticipationApi {
  return {
    listMine: () => okRead<ParticipationRequestListItem[]>([]),
    listIncoming: () => okRead<ParticipationRequestListItem[]>([]),
    get: () => okRead<ParticipationRequestDetail>(fakeParticipationDetail()),
    submit: () => okWrite({ participationRequestId: 'PRQ-TEST' }),
    decide: () => okWrite({ status: 'Approved' }),
    ...overrides,
  };
}
