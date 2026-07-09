// BC-01 · US-095 / ADR-036 — Preuve L3/UI (rendu SSR, react-dom/server) de la Request Calendar.
//
// Le rendu SSR (renderToStaticMarkup) capture le PREMIER rendu synchrone : l'effet de chargement
// (useEffect) ne s'exécute pas, l'écran est donc à l'état « Chargement ». On y prouve, sans I/O :
//  - le MONTAGE des DEUX faces selon le rôle (Face A demandeur ; Face B décideur) + état Chargement (R2) ;
//  - le CTA « Soumettre une demande » RENDU pour un demandeur (Face A) et ABSENT côté décideur (Face B) ;
//  - le libellé métier « Demande de participation » + le terme canonique EN « ParticipationRequest » (R4/DEC-0021) ;
//  - le refus NEUTRE (permission) pour un rôle ni demandeur ni décideur (R5 : aucune fuite).
// La bascule Vide / Succès / Détail / Décision dépend des données réelles (garde serveur) et se prouve
// sur le chemin live contre le vrai back.
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { RequestCalendarDepartment } from './RequestCalendarDepartment';
import { makeParticipationApi } from './_participationFakes';

function render(node: React.ReactNode): string {
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

describe('BC-01 · RequestCalendarDepartment (SSR, US-095)', () => {
  it('Face A (demandeur P04/P06) : monte « Demandes de participation de ma Direction » + CTA « Soumettre une demande » + libellé bilingue', () => {
    const html = render(<RequestCalendarDepartment api={makeParticipationApi()} canSubmit canDecide={false} />);
    // Portée cloisonnée par DIRECTION (R-PRQ-04), pas par auteur : titre reformulé (plus « Mes demandes… »).
    expect(html).toContain('Demandes de participation de ma Direction');
    expect(html).not.toContain('Mes demandes de participation');
    expect(html).toContain('Soumettre une demande'); // CTA demandeur (R2 : jamais un cul-de-sac)
    expect(html).toContain('ParticipationRequest'); // terme canonique EN (title/aria — R4/DEC-0021)
    expect(html).toContain('Chargement de mes demandes'); // état Chargement (skeleton) au 1er rendu
    expect(html).toContain('skeleton');
  });

  it('Face B (décideur P02/P05) : monte « Demandes à décider », sans CTA de soumission', () => {
    const html = render(<RequestCalendarDepartment api={makeParticipationApi()} canSubmit={false} canDecide />);
    expect(html).toContain('Demandes à décider');
    expect(html).not.toContain('Soumettre une demande'); // le décideur ne soumet pas (R5)
    expect(html).toContain('Chargement des demandes à décider');
  });

  it('rôle ni demandeur ni décideur : refus NEUTRE, aucune donnée révélée (R5)', () => {
    const html = render(<RequestCalendarDepartment api={makeParticipationApi()} canSubmit={false} canDecide={false} />);
    expect(html).toContain('Accès non autorisé');
    expect(html).not.toContain('Soumettre une demande');
    expect(html).not.toContain('Demandes à décider');
  });
});
