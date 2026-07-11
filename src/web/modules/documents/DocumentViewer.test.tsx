import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { createElement } from 'react';
import {
  DocumentViewer,
  DocumentViewerModal,
  classifyViewerKind,
  type DocumentViewerSource,
} from './DocumentViewer';

// Preuve L3/UI (SSR, react-dom/server) du VISUALISEUR E4 + tests unitaires de la classification MIME. Le
// visualiseur est le composant transverse net-neuf de la refonte Stitch : il rend le contenu réel in-app
// (texte échappé au sink ; image/PDF via object URL Blob). L'accès reste 100 % gardé serveur : un 403/404
// tombe sur un état neutre (testé via le chargeur injectable dans les tests jsdom du back e2e). Ici on prouve
// le montage SSR (toolbar, métadonnées, badge de confidentialité) et la classe de rendu déterministe.

function render(node: React.ReactElement): string {
  return renderToStaticMarkup(node);
}

describe('classifyViewerKind — classe de rendu déterministe (pure)', () => {
  it('classe les images', () => {
    expect(classifyViewerKind('image/png', 'x.png')).toBe('image');
    expect(classifyViewerKind('image/jpeg', 'photo.jpg')).toBe('image');
  });
  it('classe les PDF (par MIME ou extension)', () => {
    expect(classifyViewerKind('application/pdf', 'r.pdf')).toBe('pdf');
    expect(classifyViewerKind('', 'rapport.pdf')).toBe('pdf');
  });
  it('classe le texte / markdown', () => {
    expect(classifyViewerKind('text/plain', 'a.txt')).toBe('text');
    expect(classifyViewerKind('text/markdown', 'a.md')).toBe('text');
    expect(classifyViewerKind('', 'note.md')).toBe('text');
  });
  it('classe les types Office / inconnus comme non prévisualisables', () => {
    expect(classifyViewerKind('application/vnd.openxmlformats-officedocument.wordprocessingml.document', 'x.docx')).toBe('unsupported');
    expect(classifyViewerKind('application/octet-stream', 'x.bin')).toBe('unsupported');
  });
});

describe('DocumentViewer — montage SSR (coquille : toolbar + métadonnées)', () => {
  const source: DocumentViewerSource = {
    filename: 'Rapport_Final_Audit.pdf',
    contentType: 'application/pdf',
    sizeBytes: 2_400_000,
    contentUrl: '/api/v1/contributions/C-1/attachments/0/content',
    confidentiality: 'highly',
  };

  it('rend le nom, le type, la taille lisible et le badge de confidentialité', () => {
    const html = render(createElement(DocumentViewer, { source, variant: 'docked' }));
    expect(html).toContain('Rapport_Final_Audit.pdf');
    expect(html).toContain('application/pdf');
    // formatFileSize(2 400 000) ≈ « 2.3 Mo »
    expect(html).toMatch(/Mo/);
    // Confidentialité doublée (badge FR + EN en title), jamais couleur seule.
    expect(html).toContain('Fortement confidentiel');
    expect(html).toContain('Highly confidential');
  });

  it('affiche l’action Télécharger quand une URL de contenu est fournie', () => {
    const html = render(createElement(DocumentViewer, { source, variant: 'docked' }));
    expect(html).toContain('download="Rapport_Final_Audit.pdf"');
  });

  it('rend l’état de chargement au montage (avant effet réseau) avec région live', () => {
    const html = render(createElement(DocumentViewer, { source, variant: 'docked' }));
    expect(html).toContain('Chargement du document');
    expect(html).toContain('aria-busy="true"');
  });

  it('en variant modal, expose un role="dialog" aria-modal', () => {
    const html = render(createElement(DocumentViewer, { source, variant: 'modal' }));
    expect(html).toContain('role="dialog"');
    expect(html).toContain('aria-modal="true"');
  });
});

describe('DocumentViewerModal — n’émet aucun DOM tant que fermé', () => {
  it('rend vide si open=false', () => {
    const html = render(
      createElement(DocumentViewerModal, {
        open: false,
        onClose: () => undefined,
        source: { filename: 'note.md', contentType: 'text/markdown', inlineText: 'Bonjour' },
      }),
    );
    expect(html).toBe('');
  });

  it('rend le visualiseur (dialog) quand open=true', () => {
    const html = render(
      createElement(DocumentViewerModal, {
        open: true,
        onClose: () => undefined,
        source: { filename: 'note.md', contentType: 'text/markdown', inlineText: 'Bonjour' },
      }),
    );
    expect(html).toContain('role="dialog"');
    expect(html).toContain('note.md');
  });
});
