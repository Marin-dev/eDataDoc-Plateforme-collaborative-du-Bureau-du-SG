// Doubles de test BC-01 (non collecté par vitest : ne matche pas *.test.*). Fournit un EngagementApi
// complet dont chaque méthode a un défaut inerte, surchargeable par test. Aucune I/O réelle.
import type {
  EngagementApi,
  EngagementDetail,
  EngagementListItem,
  ReadResult,
  WriteResult,
} from './engagementApi';

const okRead = <T>(value: T): Promise<ReadResult<T>> => Promise.resolve({ kind: 'ok', value });
const okWrite = <T>(value: T): Promise<WriteResult<T>> => Promise.resolve({ kind: 'ok', value });

/** Détail d'engagement de démonstration (Pending, sans réunion) — surchargé au besoin par test. */
export function fakeEngagementDetail(overrides: Partial<EngagementDetail> = {}): EngagementDetail {
  return {
    engagementId: 'ENG-0001',
    title: 'Sommet économique régional',
    type: 'HighLevelEvent',
    country: 'France',
    location: 'Paris',
    start: '2026-08-01T09:00:00Z',
    end: '2026-08-03T18:00:00Z',
    confidentiality: 'PublicInternal',
    decision: { status: 'Pending', decidedByProfileId: null, decidedAtUtc: null, rationale: null },
    meetings: [],
    ...overrides,
  };
}

export function makeEngagementApi(overrides: Partial<EngagementApi> = {}): EngagementApi {
  return {
    list: () => okRead<EngagementListItem[]>([]),
    get: () => okRead<EngagementDetail>(fakeEngagementDetail()),
    register: () => okWrite({ engagementId: 'ENG-TEST' }),
    decide: () => okWrite({ status: 'Approved' }),
    addMeeting: () => okWrite({ meetingId: 'MTG-TEST' }),
    updateMeeting: () => okWrite({ meetingId: 'MTG-TEST' }),
    removeMeeting: () => okWrite({}),
    ...overrides,
  };
}
