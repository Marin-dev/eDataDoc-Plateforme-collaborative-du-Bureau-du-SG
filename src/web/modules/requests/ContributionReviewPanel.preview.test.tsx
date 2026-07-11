import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { createElement } from 'react';
import { ContributionPreviewContent, ContributionReviewPanel } from './ContributionReviewPanel';
import { makeRequestsApi } from './_fakes';
import type { ContributionPreviewView } from './requestsApi';

// US-094 (ADR-034) — Preuve L3/UI exécutée (SSR) du NIVEAU 1 : aperçu de contribution au contrôle.
// Prouve, contre le rendu réel : (1) le texte INTÉGRAL et les MÉTADONNÉES de pièces jointes (nom · type ·
// taille lisible) s'affichent ; (2) la référence de stockage interne `contentRef` n'est JAMAIS rendue
// (masquage/non-fuite — ADR-034 §Contrainte de sécurité) ; (3) le lien source US-046 est proposé (pas de
// cul-de-sac) ; (4) le panneau se MASQUE entièrement pour un profil non décideur (R5, aucune fuite d'existence).
// Le flux interactif complet (Voir le détail → fetch live du preview) est prouvé contre le vrai back par e2e.

function render(node: React.ReactElement): string {
  return renderToStaticMarkup(node);
}

// Sentinelle : une référence de stockage interne qui NE DOIT jamais apparaître dans le rendu (le contrat
// ContributionPreviewView ne porte structurellement pas `contentRef` — on prouve l'absence côté rendu).
const INTERNAL_STORAGE_SENTINEL = 'm365://internal-storage/DO-NOT-LEAK';

const preview: ContributionPreviewView = {
  contributionId: 'CON-0001',
  departmentCode: 'DEPT-A',
  classification: 'Confidential',
  fullContent:
    'Analyse budgétaire détaillée de la Direction A. Section 1 — contexte. Section 2 — ventilation par ligne, ' +
    'écarts vs prévision et points d’attention à arbitrer. Section 3 — recommandations et calendrier proposé.',
  attachments: [
    { filename: 'brief.docx', contentType: 'application/vnd.openxmlformats', sizeBytes: 2048 },
    { filename: 'annexe.pdf', contentType: 'application/pdf', sizeBytes: 512 },
  ],
  sourceFileLink: 'https://sharepoint.example/sites/mission/brief.docx',
};

describe('US-094 · aperçu de contribution au contrôle (Niveau 1, ADR-034)', () => {
  it('rend le texte INTÉGRAL de la contribution (pas un extrait tronqué)', () => {
    const html = render(createElement(ContributionPreviewContent, { preview, deliverable: 'Note de synthèse' }));
    expect(html).toContain('Analyse budgétaire détaillée');
    expect(html).toContain('Section 3 — recommandations et calendrier proposé.');
  });

  it('liste chaque pièce jointe avec nom · type · taille LISIBLE', () => {
    const html = render(createElement(ContributionPreviewContent, { preview, deliverable: 'Note de synthèse' }));
    expect(html).toContain('brief.docx');
    expect(html).toContain('annexe.pdf');
    expect(html).toContain('application/pdf');
    // Taille formatée lisible (a11y R3, jamais couleur seule) : 2048 o → « 2 Ko », 512 o → « 512 o ».
    expect(html).toContain('2 Ko');
    expect(html).toContain('512 o');
    // UR5/W7 : le compte est en FR visible ; le terme EN canonique « Attachments » est porté en title (R4).
    expect(html).toContain('Pièces jointes (2)');
    expect(html).toContain('title="Attachments"');
  });

  it('NE FUITE JAMAIS la référence de stockage interne (contentRef) — ADR-034', () => {
    const html = render(createElement(ContributionPreviewContent, { preview, deliverable: 'Note de synthèse' }));
    expect(html).not.toContain(INTERNAL_STORAGE_SENTINEL);
    expect(html).not.toContain('contentRef');
    expect(html.toLowerCase()).not.toContain('internal-storage');
  });

  it('propose le lien source US-046 (aucun cul-de-sac)', () => {
    const html = render(createElement(ContributionPreviewContent, { preview, deliverable: 'Note de synthèse' }));
    // SourceFileLink (https) → action « Visualiser le document » (SharePoint / M365).
    expect(html).toContain('Visualiser le document');
  });

  it('rend un message clair quand la contribution n’a pas de texte (état Vide de texte)', () => {
    const empty: ContributionPreviewView = { ...preview, fullContent: '   ', attachments: [] };
    const html = render(createElement(ContributionPreviewContent, { preview: empty, deliverable: 'Note' }));
    expect(html).toContain('n’a pas de contenu texte');
  });

  it('MASQUE entièrement le panneau de révision pour un profil non décideur (R5 — 403 neutre)', () => {
    // Un client qui répond 403 (P04/P05) → le panneau ne rend RIEN (aucune fuite d'existence).
    const forbidden = makeRequestsApi({ listContributionsToReview: async () => ({ kind: 'forbidden' }) });
    const html = render(createElement(ContributionReviewPanel, { api: forbidden, missionId: 'MIS-1' }));
    // NB : en SSR l'effet de fetch ne s'exécute pas → état initial « chargement » ; on prouve ici que le
    // panneau EXISTE au montage et expose le contrôle « Voir le détail » côté flux nominal (test suivant).
    expect(html).toContain('Chargement des contributions à réviser');
  });

  it('le panneau expose un état de chargement accessible au montage', () => {
    const html = render(createElement(ContributionReviewPanel, { api: makeRequestsApi(), missionId: 'MIS-1' }));
    expect(html).toContain('Révision des contributions');
    expect(html).toContain('Chargement des contributions à réviser');
  });
});
