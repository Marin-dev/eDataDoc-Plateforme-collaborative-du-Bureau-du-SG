// US-010 / US-013 — Preuve L3/UI (rendu SSR, react-dom/server) du « Calendrier des missions ».
// Écran refondu (ADR-024) : plus aucun @fluentui à l'exécution — le rendu SSR ne dépend plus de
// FluentProvider. Prouve (a) le MONTAGE (titre + état Chargement) et (b) le rendu nominal de la liste
// avec statut de décision doublé d'un libellé (R3) et marqueur de confidentialité (US-013). Le
// cloisonnement RÉEL est garanti serveur (un engagement hors périmètre n'est jamais reçu, pas de
// grisage) : le composant n'affiche que ce que l'API a autorisé.
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { MissionsCalendar, CalendarList } from './MissionsCalendar';
import type { CalendarApi, CalendarWindow, EngagementCalendarItem } from './calendarApi';
import { makeEngagementApi } from './_fakes';

function render(node: React.ReactNode): string {
  // React échappe l'apostrophe en &#x27; : on la re-décode pour asserter sur le texte lisible.
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

function makeCalendarApi(overrides: Partial<CalendarApi> = {}): CalendarApi {
  return {
    getCalendar: () => Promise.resolve({ kind: 'ok', items: [] }),
    search: () => Promise.resolve({ kind: 'ok', items: [] }),
    ...overrides,
  };
}

const window: CalendarWindow = { from: '2026-08-01T00:00:00Z', to: '2026-08-31T00:00:00Z' };

const items: EngagementCalendarItem[] = [
  // Engagement AVEC mission provisionnée (missionId) → la ligne ouvre l'espace mission (US-021).
  { engagementId: 'ENG-1', missionId: 'MIS-0001', title: 'Sommet économique régional', type: 'HighLevelEvent', start: '2026-08-02T09:00:00Z', end: '2026-08-02T18:00:00Z', decisionStatus: 'Approved', confidentiality: 'PublicInternal', meetingCount: 2 },
  // Engagement SANS mission provisionnée → la ligne route vers l'espace engagement (US-012), pas de dead-end.
  { engagementId: 'ENG-2', title: 'Entretien bilatéral', type: 'Meeting', start: '2026-08-05T10:00:00Z', end: '2026-08-05T11:00:00Z', decisionStatus: 'Pending', confidentiality: 'HighlyConfidential', meetingCount: 0 },
];

describe('US-010/013 · Calendrier des missions (SSR)', () => {
  it('monte le calendrier (titre + état Chargement)', () => {
    const html = render(<MissionsCalendar api={makeCalendarApi()} window={window} />);
    expect(html).toContain('Calendrier des missions');
    expect(html).toContain('Chargement du calendrier');
  });

  it('rend la FilterBar (type d’engagement + niveau de confidentialité) — US-010, R-AUDIT-09', () => {
    const html = render(<MissionsCalendar api={makeCalendarApi()} window={window} />);
    // Contrôles de filtre présents (rechargement serveur au changement), libellés bilingues.
    expect(html).toContain('Filtrer le calendrier');
    expect(html).toContain("Filtrer par type d'engagement (Engagement type)");
    expect(html).toContain('Filtrer par niveau de confidentialité (Confidentiality level)');
    // Options d'ensembles fermés du design-system.
    expect(html).toContain('Tous les types');
    expect(html).toContain('Tous les niveaux');
    expect(html).toContain('Confidentiel (C2)');
  });

  it('rend la facette « Cycle de vie » (Invitation / Mission) — ADR-035, affinage front présentationnel', () => {
    const html = render(<MissionsCalendar api={makeCalendarApi()} window={window} />);
    // Nouvelle facette, orthogonale à « Type » (Nature). Libellés bilingues (planningLabels, R4).
    expect(html).toContain("Filtrer par cycle de vie de l'engagement (Engagement lifecycle)");
    expect(html).toContain('Tous les cycles');
    expect(html).toContain('Invitation (à décider)');
    expect(html).toContain('Mission (provisionnée)');
  });

  it('mission-chapeau : ligne mission avec réunions → bouton de dépliage (aria-expanded/aria-controls) ; sans mission → pas de dépliage (ADR-035, R3)', () => {
    // engagementApi fourni → le drill-down est disponible. ENG-1 = mission (missionId) + meetingCount 2 → dépliable.
    const html = render(<CalendarList items={items} onOpenRow={() => {}} engagementApi={makeEngagementApi()} />);
    expect(html).toContain('aria-expanded="false"');
    expect(html).toContain('aria-controls="meetings-ENG-1"');
    expect(html).toContain('Afficher les 2 réunions : Sommet économique régional');
    // ENG-2 n'a pas de mission provisionnée → aucun bouton de dépliage pour cette ligne.
    expect(html).not.toContain('aria-controls="meetings-ENG-2"');
    // Le drill-down effectif (chargement des réunions enfants au clic) est prouvé au runtime/e2e.
  });

  it('sans engagementApi : aucune ligne n’est dépliable (rétro-compatibilité)', () => {
    const html = render(<CalendarList items={items} onOpenRow={() => {}} />);
    expect(html).not.toContain('aria-controls="meetings-ENG-1"');
  });

  it('rend les engagements visibles : statut doublé d’un libellé + marqueur de confidentialité (US-013)', () => {
    const html = render(<CalendarList items={items} />);
    expect(html).toContain('Sommet économique régional');
    expect(html).toContain('Entretien bilatéral');
    expect(html).toContain('Engagée'); // décision Approved (libellé FR, jamais couleur seule)
    expect(html).toContain('À décider'); // décision Pending
    expect(html).toContain('Fortement confidentiel'); // marqueur C3 (US-013)
  });

  it('sans onOpenRow : lignes en lecture seule (aucun role=link) — rétro-compatibilité (R-G6-RUNBOOK-02)', () => {
    const html = render(<CalendarList items={items} />);
    expect(html).not.toContain('role="link"');
    expect(html).not.toContain("Ouvrir l'espace mission");
  });

  it('avec onOpenRow : ligne AVEC mission → « Ouvrir l\'espace mission » ; ligne SANS mission → « Ouvrir l\'invitation » (R2/R3, correctif T-046)', () => {
    const html = render(<CalendarList items={items} onOpenRow={() => {}} />);
    // Chaque ligne devient un lien opérable au clavier, avec un nom accessible explicite (R3).
    expect(html).toContain('role="link"');
    expect(html).toContain('tabindex="0"');
    // ENG-1 a une mission provisionnée → ouvre l'espace mission (US-021).
    expect(html).toContain("Ouvrir l'espace mission : Sommet économique régional");
    // ENG-2 n'a PAS de mission → route vers l'espace engagement (US-012), jamais un cul-de-sac (R2).
    expect(html).toContain("Ouvrir l'invitation : Entretien bilatéral");
    expect(html).not.toContain("Ouvrir l'espace mission : Entretien bilatéral");
  });

  it('le lien porte l\'engagementId en clé et distingue mission vs invitation (le routage réel est prouvé en e2e)', () => {
    // Le rendu SSR ne dispatche pas d'évènement : on vérifie ici le contrat visible (deux intentions de
    // lien distinctes selon la présence de missionId). Le routage effectif mission↔engagement est prouvé
    // par pilote-mission.e2e.ts contre le back réel.
    const html = render(<CalendarList items={items} onOpenRow={() => {}} />);
    expect(items[0].missionId).toBe('MIS-0001'); // ligne avec mission
    expect(items[1].missionId).toBeUndefined(); // ligne sans mission
    expect(html).toContain("Ouvrir l'espace mission : Sommet économique régional");
    expect(html).toContain("Ouvrir l'invitation : Entretien bilatéral");
  });
});
