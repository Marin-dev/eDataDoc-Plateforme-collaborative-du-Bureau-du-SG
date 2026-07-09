// US-021 / US-022 — Preuve L3/UI (rendu SSR, react-dom/server) de l'« Espace mission » et de son
// onglet « Logistique ». Écran PILOTE refonte UI (ADR-024) : plus aucun @fluentui à l'exécution —
// le rendu SSR ne dépend donc plus de FluentProvider.
//  - US-021 : le MONTAGE de l'espace mission est prouvé (état Chargement / skeleton).
//  - US-022 : l'onglet Logistique rend de façon synchrone (items fournis en props, filtrés serveur) —
//    on prouve le rendu nominal des matériaux, le cloisonnement par domaine (RH → C3) doublé d'un
//    libellé (R3/R5), le formulaire de rattachement, et l'état Vide guidant.
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { MissionWorkspaceScreen, MissionDocumentsTable } from './MissionWorkspace';
import { MissionLogisticsTab } from './MissionLogisticsTab';
import type { LogisticsItemView } from './missionApi';
import type { DocumentsApi, FinalDocumentVersionView } from '../documents/documentsApi';
import { makeMissionApi } from './_fakes';

function render(node: React.ReactNode): string {
  // React échappe l'apostrophe en &#x27; : on la re-décode pour asserter sur le texte lisible.
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

// Double documents inerte (aucune I/O) : l'onglet Documents n'est monté qu'à l'état « prêt » ; l'état
// Chargement testé ici n'y touche pas. Fournit néanmoins l'API requise par le contrat de props.
const documentsApiStub: DocumentsApi = {
  listSelectableContributions: () => Promise.resolve({ kind: 'ok', value: [] }),
  assemble: () => Promise.resolve({ kind: 'ok', value: {} as never }),
  upload: () => Promise.resolve({ kind: 'ok', value: {} as never }),
  markSourceOfTruth: () => Promise.resolve({ kind: 'ok', value: {} as never }),
  submitForSignOff: () => Promise.resolve({ kind: 'ok', value: {} as never }),
  getCurrent: () => Promise.resolve({ kind: 'notfound' }),
  openVersion: () => Promise.resolve({ kind: 'notfound' }),
  listCurrentForMission: () => Promise.resolve({ kind: 'ok', value: [] }),
  getStructuredPreview: () => Promise.resolve({ kind: 'notfound' }),
  documentContentUrl: (missionId, finalDocId, versionId) =>
    `/api/v1/missions/${missionId}/final-documents/${finalDocId}/versions/${versionId}/content`,
};

const items: LogisticsItemView[] = [
  { logisticsItemId: 'L-1', type: 'Travel', domain: 'General', label: 'Vol aller Paris', classification: 'PublicInternal' },
  { logisticsItemId: 'L-2', type: 'Receipt', domain: 'HR', label: 'Justificatif RH', classification: 'HighlyConfidential', attachedFileName: 'note-rh.pdf' },
];

describe('US-021 · Espace mission (SSR, pilote Tailwind/DaisyUI)', () => {
  it('monte l’espace mission (état Chargement / skeleton)', () => {
    const html = render(<MissionWorkspaceScreen api={makeMissionApi()} documentsApi={documentsApiStub} missionId="M-1" />);
    expect(html).toContain("Chargement de l'espace de mission");
  });
});

describe('US-022 · Onglet Logistique (SSR)', () => {
  it('rend les matériaux visibles avec cloisonnement par domaine (RH → C3) doublé d’un libellé (R5)', () => {
    const html = render(<MissionLogisticsTab api={makeMissionApi()} missionId="M-1" items={items} />);
    expect(html).toContain('Logistique');
    expect(html).toContain('Vol aller Paris');
    expect(html).toContain('Justificatif RH');
    expect(html).toContain('RH'); // domaine cloisonné
    expect(html).toContain('Fortement confidentiel'); // classification C3 élevée par domaine
    expect(html).toContain('Rattacher'); // formulaire d'ajout monté
  });

  it('rend l’état Vide guidant quand aucun matériau n’est visible (R2)', () => {
    const html = render(<MissionLogisticsTab api={makeMissionApi()} missionId="M-1" items={[]} />);
    expect(html).toContain('Aucun élément de logistique');
  });
});

describe('US-043 (R-AUDIT-07) · Badge Source of Truth STATE-AWARE dans l’espace mission', () => {
  const baseDoc = (over: Partial<FinalDocumentVersionView>): FinalDocumentVersionView => ({
    finalDocId: 'FD-1',
    versionId: 'V-1',
    ordinal: 2,
    missionId: 'M-1',
    type: 'BriefingNote',
    grouping: 'ByType',
    origin: 'Assembled',
    classification: 'Confidential',
    isCurrentSourceOfTruth: true,
    isFrozen: false,
    isSigned: false,
    badge: 'SourceOfTruth',
    sourceContributionCount: 3,
    ...over,
  });

  it('une version courante NON signée affiche « En attente d’approbation », JAMAIS « Version faisant foi »', () => {
    // Cas piégé de l'audit : courante mais non signée → badge serveur = PendingApproval.
    const html = render(<MissionDocumentsTable docs={[baseDoc({ isSigned: false, badge: 'PendingApproval' })]} />);
    expect(html).toContain('En attente d’approbation');
    expect(html).not.toContain('Version faisant foi');
  });

  it('une version signée faisant foi affiche « Version faisant foi »', () => {
    const html = render(<MissionDocumentsTable docs={[baseDoc({ isSigned: true, badge: 'SourceOfTruth' })]} />);
    expect(html).toContain('Version faisant foi');
    expect(html).not.toContain('En attente d’approbation');
  });
});
