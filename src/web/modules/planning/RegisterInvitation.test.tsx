// US-011 — Preuve L3/UI (rendu SSR, react-dom/server) : écran « Enregistrer une invitation » reconstruit
// en refonte UI (ADR-024). Plus aucun @fluentui à l'exécution — le rendu SSR ne dépend plus de FluentProvider.
//  - Le formulaire se MONTE réellement pour un rôle Support habilité (P05) : champs (Objet, Type, Pays,
//    Lieu, dates, Confidentialité) + terme canonique EN porté en aria (R4) + invariant R-ENG-01 exposé.
//  - Garde de rôle R5 : rôle non P05 => Accès refusé (PermissionDeniedState), formulaire NON rendu (aucune fuite).
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { RegisterInvitation } from './RegisterInvitation';
import { makeEngagementApi } from './_fakes';

function render(node: React.ReactNode): string {
  // React échappe l'apostrophe en &#x27; : on la re-décode pour asserter sur le texte lisible.
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

describe('US-011 · RegisterInvitation (SSR, refonte Tailwind/fondation)', () => {
  it('monte le formulaire pour un rôle Support habilité (P05)', () => {
    const html = render(<RegisterInvitation api={makeEngagementApi()} canRegister />);
    expect(html).toContain('Enregistrer une invitation'); // titre
    expect(html).toContain('Objet');
    expect(html).toContain('Type de mission');
    expect(html).toContain('Pays');
    expect(html).toContain('Lieu');
    expect(html).toContain('Niveau de confidentialité');
    expect(html).toContain('Enregistrer l’invitation'); // action primaire
    // Bilingue R4 : le terme canonique EN est porté en aria-label.
    expect(html).toContain('canonical: Title');
    // Invariant R-ENG-01 exposé à l'utilisateur.
    expect(html).toContain('postérieure ou égale');
    // Bandeau d'audit (BC-10) visible.
    expect(html).toContain('journal d’audit');
    // #13b — le niveau par défaut est le plus restrictif (HighlyConfidential) : l'avertissement de
    // confidentialité est rendu (garde-fou d'information ; ne modifie NI le cloisonnement NI les droits).
    expect(html).toContain('Engagement confidentiel');
    expect(html).toContain('n’apparaîtra pas dans votre liste');
    // Zéro @fluentui : le rendu ne référence aucune classe fui* générée par Griffel.
    expect(html).not.toMatch(/\bfui-/);
  });

  it('n’expose PAS le formulaire à un rôle non habilité (R5, ≠ P05)', () => {
    const html = render(<RegisterInvitation api={makeEngagementApi()} canRegister={false} />);
    expect(html).toContain('réservé au profil Support');
    expect(html).toContain('denied'); // état d'accès refusé (PermissionDeniedState)
    // Aucun champ de saisie de l'invitation n'est rendu (pas de fuite).
    expect(html).not.toContain('canonical: Title');
    expect(html).not.toContain('Enregistrer l’invitation');
  });
});
