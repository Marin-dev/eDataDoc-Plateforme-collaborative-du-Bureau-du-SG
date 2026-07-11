// US-041 — L2 : logique PURE d'ordonnancement des sections (sélection ordonnée + monter/descendre).
import { describe, expect, it } from 'vitest';
import { moveItem, toggleSelection } from './assemblyOrder';

describe('US-041 · assemblyOrder (pur)', () => {
  it('toggleSelection ajoute à la fin en préservant l’ordre existant', () => {
    expect(toggleSelection([], 'a')).toEqual(['a']);
    expect(toggleSelection(['a', 'b'], 'c')).toEqual(['a', 'b', 'c']);
  });

  it('toggleSelection retire un identifiant déjà présent (autres inchangés)', () => {
    expect(toggleSelection(['a', 'b', 'c'], 'b')).toEqual(['a', 'c']);
  });

  it('moveItem monte une section (dir=-1)', () => {
    expect(moveItem(['a', 'b', 'c'], 1, -1)).toEqual(['b', 'a', 'c']);
  });

  it('moveItem descend une section (dir=+1)', () => {
    expect(moveItem(['a', 'b', 'c'], 1, 1)).toEqual(['a', 'c', 'b']);
  });

  it('moveItem est un no-op sûr aux bornes (premier ↑ / dernier ↓)', () => {
    expect(moveItem(['a', 'b', 'c'], 0, -1)).toEqual(['a', 'b', 'c']);
    expect(moveItem(['a', 'b', 'c'], 2, 1)).toEqual(['a', 'b', 'c']);
  });

  it('moveItem renvoie toujours un NOUVEAU tableau (immutabilité)', () => {
    const src = ['a', 'b'];
    expect(moveItem(src, 0, 1)).not.toBe(src);
    expect(src).toEqual(['a', 'b']); // source non mutée
  });
});
