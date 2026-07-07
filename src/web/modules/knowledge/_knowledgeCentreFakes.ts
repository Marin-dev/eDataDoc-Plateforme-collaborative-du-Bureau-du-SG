// Doubles de test BC-06 Knowledge Centre (F5). Ne prennent AUCUNE décision d'autorisation : le fake renvoie
// des résultats préprogrammés, exactement comme le vrai client renverrait ce que le serveur décide (le
// cloisonnement R-SRC-02 est déjà appliqué côté serveur — la vue ne contient que des entrées habilitées).
import type { ApiResult } from './knowledgeApi';
import type {
  EditableMissionView,
  KnowledgeCentreApi,
  KnowledgeCentreEntryView,
  KnowledgeCentreView,
  ReuseConfirmationView,
} from './knowledgeCentreApi';

const ok = <T>(value: T): Promise<ApiResult<T>> => Promise.resolve({ kind: 'ok', value });

export const reportEntry: KnowledgeCentreEntryView = {
  entryId: 'KCE-DEMO-RPT',
  category: 'MissionReport',
  title: 'Mission Report — Sommet économique régional',
  confidentiality: 'PublicInternal',
  department: null,
  reuseCount: 0,
};

export const templateEntry: KnowledgeCentreEntryView = {
  entryId: 'KCE-DEMO-TPL',
  category: 'Template',
  title: 'Modèle — Note de briefing (2 pages)',
  confidentiality: 'PublicInternal',
  department: null,
  reuseCount: 3,
};

export const confidentialEntry: KnowledgeCentreEntryView = {
  entryId: 'KCE-DEMO-HR',
  category: 'KeyCorporateDocument',
  title: 'Cadre RH — grille de fonctions',
  confidentiality: 'Confidential',
  department: 'HR',
  reuseCount: 0,
};

export const populatedView: KnowledgeCentreView = {
  totalVisible: 3,
  isEmpty: false,
  categories: [
    { category: 'MissionReport', entries: [reportEntry] },
    { category: 'Template', entries: [templateEntry] },
    { category: 'KeyCorporateDocument', entries: [confidentialEntry] },
  ],
};

export const emptyView: KnowledgeCentreView = {
  totalVisible: 0,
  isEmpty: true,
  categories: [],
};

export const sampleReuse: ReuseConfirmationView = {
  entryId: 'KCE-DEMO-RPT',
  targetMissionId: 'MIS-DEMO-01',
  newReuseCount: 1,
};

export const editableMissions: EditableMissionView[] = [
  { missionId: 'MIS-DEMO-01', label: 'MIS-DEMO-01' },
  { missionId: 'MIS-DEMO-02', label: 'MIS-DEMO-02' },
];

/** Fabrique un KnowledgeCentreApi fake ; surcharge partielle des méthodes pour piloter un scénario. */
export function makeKnowledgeCentreApi(over: Partial<KnowledgeCentreApi> = {}): KnowledgeCentreApi {
  return {
    browse: () => ok(populatedView),
    consult: () => ok(reportEntry),
    reuse: () => ok(sampleReuse),
    listEditableMissions: () => ok(editableMissions),
    ...over,
  };
}
