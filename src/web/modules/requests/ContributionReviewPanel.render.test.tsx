import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { createElement } from 'react';
import { ContributionReviewPanel } from './ContributionReviewPanel';
import { ConsolidationAssembly } from '../documents/ConsolidationAssembly';
import { makeRequestsApi } from './_fakes';
import type { DocumentsApi } from '../documents/documentsApi';

// Preuve L3/UI exécutée (niveau A, SSR) : la PORTE DE RÉVISION #1 (US-039) se MONTE réellement sur l'écran de
// consolidation quand un client BC-03 est injecté (P03), et reste ABSENTE sinon (rétro-compat / R5). Le flux
// interactif complet (valider → sélectionnable, renvoyer avec motif → non assemblable, motif requis, cas
// négatifs P04/P05) est prouvé LIVE contre le vrai back par e2e/revision-porte1-us039.e2e.ts (niveau B / L3).

function render(node: React.ReactElement): string {
  return renderToStaticMarkup(node);
}

function fakeDocumentsApi(): DocumentsApi {
  const notfound = async () => ({ kind: 'notfound' } as const);
  return {
    listSelectableContributions: async () => ({ kind: 'ok', value: [] }),
    assemble: notfound,
    upload: notfound,
    markSourceOfTruth: notfound,
    submitForSignOff: notfound,
    getCurrent: notfound,
    openVersion: notfound,
    listCurrentForMission: async () => ({ kind: 'ok', value: [] }),
    getStructuredPreview: notfound,
  } as unknown as DocumentsApi;
}

describe('ContributionReviewPanel — porte de révision #1 (US-039)', () => {
  it('se monte avec l’intitulé de révision et le squelette de chargement', () => {
    const html = render(createElement(ContributionReviewPanel, { api: makeRequestsApi(), missionId: 'MIS-1' }));
    expect(html).toContain('Révision des contributions');
    expect(html).toContain('Review received inputs');
    // État initial = chargement (l'effet de fetch ne s'exécute pas en SSR) : squelette accessible rendu.
    expect(html).toContain('Chargement des contributions à réviser');
  });

  it('est RENDUE dans l’écran de consolidation quand le client BC-03 est injecté (DataDoc)', () => {
    const html = render(
      createElement(ConsolidationAssembly, {
        api: fakeDocumentsApi(),
        missionId: 'MIS-1',
        requestsApi: makeRequestsApi(),
      }),
    );
    expect(html).toContain('Révision des contributions');
  });

  it('est ABSENTE de l’écran de consolidation quand aucun client BC-03 n’est injecté (R5 / rétro-compat)', () => {
    const html = render(createElement(ConsolidationAssembly, { api: fakeDocumentsApi(), missionId: 'MIS-1' }));
    expect(html).not.toContain('Révision des contributions');
  });
});
