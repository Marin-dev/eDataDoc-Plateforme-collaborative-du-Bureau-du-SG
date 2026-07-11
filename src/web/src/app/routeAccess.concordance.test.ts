// ================================================================================================
//  US-008 / ADR-032 — LOCK de concordance front ⇄ serveur de la table d'accès rôle → route.
//
//  POURQUOI (RT-RP-01) : la visibilité de nav vit en DEUX exemplaires — le miroir front (routeAccess.ts)
//  et la table serveur (RouteAccessMap.Default, dérivée de AuthorizationMatrix.Default). Rien n'empêche,
//  sans lock, une DÉRIVE silencieuse (un droit changé côté serveur, un profil qui reverrait une porte qui
//  claque, ou l'inverse : une rubrique masquée à tort). Ce test VERROUILLE l'égalité de façon EXÉCUTABLE et
//  déterministe, SANS nouvelle librairie (calqué sur frontBackConcordance.test.ts) : il IMPORTE la
//  projection front `allowedRoutes()` et la RECALCULE depuis les SOURCES C# (RouteAccessMap.cs +
//  AuthorizationMatrix.cs), puis exige, pour chaque persona P01..P07, l'égalité stricte des routes visibles.
//
//  PORTÉE : la table rôle → route (routeKeys) ET sa dérivation depuis la matrice (role × action). Toute
//  modification d'un côté (matrice, table serveur, miroir front) sans l'autre casse ce test.
// ================================================================================================
import { describe, expect, it } from 'vitest';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, resolve } from 'node:path';
import { allowedRoutes } from './routeAccess';
import type { PersonaCode } from './ProfileContext';

const here = dirname(fileURLToPath(import.meta.url));
// src/web/src/app -> racine dépôt (../../../../) puis src/Access/…
const repoRoot = resolve(here, '..', '..', '..', '..');
const accessAppDir = resolve(repoRoot, 'src', 'Access', 'Edatadoc.Access', 'Application');
const routeMapCs = readFileSync(resolve(accessAppDir, 'RouteAccessMap.cs'), 'utf8');
const matrixCs = readFileSync(resolve(accessAppDir, 'AuthorizationMatrix.cs'), 'utf8');

/** Retire les commentaires ligne `//…` et bloc pour ne pas capter des exemples/prose (parens d'un commentaire). */
function stripComments(src: string): string {
  return src.replace(/\/\*[\s\S]*?\*\//g, '').replace(/(^|[^:])\/\/.*$/gm, '$1');
}

const PERSONAS: PersonaCode[] = ['P01', 'P02', 'P03', 'P04', 'P05', 'P06', 'P07'];

/** Nom d'enum Role (« P03_DSG ») → code persona (« P03 »). */
const personaOfRole = (roleName: string): string => roleName.split('_')[0];

interface ServerRule {
  routeKey: string;
  actions: string[]; // AnyOf (noms d'AccessAction)
  roles: string[]; // Roles explicites (noms d'enum Role)
  public: boolean;
}

/** Parse RouteAccessMap.cs → règles serveur (Public / Cap(actions) / RolesOnly(roles)). */
function parseServerRules(src: string): ServerRule[] {
  const clean = stripComments(src);
  const rules: ServerRule[] = [];
  // On ne lit QUE les invocations des builders locaux (Public/Cap/RolesOnly) — pas la déclaration des records.
  for (const m of clean.matchAll(/\bPublic\("([^"]+)"\)/g)) {
    rules.push({ routeKey: m[1], actions: [], roles: [], public: true });
  }
  for (const m of clean.matchAll(/\bCap\("([^"]+)"((?:\s*,\s*AccessAction\.\w+)+)\)/g)) {
    const actions = [...m[2].matchAll(/AccessAction\.(\w+)/g)].map((a) => a[1]);
    rules.push({ routeKey: m[1], actions, roles: [], public: false });
  }
  for (const m of clean.matchAll(/\bRolesOnly\("([^"]+)"((?:\s*,\s*Role\.\w+)+)\)/g)) {
    const roles = [...m[2].matchAll(/Role\.(\w+)/g)].map((r) => r[1]);
    rules.push({ routeKey: m[1], actions: [], roles, public: false });
  }
  return rules;
}

/** Parse AuthorizationMatrix.Default() → code persona → ensemble d'AccessAction permises. */
function parseMatrix(src: string): Record<string, Set<string>> {
  const clean = stripComments(src);
  const byPersona: Record<string, Set<string>> = {};
  for (const m of clean.matchAll(/\[Role\.(\w+)\]\s*=\s*Set\(([^)]*)\)/g)) {
    const persona = personaOfRole(m[1]);
    const actions = [...m[2].matchAll(/AccessAction\.(\w+)/g)].map((a) => a[1]);
    byPersona[persona] = new Set(actions);
  }
  return byPersona;
}

const serverRules = parseServerRules(routeMapCs);
const matrix = parseMatrix(matrixCs);

/** Recalcule, DEPUIS LES SOURCES C#, les routes visibles pour un persona (même règle que RouteAccessMap). */
function serverAllowed(code: PersonaCode): string[] {
  const actions = matrix[code] ?? new Set<string>();
  return serverRules
    .filter(
      (r) =>
        r.public ||
        r.roles.some((rn) => personaOfRole(rn) === code) ||
        r.actions.some((a) => actions.has(a)),
    )
    .map((r) => r.routeKey)
    .sort();
}

describe('US-008 · Lock de concordance front ⇄ serveur (table rôle → route)', () => {
  it('garde-fou de parsing : les sources C# sont bien lues', () => {
    expect(serverRules.length, 'RouteAccessMap.cs : règles détectées').toBeGreaterThanOrEqual(11);
    expect(Object.keys(matrix).sort(), 'AuthorizationMatrix.cs : 7 rôles').toEqual(PERSONAS);
  });

  for (const code of PERSONAS) {
    it(`${code} — routeAccess.ts (front) == RouteAccessMap+matrice (serveur)`, () => {
      const front = allowedRoutes(code).sort();
      const server = serverAllowed(code);
      expect(front, `dérive UI ⇄ serveur pour ${code}`).toEqual(server);
    });
  }

  it('le défaut corrigé est verrouillé côté serveur : /request-centre = {P04} uniquement', () => {
    const rule = serverRules.find((r) => r.routeKey === '/request-centre');
    expect(rule?.actions).toContain('SubmitContribution');
    for (const code of ['P01', 'P02', 'P03', 'P05', 'P06', 'P07'] as PersonaCode[]) {
      expect(serverAllowed(code), `${code} ne doit pas voir /request-centre`).not.toContain('/request-centre');
    }
    expect(serverAllowed('P04')).toContain('/request-centre');
  });
});
