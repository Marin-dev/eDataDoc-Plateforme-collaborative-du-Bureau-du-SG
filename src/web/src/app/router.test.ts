import { describe, expect, it } from 'vitest';
import { matchPath } from './router';

describe('matchPath', () => {
  it('matche un segment statique', () => {
    expect(matchPath('/calendrier', '/calendrier')).toEqual({});
  });

  it('rejette un chemin de longueur différente', () => {
    expect(matchPath('/missions/:id', '/missions')).toBeNull();
    expect(matchPath('/missions', '/missions/abc')).toBeNull();
  });

  it('extrait un paramètre simple', () => {
    expect(matchPath('/missions/:id', '/missions/M-42')).toEqual({ id: 'M-42' });
  });

  it('extrait plusieurs paramètres', () => {
    expect(
      matchPath('/missions/:id/documents/:docId/signoff', '/missions/M-1/documents/D-9/signoff'),
    ).toEqual({ id: 'M-1', docId: 'D-9' });
  });

  it('décode les paramètres encodés', () => {
    expect(matchPath('/request-centre/:id', '/request-centre/a%20b')).toEqual({ id: 'a b' });
  });

  it('ne matche pas un segment statique différent', () => {
    expect(matchPath('/recherche', '/knowledge-centre')).toBeNull();
  });
});
