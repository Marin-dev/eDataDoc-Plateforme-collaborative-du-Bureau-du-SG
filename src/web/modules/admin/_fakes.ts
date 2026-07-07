// Doubles de test F6 (Administration). Ne prennent AUCUNE décision d'autorisation : le fake renvoie des
// résultats préprogrammés, exactement comme le vrai client renverrait ce que le serveur décide.
import type {
  AccessProfileView,
  AccessReferenceView,
  AdminApi,
  ApiResult,
  ConfidentialityEntitlementView,
  SignOffDepthView,
  SimulatedModeStatusView,
} from './adminApi';

const ok = <T>(value: T): Promise<ApiResult<T>> => Promise.resolve({ kind: 'ok', value });

export const sampleReference: AccessReferenceView = {
  roles: ['P01_SGL', 'P02_SGM', 'P03_DSG', 'P04_DEPT', 'P05_Support', 'P06_MissionHRFinance', 'P07_Admin'],
  departments: ['DeptA', 'DeptB', 'Finance', 'HR', 'Protocol'],
  levels: ['PublicInternal', 'Confidential', 'HighlyConfidential'],
};

export const sampleProfiles: AccessProfileView[] = [
  { profileId: 'P03', role: 'P03_DSG', allDepartments: true, departments: [] },
  { profileId: 'P04-FIN', role: 'P04_DEPT', allDepartments: false, departments: ['Finance'] },
  { profileId: 'P07', role: 'P07_Admin', allDepartments: true, departments: [] },
];

export const sampleEntitlements: ConfidentialityEntitlementView[] = [
  { role: 'P06_MissionHRFinance', department: 'Finance', level: 'HighlyConfidential' },
  { role: 'P06_MissionHRFinance', department: 'HR', level: 'HighlyConfidential' },
];

export const sampleDepths: SignOffDepthView[] = [
  { scopeKey: 'Speech', depth: 1, steps: ['P02'] },
  { scopeKey: 'BriefingNote', depth: 2, steps: ['P03', 'P02'] },
  { scopeKey: 'TalkingPoints', depth: 1, steps: ['P02'] },
];

export const allowedStatus: SimulatedModeStatusView = {
  allowed: true,
  message: 'Mode simulé autorisé (environnement non-production).',
  environmentUnavailable: false,
  environment: 'NonProduction',
};

export const blockedStatus: SimulatedModeStatusView = {
  allowed: false,
  message: 'Mode simulé interdit en production (SEC-REQ-02).',
  environmentUnavailable: false,
  environment: 'Production',
};

/** Fabrique un AdminApi fake ; surcharge partielle des méthodes pour piloter un scénario. */
export function makeAdminApi(over: Partial<AdminApi> = {}): AdminApi {
  return {
    listProfiles: () => ok<AccessProfileView[]>(sampleProfiles),
    upsertProfile: () => ok({ message: 'Profil enregistré avec exactement le périmètre accordé.' }),
    listConfidentiality: () => ok<ConfidentialityEntitlementView[]>(sampleEntitlements),
    grantConfidentiality: () => ok({ message: 'Habilitation enregistrée dans l’ACL applicative.' }),
    getReference: () => ok(sampleReference),
    getSignOffDepth: (scopeKey) => ok<SignOffDepthView>({ scopeKey, depth: 1, steps: ['P02'] }),
    configureSignOffDepth: (payload) =>
      ok<SignOffDepthView>({ scopeKey: payload.scopeKey, depth: 2, steps: ['P03', 'P02'] }),
    getSimulatedModeStatus: () => ok(allowedStatus),
    ...over,
  };
}
