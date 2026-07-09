// US-094 (ADR-034) — formatage LISIBLE de la taille d'une pièce jointe (a11y R3 : texte, jamais couleur seule).
import { describe, expect, it } from 'vitest';
import { formatFileSize } from './attachmentView';

describe('US-094 · formatFileSize', () => {
  it('rend les octets bruts sous 1 Ko', () => {
    expect(formatFileSize(512)).toBe('512 o');
    expect(formatFileSize(1)).toBe('1 o');
  });

  it('convertit en Ko / Mo / Go (base 1024, 1 décimale)', () => {
    expect(formatFileSize(2048)).toBe('2 Ko');
    expect(formatFileSize(1536)).toBe('1.5 Ko');
    expect(formatFileSize(1024 * 1024)).toBe('1 Mo');
    expect(formatFileSize(1024 * 1024 * 1024)).toBe('1 Go');
  });

  it('rend « Taille inconnue » pour une taille absente / nulle / négative (défaut serveur 0, réhydratation)', () => {
    expect(formatFileSize(0)).toBe('Taille inconnue');
    expect(formatFileSize(null)).toBe('Taille inconnue');
    expect(formatFileSize(undefined)).toBe('Taille inconnue');
    expect(formatFileSize(-5)).toBe('Taille inconnue');
  });
});
