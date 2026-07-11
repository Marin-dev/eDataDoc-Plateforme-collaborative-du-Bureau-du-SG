// US-050 / US-051 / US-052 / US-053 — Preuve L3/UI (rendu SSR, react-dom/server) du panneau de Sign-off.
// Aucune nouvelle dépendance (react-dom déjà approuvé).
//  - US-050 : la version soumise est FIGÉE et affichée (VersionMeta « Version figée / Frozen version »).
//  - US-051 : l'approbateur habilité voit les verdicts (Approuver / Renvoyer pour correction / Rejeter)
//             + un motif obligatoire pour renvoi/rejet.
//  - US-052 : un non-approbateur de l'étape courante NE voit PAS le bloc décision (R5, masqué non grisé),
//             et reçoit un suivi « À corriger » avec le motif renvoyé.
//  - US-053 : l'indicateur d'étape « k/n » s'affiche pour un workflow multi-étapes configuré.
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { SignOffPanel, ReadyState, SignOffStatus } from './SignOffPanel';
import { stepIndicator } from './signoffLabels';
import type { SignOffView } from './signoffApi';

// Refonte UI (ADR-024) : le panneau est reconstruit en Tailwind + DaisyUI et n'importe PLUS Fluent —
// le rendu SSR se fait donc sans FluentProvider.
function render(node: React.ReactNode): string {
  return renderToStaticMarkup(<>{node}</>);
}

function makeSignOff(overrides: Partial<SignOffView> = {}): SignOffView {
  return {
    signOffId: 'SO-1',
    targetId: 'FD-1',
    targetKind: 'FinalDocument',
    version: 'v3',
    missionId: 'M-1',
    stateCode: 'InReview',
    currentStep: 1,
    depth: 2,
    confidentialityCode: 'Confidential',
    decisions: [],
    canDecideCurrentStep: true,
    ...overrides,
  };
}

describe('US-050/051/052/053 · Sign-off (SSR)', () => {
  it('monte le panneau (titre + état Chargement)', () => {
    const html = render(<SignOffPanel signOffId="SO-1" />);
    expect(html).toContain('Sign-off (approbation)');
    expect(html).toContain('Chargement du sign-off');
  });

  it('US-050/051 : approbateur habilité — version figée + verdicts + motif obligatoire', () => {
    const html = render(<ReadyState signOff={makeSignOff()} onDecided={() => {}} onReload={() => {}} />);
    expect(html).toContain('Version figée'); // US-050 : version soumise gelée
    expect(html).toContain('v3');
    expect(html).toContain('Approuver'); // US-051
    expect(html).toContain('Renvoyer pour correction'); // US-052 verdict
    expect(html).toContain('Rejeter');
    expect(html).toContain('Motif'); // motif obligatoire pour renvoi/rejet
  });

  it('US-052 : non-approbateur de l’étape — bloc décision MASQUÉ (R5), suivi du motif renvoyé', () => {
    const signOff = makeSignOff({
      canDecideCurrentStep: false,
      stateCode: 'ChangesRequested',
      decisions: [
        { approverId: 'A-1', approverRole: 'SG', stepIndex: 1, verdictCode: 'RequestChanges', targetVersion: 'v3', decidedAt: '2026-07-01T10:00:00Z', comment: 'Préciser la section budget.' },
      ],
    });
    const html = render(<ReadyState signOff={signOff} onDecided={() => {}} onReload={() => {}} />);
    expect(html).toContain('À corriger'); // suivi lecture seule
    expect(html).toContain('Préciser la section budget.'); // motif reçu
    expect(html).not.toContain('Rejeter'); // aucune action de décision révélée (R5)
  });

  it('US-050/053 : indicateur d’étape « k/n » — mono-étape « 1/1 » ET multi-étapes', () => {
    // US-050 (R-AUDIT-09) : « Étape 1/1 » est visible dès la création, y compris en mono-étape (NFR l.26).
    expect(stepIndicator(1, 1)).toBe('Étape 1/1');
    expect(stepIndicator(1, 2)).toBe('Étape 1/2');
    expect(stepIndicator(2, 3)).toBe('Étape 2/3');
    // Profondeur invalide (≤ 0) : non rendue.
    expect(stepIndicator(1, 0)).toBeNull();
  });

  it('US-050 : le badge « Étape 1/1 » est RENDU en mono-étape (preuve L3/UI, SSR)', () => {
    const html = render(<SignOffStatus signOff={makeSignOff({ currentStep: 1, depth: 1 })} />);
    expect(html).toContain('Étape 1/1'); // l'indicateur d'étape apparaît dès la création, même mono-étape
  });

  it('US-053 : le badge « Étape k/n » est RENDU pour un workflow multi-étapes (SSR)', () => {
    const html = render(<SignOffStatus signOff={makeSignOff({ currentStep: 1, depth: 2 })} />);
    expect(html).toContain('Étape 1/2');
  });
});

describe('US-054 (R-AUDIT-06) · Nouveau Sign-off requis + relance (SSR)', () => {
  const returned = (over: Partial<SignOffView> = {}): SignOffView =>
    makeSignOff({
      canDecideCurrentStep: false,
      stateCode: 'ChangesRequested',
      decisions: [
        { approverId: 'A-1', approverRole: 'SG', stepIndex: 1, verdictCode: 'RequestChanges', targetVersion: 'v3', decidedAt: '2026-07-01T10:00:00Z', comment: 'Corriger la section 2.' },
      ],
      ...over,
    });

  it('après ChangesRequested : bannière « Nouveau Sign-off requis » + motif (plus de cul-de-sac)', () => {
    const html = render(<ReadyState signOff={returned()} onDecided={() => {}} onReload={() => {}} />);
    expect(html).toContain('Nouveau Sign-off requis pour la nouvelle version');
    expect(html).toContain('Corriger la section 2.');
  });

  it('après ChangesRequested : le pivot habilité (canRequestNewSignOff) voit l’action de relance', () => {
    const html = render(<ReadyState signOff={returned({ canRequestNewSignOff: true })} onDecided={() => {}} onReload={() => {}} />);
    expect(html).toContain('Demander un nouveau Sign-off');
  });

  it('après Rejected : bannière + relance pour le pivot habilité', () => {
    const signOff = returned({
      stateCode: 'Rejected',
      canRequestNewSignOff: true,
      decisions: [
        { approverId: 'A-1', approverRole: 'SG', stepIndex: 1, verdictCode: 'Reject', targetVersion: 'v3', decidedAt: '2026-07-01T10:00:00Z', comment: 'Non conforme.' },
      ],
    });
    const html = render(<ReadyState signOff={signOff} onDecided={() => {}} onReload={() => {}} />);
    expect(html).toContain('Nouveau Sign-off requis pour la nouvelle version');
    expect(html).toContain('Non conforme.');
    expect(html).toContain('Demander un nouveau Sign-off');
  });

  it('R5 : un non-pivot voit la bannière mais AUCUNE action de relance (masquée, pas grisée)', () => {
    const html = render(<ReadyState signOff={returned({ canRequestNewSignOff: false })} onDecided={() => {}} onReload={() => {}} />);
    expect(html).toContain('Nouveau Sign-off requis pour la nouvelle version');
    expect(html).not.toContain('Demander un nouveau Sign-off');
  });
});
