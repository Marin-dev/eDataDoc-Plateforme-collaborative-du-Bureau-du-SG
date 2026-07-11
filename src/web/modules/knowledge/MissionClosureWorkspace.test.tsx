// US-070/071/072/073 — Preuve L3/UI (rendu SSR) de l'écran de clôture : montage (état Chargement), état Vide
// des décisions, capture rendue pour un rôle habilité, trace auteur/date (R-DEC-01), aperçu du rapport enrichi,
// contrôle de publication RÉSERVÉ P07 (R5 : NON rendu sinon), garde d'archivage (report requis) et état archivé.
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { ClosureBody, MissionClosureWorkspace, type ClosureCapabilities } from './MissionClosureWorkspace';
import { emptyReport, enrichedReport, makeKnowledgeApi, sampleArchive, sampleDecision } from './_fakes';
import type { ClosureBodyProps } from './MissionClosureWorkspace';

function render(node: React.ReactNode): string {
  // REFONTE UI (ADR-024) : plus de FluentProvider ; l'apostrophe échappée est re-décodée pour les assertions.
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const caps = (over: Partial<ClosureCapabilities> = {}): ClosureCapabilities => ({
  canCapture: false,
  canEnrich: false,
  canPublish: false,
  canArchive: false,
  ...over,
});

const body = (over: Partial<ClosureBodyProps>) => (
  <ClosureBody
    api={makeKnowledgeApi()}
    missionId="MIS-DEMO-01"
    capabilities={caps()}
    report={emptyReport}
    decisions={[]}
    archived={false}
    archive={null}
    onDecisionCaptured={() => {}}
    onReportChanged={() => {}}
    onArchived={() => {}}
    {...over}
  />
);

describe('US-070/071/072/073 · MissionClosureWorkspace (SSR)', () => {
  it('monte l’écran de clôture (état Chargement au premier rendu)', () => {
    const html = render(<MissionClosureWorkspace api={makeKnowledgeApi()} missionId="MIS-DEMO-01" capabilities={caps()} />);
    expect(html).toContain('Capture des décisions &amp; archivage'); // titre FR
    expect(html).toContain('Chargement de l’espace de clôture');
  });

  it('US-070 · rend l’état Vide des décisions + le formulaire de capture pour un rôle habilité', () => {
    const html = render(body({ capabilities: caps({ canCapture: true }) }));
    expect(html).toContain('Aucune décision capturée');
    expect(html).toContain('Ajouter une décision');
    expect(html).toContain('Type de décision');
    // Types bilingues (R4) présents.
    expect(html).toContain('Engagement');
    expect(html).toContain('Action de suivi');
  });

  it('US-070 · un rôle non habilité ne voit PAS le formulaire de capture (R5)', () => {
    const html = render(body({ capabilities: caps({ canCapture: false }) }));
    expect(html).toContain('Aucune décision capturée');
    expect(html).not.toContain('Ajouter une décision');
  });

  it('US-070 · rend une décision tracée avec auteur + date (R-DEC-01)', () => {
    const html = render(body({ decisions: [sampleDecision] }));
    expect(html).toContain('Valider la position sur la coopération');
    expect(html).toContain('P03'); // auteur
    expect(html).toContain('Décision'); // libellé de type FR
  });

  it('US-071 · état Vide du rapport invite à l’enrichissement pour P03', () => {
    const html = render(body({ report: emptyReport, capabilities: caps({ canEnrich: true }) }));
    expect(html).toContain('Rapport non encore enrichi');
    expect(html).toContain('Enrichir le rapport');
  });

  it('US-071 · aperçu des métadonnées non nominatives d’un rapport enrichi', () => {
    const html = render(body({ report: enrichedReport }));
    expect(html).toContain('Sommet économique régional');
    expect(html).toContain('Paris');
    expect(html).toContain('sans nominatif'); // minimisation RGPD visible
  });

  it('US-072 · le contrôle de publication est rendu pour P07 (Enriched)', () => {
    const html = render(body({ report: enrichedReport, capabilities: caps({ canPublish: true }) }));
    expect(html).toContain('Publier (org-wide)');
  });

  it('US-072 · le contrôle de publication n’est PAS rendu pour un non-P07 (R-REP-03, R5)', () => {
    const html = render(body({ report: enrichedReport, capabilities: caps({ canPublish: false, canEnrich: true }) }));
    expect(html).not.toContain('Publier (org-wide)');
  });

  it('US-072 · un rapport publié offre la dépublication à P07', () => {
    const published = { ...enrichedReport, publicationStatus: 'Published' as const, publishedBy: 'P07' };
    const html = render(body({ report: published, capabilities: caps({ canPublish: true }) }));
    expect(html).toContain('Publié (org-wide)');
    expect(html).toContain('Dépublier');
  });

  it('US-073 · garde d’archivage : sans rapport, l’action est remplacée par une explication (R-ARC-01)', () => {
    const html = render(body({ report: null, capabilities: caps({ canArchive: true }) }));
    expect(html).toContain('Archivage possible uniquement');
    expect(html).not.toContain('Archiver la mission');
  });

  it('US-073 · avec un rapport, l’action d’archivage est offerte à un rôle habilité', () => {
    const html = render(body({ report: emptyReport, capabilities: caps({ canArchive: true }) }));
    expect(html).toContain('Archiver la mission');
  });

  it('US-073 · une mission archivée affiche la source of record immuable + rétention', () => {
    const html = render(body({ archived: true, archive: sampleArchive }));
    expect(html).toContain('Mission archivée');
    expect(html).toContain('immuable'); // R-ARC-02
    expect(html).toContain('10 ans'); // rétention DEC-0022
  });

  it('US-073 · l’archivage n’est pas offert à un rôle non habilité', () => {
    const html = render(body({ report: emptyReport, capabilities: caps({ canArchive: false }) }));
    expect(html).toContain('réservé à l’Advisor');
    expect(html).not.toContain('Archiver la mission');
  });
});
