// ================================================================================================
//  T-006-F3 — Lock AUTOMATISÉ de concordance chemin/verbe front <-> back (anti-régression R-G6-E2E-AUTO)
//
//  POURQUOI : T-006 (@developpeur) a réaligné 15 adresses désalignées (R-G5-07 → resolved) et l'a
//  prouvé par `curl` MANUEL contre le host + rendu SSR (T-004/T-005). Rien n'empêchait, jusqu'ici, une
//  RÉGRESSION silencieuse : un renommage de route back (ou de chemin front) rouvrirait un 404 sans qu'aucun
//  test ne le détecte. Ce test VERROUILLE la concordance de façon EXÉCUTABLE et déterministe.
//
//  DOCTRINE (ADR-017, DEC-0096) : « dépendance minimale ». Le E2E NAVIGATEUR (Playwright/Cypress) reste
//  ÉCARTÉ au MVP (lib non approuvée, pas de runner CI — Q-0035) ; sa réintroduction est une décision de
//  librairie ouverte à @architecte-technique. En attendant, ce lock atteint le PLANCHER de R-G6-E2E-AUTO
//  — « verrouiller la concordance chemin/verbe front<->back » — SANS nouvelle lib : il lit les SOURCES
//  (clients HTTP front `*Api.ts` + surface montée du host `Endpoints/*.cs` + `Program.cs`) et vérifie que :
//    (1) chaque appel des écrans RÉALIGNÉS pointe une route back RÉELLEMENT MONTÉE (verbe + chemin) ;
//    (2) AUCUNE adresse front n'est orpheline (invariant « 0 DÉSALIGNÉ » du rapport d'alignement) ;
//    (3) chaque groupe d'endpoints est bien monté dans `Program.cs` (pas de route définie mais non exposée
//        — la cause racine des 404 audit/notifications/recherche corrigés en T-006).
//
//  PORTÉE : concordance d'ADRESSE (verbe + chemin normalisé). La concordance de DTO reste garantie par le
//  typage TS strict des `*Api.ts` (tsc 0 erreur) + les records « miroir » côté host, et par le smoke live
//  QA (vague1-ecrans-restants-preuves-l3.md / rapport-alignement-api.md §5).
// ================================================================================================
import { describe, expect, it } from 'vitest';
import { readFileSync, readdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join, resolve } from 'node:path';

const here = dirname(fileURLToPath(import.meta.url));
const modulesDir = resolve(here, '..');
const hostDir = resolve(here, '..', '..', '..', 'Host', 'EDataDoc.Api');
const endpointsDir = join(hostDir, 'Endpoints');
const programCs = readFileSync(join(hostDir, 'Program.cs'), 'utf8');

/** Retire les commentaires ligne `//…` et bloc `/* … *​/` pour ne pas capter des exemples de routes en prose. */
function stripComments(src: string): string {
  return src.replace(/\/\*[\s\S]*?\*\//g, '').replace(/(^|[^:])\/\/.*$/gm, '$1');
}

/** Remplace toute interpolation `${…}` (même imbriquée simple) par le placeholder de paramètre `{}`. */
function collapseInterpolations(src: string): string {
  let prev = '';
  let out = src;
  while (out !== prev) {
    prev = out;
    out = out.replace(/\$\{[^{}]*\}/g, '{}');
  }
  return out;
}

/** Normalise un chemin : coupe la query, remplace tout paramètre (`{param}`, `:param`) par `{}`. */
function normalizePath(p: string): string {
  let out = p.split('?')[0].trim();
  out = out.replace(/\{[^}/]+\}/g, '{}').replace(/:[A-Za-z0-9_]+/g, '{}');
  if (out.length > 1 && out.endsWith('/')) out = out.slice(0, -1);
  return out;
}

/** Extrait les chemins `/api/v1/…` réellement appelés dans un fichier client front (hors commentaires). */
function extractFrontPaths(src: string): Set<string> {
  const clean = collapseInterpolations(stripComments(src));
  const paths = new Set<string>();
  // Après effondrement des `${…}`, un chemin est une suite de segments alphanum / `{}` (query exclue).
  const re = /\/api\/v1(?:\/(?:\{\}|[A-Za-z0-9._-]+))*/g;
  for (const m of clean.matchAll(re)) paths.add(normalizePath(m[0]));
  return paths;
}

