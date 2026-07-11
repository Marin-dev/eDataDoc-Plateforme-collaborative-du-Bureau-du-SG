// US-030 — Preuve L3/UI (rendu SSR) : le formulaire « Créer une demande » se MONTE réellement et
// applique la garde de rôle R5 (rôle non DataDoc => permission refusée, formulaire non rendu).
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { CreateInputRequest } from './CreateInputRequest';
import { makeRequestsApi } from './_fakes';

// Refonte UI (ADR-024) : plus aucun @fluentui à l'exécution — le rendu SSR ne dépend plus d'un provider.
function render(node: React.ReactNode): string {
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

describe('US-030 · CreateInputRequest (SSR)', () => {
  it('monte le formulaire guidé pour un rôle DataDoc habilité', () => {
    const html = render(<CreateInputRequest api={makeRequestsApi()} canCreate />);
    expect(html).toContain('Créer une demande'); // titre
    expect(html).toContain('Titre');
    expect(html).toContain('Livrables');
    expect(html).toContain('Sujet');
    expect(html).toContain('Échéance');
    expect(html).toContain('Directions destinataires');
    expect(html).toContain('Envoyer la demande');
    // Bilingue R4 : le terme canonique EN est porté en aria-label.
    expect(html).toContain('canonical: Title');
    // R3 : au moins une Direction proposée à cocher.
    expect(html).toContain('Direction des Finances');
  });

  it('n’expose PAS le formulaire à un rôle non habilité (R5)', () => {
    const html = render(<CreateInputRequest api={makeRequestsApi()} canCreate={false} />);
    expect(html).toContain('Action non disponible');
    expect(html).not.toContain('Envoyer la demande');
  });

  it('US-030 (R-AUDIT-09) : état Vide guidé — défauts intelligents pré-remplis (Audience/Type/Longueur)', () => {
    const html = render(<CreateInputRequest api={makeRequestsApi()} canCreate />);
    // Les valeurs par défaut sont pré-remplies dans les champs (attribut value du rendu SSR).
    expect(html).toContain('Secrétaire Général'); // Audience
    expect(html).toContain('Note de briefing'); // Type d'intervention
    expect(html).toContain('2 pages'); // Longueur
  });

  it('US-030 (R-AUDIT-09) : recherche des Directions + bouton « Enregistrer comme brouillon »', () => {
    const html = render(<CreateInputRequest api={makeRequestsApi()} canCreate />);
    expect(html).toContain('Rechercher une Direction'); // aria-label du champ de recherche
    expect(html).toContain('Enregistrer comme brouillon'); // action de brouillon
  });
});
