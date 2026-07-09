import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { SafeLink, safeExternalHref } from './SafeLink';

// US-046 (DEC-0109) — Neutralisation au sink d'un lien/chemin fichier. Preuve L3/UI (SSR) + unité pure.
// Un schéma dangereux n'est JAMAIS rendu comme lien actif ; un https/UNC valide l'est, avec rel=noopener.

describe('US-046 · safeExternalHref (pur — liste blanche au sink)', () => {
  it('accepte https et renvoie la valeur TELLE QUELLE', () => {
    const url = 'https://contoso.sharepoint.com/sites/SG/brief.docx?web=1#x';
    expect(safeExternalHref(url)).toBe(url);
  });

  it('accepte un chemin UNC local (dev)', () => {
    expect(safeExternalHref('\\\\srv\\SG\\brief.docx')).toBe('\\\\srv\\SG\\brief.docx');
  });

  it('accepte file:// (dev)', () => {
    expect(safeExternalHref('file:///C:/dev/brief.docx')).toBe('file:///C:/dev/brief.docx');
  });

  it('REJETTE les schémas dangereux / hors liste (→ null, jamais de lien actif)', () => {
    for (const bad of [
      'javascript:alert(1)',
      'JavaScript:alert(1)',
      '  javascript:alert(document.cookie)  ',
      'data:text/html,<script>alert(1)</script>',
      'vbscript:msgbox(1)',
      'http://insecure.example/x',
      'ftp://h/x',
      '../secret/brief.docx',
      'C:\\Users\\x\\brief.docx',
    ]) {
      expect(safeExternalHref(bad)).toBeNull();
    }
  });

  it('vide / null → null (champ optionnel)', () => {
    expect(safeExternalHref(null)).toBeNull();
    expect(safeExternalHref(undefined)).toBeNull();
    expect(safeExternalHref('   ')).toBeNull();
  });

  it('caractère de contrôle → null', () => {
    expect(safeExternalHref('https://x/' + String.fromCharCode(7) + 'evil')).toBeNull();
  });
});

describe('US-046 · SafeLink (SSR — rendu sûr)', () => {
  it('rend un https en <a> ouvrable avec rel="noopener noreferrer" et target _blank', () => {
    const html = renderToStaticMarkup(
      <SafeLink href="https://contoso.sharepoint.com/x.docx" label="Ouvrir le fichier source" />,
    );
    expect(html).toContain('href="https://contoso.sharepoint.com/x.docx"');
    expect(html).toContain('rel="noopener noreferrer"');
    expect(html).toContain('target="_blank"');
    expect(html).toContain('Ouvrir le fichier source');
    // nom accessible explicite (jamais « cliquez ici »)
    expect(html.toLowerCase()).not.toContain('cliquez ici');
  });

  it('un lien javascript: N’EST PAS rendu comme lien actif (aucun href, aucun schéma exécutable)', () => {
    const html = renderToStaticMarkup(
      <SafeLink href="javascript:alert(1)" label="Ouvrir le fichier source" />,
    );
    expect(html).not.toContain('<a');
    expect(html).not.toContain('javascript:');
    expect(html).toContain('non affichable');
  });
});
