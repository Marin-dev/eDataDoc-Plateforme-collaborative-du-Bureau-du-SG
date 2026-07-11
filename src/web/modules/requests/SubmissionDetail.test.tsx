import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { createElement } from 'react';
import { SubmissionDetail } from './SubmissionDetail';
import { resolveRoute } from '../../src/app/routes';
import { activeNavPath } from '../../src/app/AppShell';
import { isRouteAllowed } from '../../src/app/routeAccess';
import { makeRequestsApi } from './_fakes';

// Régression du REBOND ACCUEIL (onglet Demandes → « Ouvrir ») : l'ancienne cible `/request-centre/:id` (Draft
// Zone P04) faisait rebondir le DataDoc pilote (P03/P05) à l'accueil via la garde de route. Le détail vit
// désormais sur la route profonde `/missions/:id/demandes/:draftId`, résolue ET autorisée aux pilotes.
// Le flux complet (fetch → en-tête + lien fichier) est prouvé LIVE contre le vrai back par e2e.

function render(node: React.ReactElement): string {
  return renderToStaticMarkup(node);
}

describe('SubmissionDetail — détail d’une soumission (contexte mission)', () => {
  it('se monte avec l’intitulé et le squelette de chargement (état initial SSR)', () => {
    const html = render(
      createElement(SubmissionDetail, {
        api: makeRequestsApi(),
        missionId: 'MIS-0001',
        draftId: 'DRAFT-9',
        canReadContribution: true,
      }),
    );
    expect(html).toContain('Détail de la soumission');
    expect(html).toContain('Chargement du détail de la soumission');
  });
});

describe('Routage du détail de soumission — plus de rebond accueil', () => {
  it('résout `/missions/:id/demandes/:draftId` vers le détail de la soumission', () => {
    expect(resolveRoute('/missions/MIS-0001/demandes/DRAFT-9').title).toBe('Détail de la soumission');
  });

  it('préserve l’ordre : « nouvelle » reste la création de demande (jamais capté comme :draftId)', () => {
    expect(resolveRoute('/missions/MIS-0001/demandes/nouvelle').title).toBe('Créer une demande d’inputs');
  });

  it('est AUTORISÉ (pas de rebond) pour les profils pilotes DataDoc P03/P05', () => {
    const navKey = activeNavPath('/missions/MIS-0001/demandes/DRAFT-9');
    expect(isRouteAllowed('P03', navKey)).toBe(true);
    expect(isRouteAllowed('P05', navKey)).toBe(true);
  });
});
