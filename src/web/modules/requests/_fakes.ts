// Doubles de test BC-03 (non collecté par vitest : ne matche pas *.test.*). Fournit un RequestsApi
// complet dont chaque méthode a un défaut inerte, surchargeable par test. Aucune I/O réelle.
import type {
  ApiResult,
  ContributionPreviewView,
  ContributionReceiptView,
  ContributionReviewItemView,
  CreateInputRequestPayload,
  DashboardTaskView,
  RequestLineView,
  RequestsApi,
  SubmitContributionPayload,
} from './requestsApi';

export function makeRequestsApi(overrides: Partial<RequestsApi> = {}): RequestsApi {
  const ok = <T>(value: T): Promise<ApiResult<T>> => Promise.resolve({ kind: 'ok', value });
  return {
    listMyRequests: () => ok<RequestLineView[]>([]),
    getMyDraft: () => Promise.resolve({ kind: 'notfound' }),
    createRequest: (_: CreateInputRequestPayload) => ok({ requestId: 'REQ-TEST' }),
    saveInputRequestDraft: () => ok({ draftRef: 'REQ-DRAFT-TEST' }),
    submitContribution: (p: SubmitContributionPayload) =>
      ok<ContributionReceiptView>({
        contributionId: 'CON-TEST',
        draftId: p.draftId,
        requestId: 'REQ-TEST',
        submittedAtUtc: '2026-07-03T00:00:00Z',
        overdue: false,
      }),
    getContributionPreview: (contributionId: string) =>
      ok<ContributionPreviewView>({
        contributionId,
        departmentCode: 'DEPT-TEST',
        classification: 'PublicInternal',
        fullContent: '',
        attachments: [],
      }),
    attachmentContentUrl: (contributionId: string, attachmentIndex: number) =>
      `/api/v1/contributions/${contributionId}/attachments/${attachmentIndex}/content`,
    saveDraft: () => ok<null>(null),
    declareNoInputs: () => ok<null>(null),
    returnForRevision: () => ok<null>(null),
    cancelDraft: () => ok<null>(null),
    remind: () => ok<null>(null),
    listContributionsToReview: () => ok<ContributionReviewItemView[]>([]),
    validateContribution: () => ok<null>(null),
    getContributionPreview: (_m: string, contributionId: string) =>
      ok<ContributionPreviewView>({
        contributionId,
        departmentCode: 'DEPT-A',
        classification: 'PublicInternal',
        fullContent: '',
        attachments: [],
        sourceFileLink: null,
      }),
    track: () => ok<RequestLineView[]>([]),
    myTasks: () => ok<DashboardTaskView[]>([]),
    ...overrides,
  };
}
