// BC-01 — Preuve L3/UI (rendu SSR, react-dom/server) de la liste des invitations / décisions.
// Écran RECONSTRUIT dans la refonte UI (ADR-024) : plus aucun @fluentui à l'exécution — le rendu SSR
// ne dépend donc plus de FluentProvider.
//
// Le rendu SSR (renderToStaticMarkup) capture le PREMIER rendu synchrone : l'effet de chargement
// (useEffect) ne s'exécute pas, l'écran est donc à l'état « Chargement ». On y prouve, de façon
// déterministe et sans I/O :
//  - le MONTAGE et l'en-tête de l'écran + l'état Chargement (skeleton, jamais un cadre blanc — R2) ;
//  - le CTA « Enregistrer » VISIBLE pour un rôle habilité (P05) — calculé sur la prop canRegister,
//    rendu dans l'en-tête indépendamment de l'état de données ;
//  - son MASQUAGE pour un rôle non habilité (R5 : masqué, jamais grisé).
// La bascule Vide / Succès / Erreur / Accès refusé dépend des données réelles (garde serveur) et est
// prouvée sur le chemin live (voir les preuves L3 front du dossier de tests).
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { InvitationsList } from './InvitationsList';
import { makeEngagementApi } from './_fakes';

function render(node: React.ReactNode): string {
  // React échappe l'apostrophe en &#x27; : on la re-décode pour asserter sur le texte lisible.
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

describe('BC-01 · InvitationsList (SSR, refonte Tailwind/DaisyUI)', () => {
  it('monte l’écran (en-tête + état Chargement) et propose l’enregistrement pour P05', () => {
    const html = render(<InvitationsList api={makeEngagementApi()} canRegister onOpen={() => {}} onRegister={() => {}} />);
    expect(html).toContain('décisions'); // titre d'écran (le « & » est encodé &amp; en HTML)
    expect(html).toContain('Chargement des invitations'); // état Chargement (skeleton) au 1er rendu
    expect(html).toContain('Enregistrer une invitation'); // CTA P05 visible
    expect(html).toContain('skeleton'); // squelette rendu, pas un cadre blanc (R2)
  });

  it('ne propose PAS l’enregistrement à un rôle non habilité (R5 : masqué, pas grisé)', () => {
    const html = render(
      <InvitationsList api={makeEngagementApi()} canRegister={false} onOpen={() => {}} onRegister={() => {}} />,
    );
    expect(html).not.toContain('Enregistrer une invitation');
    // l'en-tête d'écran reste rendu (pas de cul-de-sac) même sans droit d'enregistrement
    expect(html).toContain('décisions');
  });
});
