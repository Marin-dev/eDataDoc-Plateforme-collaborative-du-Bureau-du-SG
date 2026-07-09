// Doubles de test BC-06 Knowledge Centre (F5). Ne prennent AUCUNE décision d'autorisation : le fake renvoie
// des résultats préprogrammés, exactement comme le vrai client renverrait ce que le serveur décide (le
// cloisonnement R-SRC-02 est déjà appliqué côté serveur — la vue ne contient que des entrées habilitées).
import type { ApiResult } from './knowledgeApi';
import type {
  DirectoryEntryView,
  DirectoryView,
  EditableMissionView,
  KnowledgeCentreApi,
  KnowledgeCentreEntryView,
  KnowledgeCentreView,
  ReuseConfirmationView,
  WallPostView,
  WallView,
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

// ── O4 — DataDoc Wall + Annuaires ────────────────────────────────────────────────────────────────

export const wallPosts: WallPostView[] = [
  {
    postId: 'WPO-DEMO-01',
    title: 'Nouvelle procédure de briefing',
    body: 'Le Bureau du SG met à jour le modèle de note de briefing.',
    category: 'Announcement',
    publishedBy: 'P07',
    publishedAt: '2026-07-06T09:00:00Z',
    confidentiality: 'PublicInternal',
    department: null,
    relatedMissionId: null,
  },
  {
    postId: 'WPO-DEMO-02',
    title: 'Rappel — échéances de contribution',
    body: 'Les contributions du trimestre sont attendues avant vendredi.',
    category: 'Reminder',
    publishedBy: 'P07',
    publishedAt: '2026-07-04T09:00:00Z',
    confidentiality: 'PublicInternal',
    department: null,
    relatedMissionId: null,
  },
];

export const populatedWall: WallView = { posts: wallPosts, isEmpty: false };
export const emptyWall: WallView = { posts: [], isEmpty: true };

export const sampleWallPost: WallPostView = {
  postId: 'WPO-NEW',
  title: 'Annonce publiée',
  body: 'Contenu de démonstration.',
  category: 'Announcement',
  publishedBy: 'P03',
  publishedAt: '2026-07-07T09:00:00Z',
  confidentiality: 'PublicInternal',
  department: null,
  relatedMissionId: null,
};

export const contactEntry: DirectoryEntryView = {
  entryId: 'DIR-C-01',
  kind: 'Contact',
  name: 'Marie Laurent',
  role: 'Cheffe de protocole',
  organization: 'Bureau du SG',
  email: 'm.laurent@example.org',
  phone: '+33 1 23 45 67 01',
  city: null,
  contactPhone: null,
  notes: null,
  country: 'France',
  confidentiality: 'PublicInternal',
  department: null,
  tags: ['protocole'],
};

export const hotelEntry: DirectoryEntryView = {
  entryId: 'DIR-H-01',
  kind: 'Hotel',
  name: 'Hôtel Concorde',
  role: null,
  organization: null,
  email: null,
  phone: null,
  city: 'Paris',
  contactPhone: '+33 1 40 00 00 00',
  notes: 'Tarif négocié 180€/nuit.',
  country: 'France',
  confidentiality: 'PublicInternal',
  department: null,
  tags: ['central'],
};

export const contactsView: DirectoryView = { kind: 'Contact', entries: [contactEntry], isEmpty: false };
export const hotelsView: DirectoryView = { kind: 'Hotel', entries: [hotelEntry], isEmpty: false };
export const emptyDirectory: DirectoryView = { kind: 'Contact', entries: [], isEmpty: true };

/** Fabrique un KnowledgeCentreApi fake ; surcharge partielle des méthodes pour piloter un scénario. */
export function makeKnowledgeCentreApi(over: Partial<KnowledgeCentreApi> = {}): KnowledgeCentreApi {
  return {
    browse: () => ok(populatedView),
    consult: () => ok(reportEntry),
    reuse: () => ok(sampleReuse),
    listEditableMissions: () => ok(editableMissions),
    listWallPosts: () => ok(populatedWall),
    publishWallPost: () => ok(sampleWallPost),
    listDirectory: (kind) => ok(kind === 'Hotel' ? hotelsView : contactsView),
    upsertDirectoryEntry: () => ok(contactEntry),
    // E5 : fabrique d'URL du contenu texte gardé (pure, aucune I/O) — même forme que le vrai client.
    entryContentUrl: (entryId) => `/api/v1/knowledge-centre/${encodeURIComponent(entryId)}/content`,
    ...over,
  };
}
