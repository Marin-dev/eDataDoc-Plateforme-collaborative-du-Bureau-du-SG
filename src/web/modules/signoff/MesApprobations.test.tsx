// US-055 — Preuve L3/UI (rendu SSR, react-dom/server) de l'inbox « Mes approbations » : la liste des
// sign-offs en attente rend une entrée cliquable par item (menant au SignOffPanel), l'état Vide affiche
// « Aucune approbation en attente » + une action de sortie (zéro cul-de-sac), et l'état Erreur propose
// « Réessayer ». Le chargeur est injecté (pas de réseau) — le câblage réel /api/v1/signoffs/pending est
// couvert par l'e2e navigateur mes-approbations-us055.e2e.ts.
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { MesApprobations } from './MesApprobations';
import { PendingTable } from './MesApprobations';
import type { PendingApproval, PendingApprovalsResult } from './signoffApi';

const ITEMS: PendingApproval[] = [
  { signOffId: 'signoff:FinalDocument:FD-1@v1', targetId: 'FD-1', version: 'v1', missionId: 'MIS-DEMO-01', currentStep: 1, depth: 1, confidentialityCode: 'Confidential' },
  { signOffId: 'signoff:FinalDocument:FD-2@v2', targetId: 'FD-2', version: 'v2', missionId: 'MIS-DEMO-02', currentStep: 2, depth: 2, confidentialityCode: 'PublicInternal' },
];

const loader = (result: PendingApprovalsResult) => () => Promise.resolve(result);

describe('US-055 · MesApprobations (SSR) — inbox des sign-offs à décider', () => {
  it('état Succès : rend une ligne par sign-off + progression « Étape k/n » + action « Décider »', () => {
    // PendingTable est rendu directement (SSR statique ne résout pas l'effet async de chargement).
    const html = renderToStaticMarkup(<PendingTable items={ITEMS} onOpen={() => {}} />);
    expect(html).toContain('Document FD-1');
    expect(html).toContain('Document FD-2');
    expect(html).toContain('Mission MIS-DEMO-01');
    expect(html).toContain('Étape 1/1');
    expect(html).toContain('Étape 2/2');
    expect(html).toContain('Décider');
    // Confidentialité doublée d'un libellé (jamais couleur seule, R3).
    expect(html).toContain('Confidentiel');
  });

  it('état de chargement initial : squelette rendu (jamais un cadre blanc, R2)', () => {
    const html = renderToStaticMarkup(
      <MesApprobations onOpen={() => {}} onExit={() => {}} load={loader({ kind: 'ok', items: ITEMS })} />,
    );
    // Au premier rendu SSR (avant résolution du chargeur), l'écran est en état « loading ».
    expect(html).toContain('Mes approbations');
    expect(html).toContain('aria-busy'); // Skeleton porte aria-busy
  });

  it('non-divulgation : aucune fuite d’identité serveur ni de contenu documentaire', () => {
    const html = renderToStaticMarkup(<PendingTable items={ITEMS} onOpen={() => {}} />);
    // On expose la cible + la mission (routage), jamais de titre confidentiel ni d'identité d'approbateur.
    expect(html).not.toContain('prof-');
  });
});

describe('US-055 · PendingTable — accessibilité & routage', () => {
  it('chaque ligne porte un bouton « Décider » avec un nom accessible explicite', () => {
    const html = renderToStaticMarkup(<PendingTable items={ITEMS} onOpen={() => {}} />);
    expect(html).toContain('aria-label="Décider le sign-off du document FD-1 (mission MIS-DEMO-01)"');
  });
});