/** Liste tous les clients HTTP front `*Api.ts` sous modules/. */
function frontApiFiles(): string[] {
  const files: string[] = [];
  for (const entry of readdirSync(modulesDir, { withFileTypes: true, recursive: true })) {
    if (entry.isFile() && entry.name.endsWith('Api.ts')) {
      // `parentPath` (Node ≥ 20.12) ou fallback `path`.
      const parent = (entry as unknown as { parentPath?: string; path?: string }).parentPath
        ?? (entry as unknown as { path: string }).path;
      files.push(join(parent, entry.name));
    }
  }
  return files;
}

interface BackRoute { verb: string; path: string; file: string; }

/** Parcourt les Endpoints/*.cs : préfixe `MapGroup("…")` + chaque `Map{Verb}("route")`. */
function backRoutes(): BackRoute[] {
  const routes: BackRoute[] = [];
  for (const name of readdirSync(endpointsDir)) {
    if (!name.endsWith('.cs')) continue;
    const src = stripComments(readFileSync(join(endpointsDir, name), 'utf8'));
    const group = src.match(/MapGroup\("([^"]*)"\)/);
    const prefix = group ? group[1] : '';
    for (const m of src.matchAll(/Map(Get|Post|Put|Delete)\("([^"]*)"/g)) {
      routes.push({ verb: m[1].toUpperCase(), path: normalizePath(prefix + m[2]), file: name });
    }
  }
  return routes;
}

