import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { createElement } from 'react';
import {
  PreviewBody,
  PreviewMarker,
  StructuredContentPreview,
} from './StructuredContentPreview';
import type { ApiResult, DocumentsApi, StructuredPreviewView } from './documentsApi';

// Preuve L3/UI (SSR, react-dom/server) — US-045 (ADR-030). Le RENDU de l'aperçu structuré est prouvé de
// façon déterministe sur les sous-composants présentationnels (PreviewBody/PreviewMarker), l'effet de
// récupération étant couvert LIVE par e2e/apercu-structure-us045.e2e.ts (P02 contre le vrai back). On vérifie
// ici : (1) les sections de contenu texte DANS L'ORDRE, (2) la liste des sources, (3) le marqueur « version
// faisant foi » UNIQUEMENT quand isSourceOfTruth, (4) la NEUTRALISATION AU SINK d'une charge d'injection.

function preview(overrides: Partial<StructuredPreviewView> = {}): StructuredPreviewView {
  return {
    finalDocId: 'FD-1',
    versionId: 'V-1',
    ordinal: 2,
    isSourceOfTruth: false,
    confidentialityCode: 'Confidential',
    sections: [
      { order: 1, departmentCode: 'DIR-C', deliverableLabel: 'Note C', text: 'Texte de la Direction C' },
      { order: 2, departmentCode: 'DIR-A', deliverableLabel: 'Note A', text: 'Texte de la Direction A' },
      { order: 3, departmentCode: 'DIR-B', deliverableLabel: 'Note B', text: 'Texte de la Direction B' },
    ],
    sources: [
      { contributionId: 'CON-C', departmentCode: 'DIR-C', deliverableLabel: 'Note C' },
      { contributionId: 'CON-A', departmentCode: 'DIR-A', deliverableLabel: 'Note A' },
      { contributionId: 'CON-B', departmentCode: 'DIR-B', deliverableLabel: 'Note B' },
    ],
    ...overrides,
  };
}

describe('US-045 — Aperçu structuré (rendu SSR)', () => {
  it('rend les sections de contenu texte DANS L\'ORDRE d\'assemblage + la liste des sources', () => {
    const html = renderToStaticMarkup(createElement(PreviewBody, { preview: preview() }));

    // Contenu texte des 3 contributions présent.
    expect(html).toContain('Texte de la Direction C');
    expect(html).toContain('Texte de la Direction A');
    expect(html).toContain('Texte de la Direction B');

    // Ordre d'assemblage préservé (C avant A avant B).
    expect(html.indexOf('Texte de la Direction C')).toBeLessThan(html.indexOf('Texte de la Direction A'));
    expect(html.indexOf('Texte de la Direction A')).toBeLessThan(html.indexOf('Texte de la Direction B'));

    // Liste des sources (identités + libellés).
    expect(html).toContain('Sources composant cette version');
    expect(html).toContain('CON-C');
    expect(html).toContain('CON-A');
    expect(html).toContain('CON-B');

    // Résidence des données annoncée (aucune sortie).
    expect(html).toContain('envoyé à un service externe');
  });

  it('marqueur « Version faisant foi » UNIQUEMENT sur la version faisant foi (R-FIN-01)', () => {
    const sot = renderToStaticMarkup(createElement(PreviewMarker, { preview: preview({ isSourceOfTruth: true }) }));
    expect(sot).toContain('Version faisant foi');

    const notSot = renderToStaticMarkup(createElement(PreviewMarker, { preview: preview({ isSourceOfTruth: false }) }));
    // Une version non faisant foi ne porte JAMAIS le libellé « Version faisant foi » (jamais présentée finale).
    expect(notSot).not.toContain('Version faisant foi');
    expect(notSot).toContain('non faisant foi');
  });

  it('NEUTRALISE AU SINK une charge d\'injection dans le contenu (aucun HTML actif)', () => {
    const payload = "Budget <script>alert('xss')</script> & <img src=x onerror=alert(1)> fin.";
    const html = renderToStaticMarkup(
      createElement(PreviewBody, {
        preview: preview({
          sections: [{ order: 1, departmentCode: 'DIR-A', deliverableLabel: 'Note A', text: payload }],
          sources: [{ contributionId: 'CON-A', departmentCode: 'DIR-A', deliverableLabel: 'Note A' }],
        }),
      }),
    );

    // Le texte est ÉCHAPPÉ (React n'insère jamais de balise active) : la charge apparaît en entités HTML.
    expect(html).toContain('&lt;script&gt;');
    expect(html).toContain('&lt;img');
    // Aucune balise <script>/<img onerror> ACTIVE issue du contenu de la contribution.
    expect(html).not.toContain("<script>alert('xss')</script>");
    expect(html).not.toContain('onerror=alert(1)>');
  });

  it('monte l\'aperçu (état Chargement) sans réseau', () => {
    const api = {
      getStructuredPreview: async (): Promise<ApiResult<StructuredPreviewView>> => ({ kind: 'ok', value: preview() }),
    } as unknown as DocumentsApi;
    const html = renderToStaticMarkup(
      createElement(StructuredContentPreview, { api, missionId: 'M-1', finalDocId: 'FD-1', versionId: 'V-1' }),
    );
    // Titre de la zone monté ; le corps est récupéré via l'effet (couvert LIVE par l'e2e).
    expect(html).toContain('Aperçu du contenu consolidé');
  });
});
