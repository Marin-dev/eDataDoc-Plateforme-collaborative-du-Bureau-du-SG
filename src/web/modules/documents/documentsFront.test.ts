import { describe, expect, it } from 'vitest';
import {
  ACCEPTED_EXTENSIONS,
  ACCEPT_ATTRIBUTE,
  MAX_SIZE_BYTES,
  contentTypeForExtension,
  precheckUpload,
} from './documentsUploadValidation';
import { documentsIssue } from './documentsMessages';
import { groupingLabels, documentTypeLabels } from './documentsLabels';

// Preuve L3 / contrat exécutée (vitest node) des comportements FRONT ajoutés en Tranche F2 :
// US-041 (choix du regroupement) et US-042 (pré-validation d'upload + mapping des issues serveur).
// Ces assertions MIROITENT les critères d'acceptation Gherkin ; l'autorité reste serveur.

describe('US-042 — pré-validation client de l’upload (miroir serveur)', () => {
  it('accepte un .docx sous la taille max', () => {
    const r = precheckUpload({ name: 'briefing.docx', size: 2048 });
    expect(r.ok).toBe(true);
  });

  it('rejette un type non autorisé (.exe déguisé) avec message clair sans jargon', () => {
    const r = precheckUpload({ name: 'macro.exe', size: 2048 });
    expect(r.ok).toBe(false);
    if (r.ok === false) {
      expect(r.reason).toBe('type');
      expect(r.message).toContain('Format non autorisé');
    }
  });

  it('rejette un fichier au-delà du plafond de taille avant tout appel', () => {
    const r = precheckUpload({ name: 'gros.pdf', size: MAX_SIZE_BYTES + 1 });
    expect(r.ok).toBe(false);
    if (r.ok === false) expect(r.reason).toBe('size');
  });

  it('rejette l’absence de fichier', () => {
    expect(precheckUpload(null).ok).toBe(false);
    expect(precheckUpload({ name: '   ', size: 10 }).ok).toBe(false);
  });

  it('déclare des extensions et un plafond alignés sur la politique serveur MVP', () => {
    expect([...ACCEPTED_EXTENSIONS]).toEqual(['.docx', '.doc', '.pdf']);
    expect(ACCEPT_ATTRIBUTE).toBe('.docx,.doc,.pdf');
    expect(MAX_SIZE_BYTES).toBe(50 * 1024 * 1024);
  });

  it('déduit un type MIME logique par extension', () => {
    expect(contentTypeForExtension('.pdf')).toBe('application/pdf');
    expect(contentTypeForExtension('.docx')).toContain('wordprocessingml');
    expect(contentTypeForExtension('.xyz')).toBe('application/octet-stream');
  });
});

describe('BC-04 — mapping des issues serveur → message UX FR', () => {
  it('rend forbidden ET notfound de façon INDISTINGUABLE (non-divulgation)', () => {
    const forbidden = documentsIssue({ kind: 'forbidden' });
    const notfound = documentsIssue({ kind: 'notfound' });
    expect(forbidden).toEqual(notfound);
    expect(forbidden.intent).toBe('denied');
    expect(forbidden.retryable).toBe(false);
  });

  it('rend un conflit (version figée/plus récente) non-réessayable', () => {
    const r = documentsIssue({ kind: 'conflict', message: 'Une version plus récente existe' });
    expect(r.retryable).toBe(false);
    expect(r.message).toContain('plus récente');
  });

  it('rend une indisponibilité réessayable en conservant la sélection', () => {
    const r = documentsIssue({ kind: 'unavailable' });
    expect(r.retryable).toBe(true);
    expect(r.message).toContain('conservée');
  });

  it('rend une erreur générique réessayable', () => {
    expect(documentsIssue({ kind: 'error' }).retryable).toBe(true);
  });
});

describe('US-041 — options de regroupement et de type disponibles', () => {
  it('expose les 4 regroupements du domaine (VO Grouping)', () => {
    expect(Object.keys(groupingLabels).sort()).toEqual(
      ['ByDepartment', 'ByKeyTopic', 'ByMeeting', 'ByType'].sort(),
    );
  });

  it('expose les 7 Document Types couverts au MVP', () => {
    expect(Object.keys(documentTypeLabels)).toHaveLength(7);
  });
});