/** Nom de l'extension `MapXxxApi` déclarée dans chaque fichier d'endpoints (pour vérifier le montage). */
function endpointExtensions(): { name: string; file: string }[] {
  const exts: { name: string; file: string }[] = [];
  for (const name of readdirSync(endpointsDir)) {
    if (!name.endsWith('.cs')) continue;
    const src = readFileSync(join(endpointsDir, name), 'utf8');
    for (const m of src.matchAll(/public static IEndpointRouteBuilder (Map\w+)\(this IEndpointRouteBuilder/g)) {
      exts.push({ name: m[1], file: name });
    }
  }
  return exts;
}

// ---- Manifeste figé : les appels des écrans RÉALIGNÉS par T-006 (T-006 scope explicite). ------------
// Source de vérité = rapport-alignement-api.md (15 désalignements corrigés). Toute dérive d'un côté OU de
// l'autre casse ce test.
interface ManifestEntry { screen: string; us: string; verb: string; path: string; apiFile: string; }
const REALIGNED: ManifestEntry[] = [
  { screen: 'Calendrier', us: 'US-010/013', verb: 'GET', path: '/api/v1/calendar', apiFile: 'planning/calendarApi.ts' },
  { screen: 'Calendrier (recherche)', us: 'US-010', verb: 'GET', path: '/api/v1/calendar/search', apiFile: 'planning/calendarApi.ts' },
  { screen: 'Créer mission', us: 'US-020', verb: 'POST', path: '/api/v1/missions', apiFile: 'mission/missionApi.ts' },
  { screen: 'Espace mission', us: 'US-021', verb: 'GET', path: '/api/v1/missions/{}', apiFile: 'mission/missionApi.ts' },
  { screen: 'Espace mission (cycle de vie)', us: 'US-021', verb: 'POST', path: '/api/v1/missions/{}/status', apiFile: 'mission/missionApi.ts' },
  { screen: 'Espace mission (logistique)', us: 'US-022', verb: 'POST', path: '/api/v1/missions/{}/logistics', apiFile: 'mission/missionApi.ts' },
  { screen: 'Consultation SG', us: 'US-060', verb: 'GET', path: '/api/v1/sg/missions', apiFile: 'mission/missionApi.ts' },
  { screen: 'Consultation SG (aperçu doc)', us: 'US-060', verb: 'GET', path: '/api/v1/sg/missions/{}/documents/{}', apiFile: 'mission/missionApi.ts' },
  { screen: 'Consultation SG (revalidation)', us: 'US-062', verb: 'POST', path: '/api/v1/sg/missions/{}/revalidate', apiFile: 'mission/missionApi.ts' },
  { screen: 'Sign-off (état)', us: 'US-051', verb: 'GET', path: '/api/v1/signoffs/{}', apiFile: 'signoff/signoffApi.ts' },
  { screen: 'Sign-off (décision)', us: 'US-051', verb: 'POST', path: '/api/v1/signoffs/{}/decisions', apiFile: 'signoff/signoffApi.ts' },
  { screen: 'Journal d’audit', us: 'US-004', verb: 'GET', path: '/api/v1/audit', apiFile: 'audit/auditApi.ts' },
  { screen: 'Notifications', us: 'US-005/037', verb: 'GET', path: '/api/v1/notifications', apiFile: 'notifications/notificationsApi.ts' },
  { screen: 'Notifications (accusé lu)', us: 'US-037', verb: 'POST', path: '/api/v1/notifications/{}/read', apiFile: 'notifications/notificationsApi.ts' },
  { screen: 'Recherche', us: 'US-080', verb: 'GET', path: '/api/v1/search', apiFile: 'search/searchApi.ts' },
];

const routes = backRoutes();
const backSet = new Set(routes.map((r) => `${r.verb} ${r.path}`));
const backPathSet = new Set(routes.map((r) => r.path));

describe('T-006-F3 · Concordance front↔back des écrans réalignés (verbe + chemin, routes MONTÉES)', () => {
  it('la surface back montée est non vide (garde-fou du parsing)', () => {
    expect(routes.length).toBeGreaterThan(30);
  });

  for (const e of REALIGNED) {
    it(`${e.screen} (${e.us}) — le front appelle ${e.verb} ${e.path} et le back le sert`, () => {
      // (1) Côté FRONT : le client d'écran émet bien cette adresse (détecte une dérive du chemin front).
      const frontPaths = extractFrontPaths(readFileSync(join(modulesDir, e.apiFile), 'utf8'));
      expect(frontPaths, `${e.apiFile} devrait appeler ${e.path}`).toContain(e.path);
      // (2) Côté BACK : une route MONTÉE concorde (verbe + chemin) — détecte 404 / renommage / démontage.
      expect(backSet, `route back manquante pour ${e.verb} ${e.path}`).toContain(`${e.verb} ${e.path}`);
    });
  }
});

describe('T-006-F3 · Invariant « 0 adresse front orpheline » (toute la surface, pas seulement les réalignées)', () => {
  const apiFiles = frontApiFiles();

  it('découvre les 12 clients HTTP front', () => {
    expect(apiFiles.length).toBeGreaterThanOrEqual(12);
  });

  // Une adresse front est valide si une route back MONTÉE lui correspond exactement, OU si c'est un
  // base-path builder (`report(id)` = `/api/v1/reports/{}`) préfixe d'une route montée (`…/{}/publish`).
  const isServed = (p: string) => backPathSet.has(p) || [...backPathSet].some((b) => b.startsWith(`${p}/`));

  for (const file of frontApiFiles()) {
    const rel = file.slice(modulesDir.length + 1).replace(/\\/g, '/');
    it(`${rel} — aucune adresse /api/v1 sans route back montée`, () => {
      const orphans = [...extractFrontPaths(readFileSync(file, 'utf8'))].filter((p) => !isServed(p));
      expect(orphans, `adresses orphelines dans ${rel}`).toEqual([]);
    });
  }
});

describe('T-006-F3 · Chaque groupe d’endpoints est MONTÉ dans Program.cs (cause racine des 404 T-006)', () => {
  for (const ext of endpointExtensions()) {
    it(`${ext.file} → ${ext.name}() est appelé dans Program.cs`, () => {
      expect(programCs, `${ext.name}() n’est pas monté dans Program.cs`).toContain(`.${ext.name}(`);
    });
  }
});
