import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { createElement } from 'react';
import { ConsolidationAssembly } from './ConsolidationAssembly';
import { UploadFinalDocument } from './UploadFinalDocument';
import type {
  ApiResult,
  ContributionOptionView,
  DocumentsApi,
  FinalDocumentReceiptView,
  FinalDocumentVersionView,
} from './documentsApi';

// Preuve L3/UI exécutée (niveau A) : les DEUX écrans F2 RENDENT réellement (SSR, react-dom/server) contre un
// double FIDÈLE du contrat DocumentsApi (mêmes types que le back testé). Depuis la refonte UI (ADR-024), ces
// écrans sont reconstruits en Tailwind + DaisyUI (thème « edatadoc ») et n'importent PLUS Fluent : le rendu
// SSR se fait donc sans FluentProvider. Depuis la Tranche F2 (ADR-016), le host sert la surface HTTP BC-04
// (/api/v1/final-documents/*, /contributions/selectable) : le chemin de données EXACT de ces écrans est prouvé
// end-to-end LIVE contre le back réel — voir e2e/production-signoff.e2e.ts (niveau B). Ce test prouve le
// montage/rendu des composants et des libellés FR clés + terme EN, sans nouvelle dépendance.

function ok<T>(value: T): ApiResult<T> {
  return { kind: 'ok', value };
}

/** Double en mémoire du contrat BC-04 — aucune décision d'accès côté client (tout serait serveur). */
function fakeApi(overrides: Partial<DocumentsApi> = {}): DocumentsApi {
  const receipt: FinalDocumentReceiptView = {
    finalDocId: 'FD-1',
    versionId: 'V-1',
    ordinal: 1,
    type: 'BriefingNote',
    grouping: 'ByType',
    origin: 'Assembled',
    isCurrentSourceOfTruth: true,
    classification: 'Confidential',
  };
  const version: FinalDocumentVersionView = {
    ...receipt,
    missionId: 'M-1',
    isFrozen: false,
    isSigned: false,
    badge: 'PendingApproval',
    sourceContributionCount: 0,
  };
  const contributions: ContributionOptionView[] = [
    { contributionId: 'C-1', departmentCode: 'DIR-A', deliverableType: 'BriefingNote', deliverableLabel: 'Note A', classification: 'Confidential' },
  ];
  return {
    listSelectableContributions: async () => ok(contributions),
    assemble: async () => ok(receipt),
    upload: async () => ok({ ...receipt, origin: 'Uploaded' }),
    markSourceOfTruth: async () => ok(receipt),
    submitForSignOff: async () => ok(version),
    getCurrent: async () => ok(version),
    openVersion: async () => ok(version),
    listCurrentForMission: async () => ok([version]),
    getStructuredPreview: async () =>
      ok({ finalDocId: version.finalDocId, versionId: version.versionId, ordinal: version.ordinal, isSourceOfTruth: false, sections: [], sources: [], confidentialityCode: 'Confidential' }),
    documentContentUrl: (missionId, finalDocId, versionId) =>
      `/api/v1/missions/${missionId}/final-documents/${finalDocId}/versions/${versionId}/content`,
    ...overrides,
  };
}

function render(node: React.ReactElement): string {
  return renderToStaticMarkup(node);
}

describe('ConsolidationAssembly — rendu SSR (US-041)', () => {
  it('monte l’écran avec les sélecteurs Type et Regroupement (choix du regroupement)', () => {
    const html = render(createElement(ConsolidationAssembly, { api: fakeApi(), missionId: 'M-1' }));
    expect(html).toContain('Consolidation');
    expect(html).toContain('Regroupement');
    expect(html).toContain('Document Type');
  });

  it('rend la section d’upload montée dans l’écran (US-042 assemblée, pas isolée)', () => {
    const html = render(createElement(ConsolidationAssembly, { api: fakeApi(), missionId: 'M-1' }));
    expect(html).toContain('Importer un document final');
  });
});

describe('UploadFinalDocument — rendu SSR (US-042)', () => {
  it('monte l’écran d’upload avec l’input fichier et la déclaration de confidentialité', () => {
    const html = render(
      createElement(UploadFinalDocument, { api: fakeApi(), missionId: 'M-1', documentType: 'BriefingNote', grouping: 'ByType' }),
    );
    expect(html).toContain('type="file"');
    expect(html).toContain('.docx,.doc,.pdf');
    expect(html).toContain('Confidentialité déclarée');
  });

  it('US-042 (R-AUDIT-09) : la taille max est annoncée EN AMONT (avant tout dépassement)', () => {
    const html = render(
      createElement(UploadFinalDocument, { api: fakeApi(), missionId: 'M-1', documentType: 'BriefingNote', grouping: 'ByType' }),
    );
    // Formats ET plafond visibles au repos (idle), pas seulement dans le message d'erreur.
    expect(html).toContain('Taille maximale : 50 Mo');
    expect(html).toContain('Formats acceptés : .docx,.doc,.pdf');
  });
});
