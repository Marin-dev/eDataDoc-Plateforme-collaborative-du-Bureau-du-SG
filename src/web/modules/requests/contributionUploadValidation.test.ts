// US-032 (R-AUDIT-05) — Pré-validation client des pièces jointes de contribution.
import { describe, expect, it } from 'vitest';
import {
  MAX_CONTRIBUTION_SIZE_BYTES,
  contributionContentType,
  precheckContributionUpload,
} from './contributionUploadValidation';

describe('US-032 · précheck des pièces jointes', () => {
  it('accepte les formats bureautiques annoncés (PDF/DOCX/XLSX/PPTX)', () => {
    for (const [name, ext] of [
      ['note.pdf', '.pdf'],
      ['annexe.docx', '.docx'],
      ['budget.xlsx', '.xlsx'],
      ['support.pptx', '.pptx'],
    ] as const) {
      const r = precheckContributionUpload({ name, size: 1024 });
      expect(r.ok).toBe(true);
      if (r.ok) expect(r.extension).toBe(ext);
    }
  });

  it('refuse un format non autorisé avec un message actionnable (brouillon conservé)', () => {
    const r = precheckContributionUpload({ name: 'malware.exe', size: 1024 });
    expect(r.ok).toBe(false);
    if (!r.ok) {
      expect(r.reason).toBe('type');
      expect(r.message).toContain('Format non autorisé');
    }
  });

  it('refuse un fichier trop volumineux', () => {
    const r = precheckContributionUpload({ name: 'gros.pdf', size: MAX_CONTRIBUTION_SIZE_BYTES + 1 });
    expect(r.ok).toBe(false);
    if (!r.ok) expect(r.reason).toBe('size');
  });

  it('refuse une entrée vide', () => {
    expect(precheckContributionUpload(null).ok).toBe(false);
    expect(precheckContributionUpload({ name: '   ', size: 10 }).ok).toBe(false);
  });

  it('déduit un type MIME logique par extension', () => {
    expect(contributionContentType('.pdf')).toBe('application/pdf');
    expect(contributionContentType('.xlsx')).toContain('spreadsheetml');
  });
});
