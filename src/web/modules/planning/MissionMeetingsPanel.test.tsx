// ADR-037 (T-MTG-01) — Preuve L3/UI (rendu SSR) : l'onglet « Réunions » de l'espace mission est une
// SURFACE DE GESTION. On prouve :
//  - la LISTE rend l'union (réunion héritée de l'engagement + réunion mission-only) ;
//  - une réunion héritée est marquée « issue de l'invitation liée » et n'offre PAS « Supprimer » ;
//  - une réunion mission-only offre « Modifier » et « Supprimer » quand le rôle gère (canManage) ;
//  - hors rôle habilité (canManage=false), AUCUNE action d'écriture n'est rendue (R5, masqué pas grisé) ;
//  - le panneau se monte en état Chargement (jamais un cadre blanc — R2) ;
//  - le libellé de renvoi « Gérer les réunions sur l'invitation liée » n'existe PLUS (ADR-037).
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { MissionMeetingsPanel, MissionMeetingsList } from './MissionMeetingsPanel';
import { fakeMissionMeeting, makeMissionMeetingsApi } from './_fakes';

function render(node: React.ReactNode): string {
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

describe('MissionMeetingsPanel (ADR-037) — gestion des réunions depuis la mission', () => {
  it('se monte en état Chargement (skeleton), jamais un cadre blanc (R2)', () => {
    const html = render(<MissionMeetingsPanel api={makeMissionMeetingsApi()} missionId="MIS-1" canManage />);
    expect(html).toContain('Chargement des réunions');
    expect(html).toContain('Réunions de la mission');
  });

  it('ne contient PLUS le renvoi « Gérer les réunions sur l\'invitation liée » (ADR-037)', () => {
    const html = render(<MissionMeetingsPanel api={makeMissionMeetingsApi()} missionId="MIS-1" canManage />);
    expect(html).not.toContain("Gérer les réunions sur l'invitation liée");
  });

  it('rend l\'union (héritée + mission-only) et marque la réunion héritée', () => {
    const meetings = [
      fakeMissionMeeting({ meetingId: 'MTG-INH', title: 'Réunion héritée', engagementId: 'ENG-1', isMissionOnly: false }),
      fakeMissionMeeting({ meetingId: 'MTG-ONLY', title: 'Réunion mission-only', isMissionOnly: true }),
    ];
    const html = render(<MissionMeetingsList meetings={meetings} canManage />);
    expect(html).toContain('Réunion héritée');
    expect(html).toContain('Réunion mission-only');
    expect(html).toContain("issue de l'invitation liée");
  });

  it('rôle habilité : « Supprimer » seulement sur mission-only ; « Modifier » sur toutes', () => {
    const meetings = [
      fakeMissionMeeting({ meetingId: 'MTG-INH', title: 'Héritée', isMissionOnly: false }),
      fakeMissionMeeting({ meetingId: 'MTG-ONLY', title: 'Mission-only', isMissionOnly: true }),
    ];
    const html = render(<MissionMeetingsList meetings={meetings} canManage onEdit={() => {}} onRemove={() => {}} />);
    expect(html).toContain('Modifier');
    expect(html).toContain('Supprimer');
    // Une seule occurrence de « Supprimer » (la mission-only), pas sur l'héritée.
    expect(html.match(/Supprimer/g)?.length).toBe(1);
  });

  it('hors rôle habilité (R5) : aucune action d\'écriture rendue', () => {
    const meetings = [fakeMissionMeeting({ isMissionOnly: true })];
    const html = render(<MissionMeetingsList meetings={meetings} canManage={false} onEdit={() => {}} onRemove={() => {}} />);
    expect(html).not.toContain('Modifier');
    expect(html).not.toContain('Supprimer');
  });
});
