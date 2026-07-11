// US-020 (DEC-0102) — Preuve L3/UI (rendu SSR, react-dom/server) de l'écran « Créer une mission » en
// RÉCAP EN LECTURE. Écran RESKINNÉ (ADR-024) : plus aucun @fluentui à l'exécution — le rendu SSR ne
// dépend donc plus de FluentProvider (assemblage direct de la fondation eDataDoc + classes sémantiques).
// Deux niveaux de preuve :
//   1. le conteneur monte l'état attendu selon la présence de l'engagementId (aucune invitation → guidage
//      R-MIS-01 ; engagementId → chargement de la reprise) — états synchrones observables en SSR ;
//   2. le récap présentationnel (MissionRecap) rend, en LECTURE, les données héritées (titre/type/dates/
//      confidentialité/réunions) + le CTA « Créer la mission » — sans aucun champ de saisie.
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { CreateMissionWorkspace, MissionRecap } from './CreateMissionWorkspace';
import { makeMissionApi } from './_fakes';
import { makeEngagementApi, fakeEngagementDetail } from '../planning/_fakes';

function render(node: React.ReactNode): string {
  // React échappe l'apostrophe en &#x27; : on la re-décode pour asserter sur le texte lisible.
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const approved = fakeEngagementDetail({
  engagementId: 'ENG-42',
  title: 'Visite bilatérale à Genève',
  type: 'Visit',
  country: 'Suisse',
  location: 'Genève',
  start: '2026-09-10T09:00:00Z',
  end: '2026-09-12T18:00:00Z',
  decision: { status: 'Approved', decidedByProfileId: 'P02-SGM', decidedAtUtc: '2026-07-01T10:00:00Z', rationale: null },
});

describe('US-020 · Créer une mission — récap en lecture (SSR, reskin ADR-024)', () => {
  it('sans invitation : guide vers les invitations (R-MIS-01, pas de cul-de-sac), aucun champ de saisie', () => {
    const html = render(
      <CreateMissionWorkspace api={makeMissionApi()} engagementApi={makeEngagementApi()} onGoToInvitations={() => {}} />,
    );
    expect(html).toContain('Créer une mission');
    expect(html).toContain('invitation approuvée');
    expect(html).toContain('Voir les invitations');
    // Guidage = pas de cul-de-sac : jamais un champ de saisie d'engagement.
    expect(html).not.toContain("Engagement d'origine");
  });

  it('avec un engagementId : monte l’état de reprise (chargement) — aucune ressaisie', () => {
    const html = render(
      <CreateMissionWorkspace api={makeMissionApi()} engagementApi={makeEngagementApi()} engagementId="ENG-42" />,
    );
    expect(html).toContain('Reprise des informations de l’invitation');
    // Le contrat de récap n'expose PLUS de champ « Engagement d'origine » à saisir (DEC-0102).
    expect(html).not.toContain("Engagement d'origine à saisir");
  });

  it('récap : rend en LECTURE les données héritées + le CTA « Créer la mission »', () => {
    const html = render(<MissionRecap detail={approved} submit="idle" onCreate={() => {}} onExit={() => {}} />);
    expect(html).toContain('informations reprises de l’invitation approuvée');
    expect(html).toContain('Visite bilatérale à Genève'); // titre hérité
    expect(html).toContain('Suisse'); // pays hérité
    expect(html).toContain('Visite'); // type (libellé FR)
    expect(html).toContain('Créer la mission'); // CTA unique
    // Décision d'origine « Engagée » (Approved) affichée : la création part d'un engagement approuvé (R-MIS-01).
    expect(html).toContain('Engagée');
    // Aucun champ de saisie éditable (récap en lecture) : pas d'input/textarea/select.
    expect(html).not.toContain('<input');
    expect(html).not.toContain('<select');
    expect(html).not.toContain('<textarea');
  });

  it('récap : réunions héritées affichées en lecture (US-023)', () => {
    const withMeeting = fakeEngagementDetail({
      ...approved,
      meetings: [{ meetingId: 'MTG-1', title: 'Réunion préparatoire', start: '2026-09-10T10:00:00Z', end: '2026-09-10T11:00:00Z' }],
    });
    const html = render(<MissionRecap detail={withMeeting} submit="idle" onCreate={() => {}} onExit={() => {}} />);
    expect(html).toContain('Réunion préparatoire');
  });

  it('récap : bannière de confidentialité quand l’invitation n’est pas publique/interne (R5)', () => {
    const confidential = fakeEngagementDetail({ ...approved, confidentiality: 'Confidential' });
    const html = render(<MissionRecap detail={confidential} submit="idle" onCreate={() => {}} onExit={() => {}} />);
    // Bandeau de confidentialité (fondation ConfidentialityBanner) + libellé FR du niveau.
    expect(html).toContain('confbar');
    expect(html).toContain('Confidentiel');
  });

  it('garde R-MIS-01 : un échec de provisioning (forbidden) est récupérable et NON silencieux', () => {
    // La garde « pas de mission sans engagement Approved » (R-MIS-01) est appliquée serveur : un 403 au
    // provisioning bascule le récap en état « forbidden » — le récap reste affiché (jamais silencieux),
    // le message cite R-MIS-01 et la reprise reste possible.
    const html = render(<MissionRecap detail={approved} submit="forbidden" onCreate={() => {}} onExit={() => {}} />);
    expect(html).toContain('Création impossible');
    expect(html).toContain('R-MIS-01');
    expect(html).toContain('Aucune mission n’a été créée');
    // Récupérable : le récap et son CTA restent présents (pas de cul-de-sac, reprise possible).
    expect(html).toContain('Créer la mission');
  });
});
