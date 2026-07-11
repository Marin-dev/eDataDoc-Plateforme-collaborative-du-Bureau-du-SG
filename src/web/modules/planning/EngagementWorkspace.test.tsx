// US-012 (décision) + US-023 (réunions) — Preuve L3/UI (rendu SSR) : l'écran se monte (état Chargement),
// et le corps « prêt » rend le détail + le bloc décision + la section réunions selon l'état et le rôle :
//  - Pending + décideur habilité (P02) => actions Approuver / Décliner rendues ;
//  - Pending + rôle non décideur => actions NON rendues (R5), note explicative ;
//  - Approved => CTA « Créer la mission » rendu (garde R-ENG-04) ;
//  - réunions : état Vide explicite / liste quand présentes.
//
// REFONTE UI (ADR-024) : plus aucun @fluentui à l'exécution — le rendu SSR ne dépend plus de
// FluentProvider. Les assertions comportementales (décision P02, « Créer la mission » si Approved,
// réunions) sont conservées ; seules les chaînes réellement modifiées par le reskin sont adaptées.
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { EngagementWorkspace, EngagementReady } from './EngagementWorkspace';
import { makeEngagementApi, fakeEngagementDetail } from './_fakes';

function render(node: React.ReactNode): string {
  // React échappe l'apostrophe en &#x27; : on la re-décode pour asserter sur le texte lisible.
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const noop = async () => {};

function ready(over: {
  detail?: Parameters<typeof fakeEngagementDetail>[0];
  canDecide?: boolean;
  canManageMeetings?: boolean;
  onCreateMission?: (id: string) => void;
} = {}) {
  return (
    <EngagementReady
      api={makeEngagementApi()}
      detail={fakeEngagementDetail(over.detail)}
      canDecide={over.canDecide ?? false}
      canManageMeetings={over.canManageMeetings ?? false}
      onCreateMission={over.onCreateMission}
      reload={noop}
    />
  );
}

describe('US-012/023 · EngagementWorkspace (SSR, refonte Tailwind/fondation)', () => {
  it('monte l’écran (état Chargement au premier rendu)', () => {
    const html = render(<EngagementWorkspace api={makeEngagementApi()} engagementId="ENG-0001" canDecide canManageMeetings />);
    expect(html).toContain("Décision d'engagement");
    expect(html).toContain('Chargement de la mission');
  });

  it('rend le détail + les actions de décision pour un décideur habilité (Pending, P02)', () => {
    const html = render(ready({ canDecide: true }));
    expect(html).toContain('Sommet économique régional'); // titre de la mission
    expect(html).toContain("Décision d'engagement");
    expect(html).toContain('Motif de décision');
    expect(html).toContain('Approuver');
    expect(html).toContain('Décliner');
    // Bilingue R4.
    expect(html).toContain('canonical: Approve');
    // Section réunions présente, état Vide (aucune réunion).
    expect(html).toContain('Aucune réunion');
  });

  it('NE rend PAS les actions de décision pour un rôle non décideur (R5)', () => {
    const html = render(ready({ canDecide: false }));
    expect(html).toContain('réservée au décideur habilité');
    expect(html).toContain('Bureau du SG');
    expect(html).not.toContain('canonical: Approve'); // bouton Approuver absent
  });

  it('rend le CTA « Créer la mission » uniquement si la décision est Approved (R-ENG-04)', () => {
    const approved = fakeEngagementDetail({
      decision: { status: 'Approved', decidedByProfileId: 'P02', decidedAtUtc: '2026-07-01T10:00:00Z', rationale: 'Priorité' },
    });
    const html = render(
      <EngagementReady api={makeEngagementApi()} detail={approved} canDecide canManageMeetings onCreateMission={() => {}} reload={noop} />,
    );
    expect(html).toContain('Mission engagée');
    expect(html).toContain('Créer la mission');
    // Pas de motif à saisir sur une décision déjà prise.
    expect(html).not.toContain('Motif de décision');
  });

  it('ne propose PAS « Créer la mission » quand la décision est Declined', () => {
    const declined = fakeEngagementDetail({
      decision: { status: 'Declined', decidedByProfileId: 'P02', decidedAtUtc: '2026-07-01T10:00:00Z', rationale: 'Agenda incompatible' },
    });
    const html = render(<EngagementReady api={makeEngagementApi()} detail={declined} canDecide canManageMeetings onCreateMission={() => {}} reload={noop} />);
    expect(html).toContain('Engagement refusé');
    expect(html).not.toContain('Créer la mission');
  });

  it('rend la timeline de traçabilité de la décision au point de décision (US-012, R-AUDIT-09)', () => {
    // Décision prise (Approved) : la timeline lecture seule montre l'enregistrement PUIS la décision
    // (qui/quand/motif), sourcée du projection de l'engagement (pas le journal BC-10 — ADR-021).
    const approved = fakeEngagementDetail({
      decision: { status: 'Approved', decidedByProfileId: 'P02-SGM', decidedAtUtc: '2026-07-01T10:00:00Z', rationale: 'Priorité stratégique' },
    });
    const html = render(<EngagementReady api={makeEngagementApi()} detail={approved} canDecide canManageMeetings reload={noop} />);
    expect(html).toContain('Historique de la décision');
    expect(html).toContain('Invitation enregistrée');
    expect(html).toContain('Engagement approuvé');
    expect(html).toContain('P02-SGM'); // qui
    expect(html).toContain('Priorité stratégique'); // motif
    // Lecture seule, append-only (pas d'affordance d'édition dans la timeline).
    expect(html).toContain('Lecture seule');

    // En attente (décideur) : la timeline montre l'étape « Décision en attente ».
    const pending = render(ready({ canDecide: true }));
    expect(pending).toContain('Historique de la décision');
    expect(pending).toContain('Décision en attente');
  });

  it('rend la liste des réunions quand elles existent (US-023)', () => {
    const withMeeting = fakeEngagementDetail({
      meetings: [{ meetingId: 'MTG-1', title: 'Réunion d’ouverture', start: '2026-08-01T09:00:00Z', end: '2026-08-01T11:00:00Z' }],
    });
    const html = render(<EngagementReady api={makeEngagementApi()} detail={withMeeting} canDecide={false} canManageMeetings reload={noop} />);
    expect(html).toContain('Réunions');
    expect(html).toContain('Réunion d’ouverture');
    // R5 : le rôle gestionnaire voit l'action de suppression.
    expect(html).toContain('Supprimer');
  });
});
