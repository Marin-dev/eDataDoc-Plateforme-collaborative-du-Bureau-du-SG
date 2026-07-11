import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { SourceFileLink, classifySourceFile } from './SourceFileLink';

// US-094 — lien source ADAPTÉ au type (au-dessus d'US-046/SafeLink). Preuve L3/UI (SSR) + unité pure.
// Local (file:/UNC) → « Ouvrir le fichier » ; SharePoint (https) → « Visualiser le document » ; schéma
// refusé/vide → texte inerte (jamais de lien actif). La sûreté reste celle de SafeLink (rel=noopener).

const render = (node: React.ReactNode) => renderToStaticMarkup(<>{node}</>);

describe('US-094 · classifySourceFile (pur)', () => {
  it('https (SharePoint / M365) → online', () => {
    expect(classifySourceFile('https://contoso.sharepoint.com/sites/SG/brief.docx')).toBe('online');
  });

  it('file:// et chemin UNC (dev) → local', () => {
    expect(classifySourceFile('file:///C:/dev/brief.docx')).toBe('local');
    expect(classifySourceFile('\\\\srv\\SG\\brief.docx')).toBe('local');
  });

  it('schéma dangereux / hors liste / vide → none (aucun lien actif)', () => {
    for (const bad of ['javascript:alert(1)', 'http://insecure/x', 'C:\\x\\brief.docx', '', null, undefined]) {
      expect(classifySourceFile(bad)).toBe('none');
    }
  });
});

describe('US-094 · SourceFileLink (SSR)', () => {
  it('SharePoint (https) : action « Visualiser le document » + lien sûr (noopener, nouvel onglet)', () => {
    const html = render(<SourceFileLink href="https://contoso.sharepoint.com/sites/SG/brief.docx" />);
    expect(html).toContain('Visualiser le document');
    expect(html).not.toContain('Ouvrir le fichier');
    expect(html).toContain('rel="noopener noreferrer"');
    expect(html).toContain('target="_blank"');
  });

  it('fichier local (UNC) : action « Ouvrir le fichier », lien actif', () => {
    const html = render(<SourceFileLink href="\\\\srv\\SG\\brief.docx" />);
    expect(html).toContain('Ouvrir le fichier');
    expect(html).not.toContain('Visualiser le document');
    expect(html).toContain('<a');
  });

  it('nom de fichier optionnel enrichi dans le libellé', () => {
    const html = render(<SourceFileLink href="file:///C:/dev/brief.docx" name="Note RH" />);
    expect(html).toContain('Ouvrir le fichier — Note RH');
  });

  it('schéma refusé → texte inerte, JAMAIS de lien actif', () => {
    const html = render(<SourceFileLink href="javascript:alert(1)" />);
    expect(html).toContain('Lien non affichable');
    expect(html).not.toContain('<a ');
    expect(html).not.toContain('alert(1)');
  });
});
