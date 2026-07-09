// US-008 — Table d'accès rôle → route (miroir front) : filtrage par rôle + invariant « zéro cul-de-sac ».
import { describe, expect, it } from 'vitest';
import { allowedRoutes, isRouteAllowed } from './routeAccess';
import type { PersonaCode } from './ProfileContext';
import { homeRoleContentForPersona } from '../../modules/home/homeContent';

const PERSONAS: PersonaCode[] = ['P01', 'P02', 'P03', 'P04', 'P05', 'P06', 'P07'];

describe('US-008 · isRouteAllowed — filtrage par rôle (masquer, pas griser)', () => {
  it('corrige le défaut : P01/P02/P06 ne voient plus « Request Centre » ni « Suivi des demandes »', () => {
    for (const code of ['P01', 'P02', 'P06'] as PersonaCode[]) {
      expect(isRouteAllowed(code, '/request-centre'), `${code} /request-centre`).toBe(false);
      expect(isRouteAllowed(code, '/suivi-demandes'), `${code} /suivi-demandes`).toBe(false);
    }
  });

  it('P04 voit « Request Centre » (sa porte d’entrée) ; P03/P05 voient « Suivi des demandes »', () => {
    expect(isRouteAllowed('P04', '/request-centre')).toBe(true);
    expect(isRouteAllowed('P03', '/suivi-demandes')).toBe(true);
    expect(isRouteAllowed('P05', '/suivi-demandes')).toBe(true);
  });

  it('/audit et /administration restent réservés à P07', () => {
    for (const code of PERSONAS) {
      const expected = code === 'P07';
      expect(isRouteAllowed(code, '/audit')).toBe(expected);
      expect(isRouteAllowed(code, '/administration')).toBe(expected);
    }
  });

  it('les routes publiques (/, /calendrier, /recherche, /notifications) sont ouvertes à tous', () => {
    for (const code of PERSONAS) {
      for (const route of ['/', '/calendrier', '/recherche', '/notifications']) {
        expect(isRouteAllowed(code, route), `${code} ${route}`).toBe(true);
      }
    }
  });

  it('une route profonde non déclarée est autorisée côté UI (garde réelle = API serveur)', () => {
    expect(isRouteAllowed('P02', '/missions/abc')).toBe(true);
    expect(isRouteAllowed('P04', '/request-centre/DRAFT-1')).toBe(true);
  });
});

describe('US-008 · zéro cul-de-sac — l’accueil ne propose que des routes ouvertes au rôle', () => {
  for (const code of PERSONAS) {
    it(`${code} : chaque raccourci et le CTA principal pointent une route autorisée`, () => {
      const content = homeRoleContentForPersona(code);
      for (const s of content.shortcuts) {
        expect(isRouteAllowed(code, s.path), `${code} raccourci ${s.path}`).toBe(true);
      }
      if (content.primaryCta) {
        expect(isRouteAllowed(code, content.primaryCta.path), `${code} CTA ${content.primaryCta.path}`).toBe(true);
      }
    });
  }

  it('allowedRoutes(P02) ne contient ni /request-centre ni /suivi-demandes', () => {
    const routes = allowedRoutes('P02');
    expect(routes).not.toContain('/request-centre');
    expect(routes).not.toContain('/suivi-demandes');
    expect(routes).toContain('/invitations');
  });
});
