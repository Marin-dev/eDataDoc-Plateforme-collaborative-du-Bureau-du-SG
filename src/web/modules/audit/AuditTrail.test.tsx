// US-004 — Preuve L3/UI (rendu SSR, react-dom/server) du « Journal d'audit » (consultation, append-only).
// Écran refonte UI (ADR-024) : plus aucun @fluentui à l'exécution — le rendu SSR ne dépend donc plus de
// FluentProvider (calqué sur MissionWorkspace.test.tsx). Cette preuve couvre le FRONT de consultation :
//  (a) MONTAGE (titre + état Chargement / skeleton, jamais un cadre blanc),
//  (b) rendu du tableau append-only en LECTURE SEULE (colonnes Date & heure / Événement / Acteur /
//      Cible / Statut), libellé d'événement FR + canonique EN en title (R4), StatusBadge (jamais
//      couleur seule : point + libellé + title), et ABSENCE de toute affordance d'édition/suppression.
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { AuditTrail, AuditTable } from './AuditTrail';
import type { AuditEventView } from './auditApi';

function render(node: React.ReactNode): string {
  // React échappe l'apostrophe en &#x27; : on la re-décode pour asserter sur le texte lisible.
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const entries: AuditEventView[] = [
  { eventId: 'E-1', eventTypeCode: 'MissionStatusChanged', actorId: 'u-1', actorRole: 'DataDoc', actorDisplayName: 'A. Martin', targetType: 'Mission', targetId: 'M-1', version: null, occurredAt: '2026-07-01T09:00:00Z', recordedAt: '2026-07-01T09:00:01Z', summary: 'Statut mis à jour' },
  { eventId: 'E-2', eventTypeCode: 'ApprovalGranted', actorId: 'u-2', actorRole: 'SG', actorDisplayName: 'B. Durand', targetType: 'FinalDocument', targetId: 'FD-1', version: 'v3', occurredAt: '2026-07-02T11:00:00Z', recordedAt: '2026-07-02T11:00:01Z', summary: 'Approbation' },
];

describe('US-004 · Journal d’audit (SSR, refonte Tailwind/DaisyUI)', () => {
  it('monte le journal (titre + rappel lecture seule + état Chargement / skeleton)', () => {
    const html = render(<AuditTrail />);
    expect(html).toContain("Journal d'audit");
    expect(html).toContain('lang="fr"');
    // Rappel append-only / lecture seule visible d'emblée.
    expect(html).toContain('Lecture seule');
    // Chargement : skeleton (région live), jamais un cadre blanc.
    expect(html).toContain("Chargement du journal d'audit");
    expect(html).toContain('skeleton');
  });

  it('rend le tableau append-only en LECTURE SEULE avec libellés FR + Statut (R4)', () => {
    const html = render(<AuditTable entries={entries} />);
    // Colonnes de la maquette.
    expect(html).toContain('Date &amp; heure');
    expect(html).toContain('Événement');
    expect(html).toContain('Acteur');
    expect(html).toContain('Cible');
    expect(html).toContain('Statut');
    // Ordre anti-chronologique annoncé en <caption>.
    expect(html).toContain('ordre anti-chronologique');
    // Libellés d'événement FR (mapping design-system, jamais recalculés).
    expect(html).toContain('Changement de statut de mission'); // MissionStatusChanged
    expect(html).toContain('Approbation accordée'); // ApprovalGranted
    // Terme canonique EN en title (bilingue DEC-0021).
    expect(html).toContain('title="Mission status changed"');
    // Acteur : nominatif minimal + rôle.
    expect(html).toContain('A. Martin');
    expect(html).toContain('DataDoc');
    // Cible + version tracée.
    expect(html).toContain('v3');
    // StatusBadge : jamais couleur seule (classe .badge + libellé + title EN).
    expect(html).toContain('badge');
    expect(html).toContain('Approuvé');
    expect(html).toContain('title="Approved"');
  });

  it('n’expose AUCUNE affordance d’édition ni de suppression (append-only, invariant BC-10)', () => {
    const html = render(<AuditTable entries={entries} />).toLowerCase();
    // Aucun bouton dans le tableau ; aucune action mutante.
    expect(html).not.toContain('<button');
    expect(html).not.toContain('modifier');
    expect(html).not.toContain('supprimer');
    expect(html).not.toContain('archiver');
  });
});
