// Doubles de test BC-02 (non collecté par vitest : ne matche pas *.test.*). Fournit un MissionApi
// complet dont chaque méthode a un défaut inerte, surchargeable par test. Aucune I/O réelle : le
// client n'autorise rien (toute garde est serveur) — ces doubles ne servent qu'au rendu SSR.
import type {
  ApiResult,
  FinalDocumentPreview,
  LogisticsItemView,
  MissionApi,
  MissionWorkspaceView,
  ReadyMissionView,
} from './missionApi';

export function makeMissionApi(overrides: Partial<MissionApi> = {}): MissionApi {
  const ok = <T>(value: T): Promise<ApiResult<T>> => Promise.resolve({ kind: 'ok', value });
  return {
    provision: () => ok({ missionId: 'M-TEST', status: 'Provisioned', reportRef: 'R-TEST' }),
    transition: () => ok({ status: 'InPreparation' }),
    getWorkspace: () =>
      ok<MissionWorkspaceView>({
        missionId: 'M-TEST',
        engagementId: 'ENG-TEST',
        status: 'InPreparation',
        confidentiality: 'PublicInternal',
        meetingCount: 0,
        inputRequestCount: 0,
        hasPackage: false,
        reportState: 'Created',
        isEmpty: true,
        logistics: [],
      }),
    attachLogistics: () =>
      ok<LogisticsItemView>({
        logisticsItemId: 'L-TEST',
        type: 'Receipt',
        domain: 'General',
        label: 'Justificatif',
        classification: 'PublicInternal',
      }),
    listReadyMissions: () => ok<ReadyMissionView[]>([]),
    openFinalDocument: () =>
      ok<FinalDocumentPreview>({
        finalDocId: 'FD-TEST',
        title: 'Package',
        inAppPreviewUri: '/preview/FD-TEST',
        isCurrentSourceOfTruth: true,
      }),
    revalidateAccess: () => ok({}),
    ...overrides,
  };
}
