// US-032 / US-033 — Preuve L3/UI (rendu SSR) : la Draft Zone se monte (état Chargement), et le corps
// « prêt » rend le brief + l'éditeur de contribution (Soumettre) + l'action « aucune contribution prévue »
// pour un Draft en attente ; un Draft déjà soumis rend l'accusé « Contribution soumise ».
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { DraftZone, DraftBody } from './DraftZone';
import type { RequestLineView } from './requestsApi';
import { makeRequestsApi } from './_fakes';

// Refonte UI (ADR-024) : plus aucun @fluentui à l'exécution — le rendu SSR ne dépend plus d'un provider.
function render(node: React.ReactNode): string {
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const pendingDraft: RequestLineView = {
  requestId: 'REQ-1',
  draftId: 'DRF-1',
  title: 'Note de cadrage — Sommet',
  deliverable: 'Note de synthèse',
  departmentCode: 'Finance',
  status: 'Pending',
  sendBy: '2026-08-01T00:00:00Z',
  classification: 'PublicInternal',
};

const body = (over: Partial<Parameters<typeof DraftBody>[0]>) => (
  <DraftBody
    draft={pendingDraft}
    canContribute
    content=""
    onContent={() => {}}
    topicDraft=""
    onTopicDraft={() => {}}
    topics={[]}
    onAddTopic={() => {}}
    onRemoveTopic={() => {}}
    topicNotice={null}
    busy={false}
    actionError={null}
    receipt={null}
    confirmNoInputs={false}
    onAskNoInputs={() => {}}
    onCancelNoInputs={() => {}}
    onDeclareNoInputs={() => {}}
    onSubmit={() => {}}
    {...over}
  />
);

describe('US-032/033 · DraftZone (SSR)', () => {
  it('monte la Draft Zone (état Chargement au premier rendu)', () => {
    const html = render(<DraftZone api={makeRequestsApi()} draftId="DRF-1" canContribute />);
    expect(html).toContain('Zone de travail'); // titre FR (Draft Zone)
    expect(html).toContain('Chargement de la demande');
  });

  it('rend le brief + l’éditeur + l’action « aucune contribution prévue » pour un Draft en attente', () => {
    const html = render(body({}));
    expect(html).toContain('Note de cadrage — Sommet');
    expect(html).toContain('Votre contribution');
    expect(html).toContain('Soumettre ma contribution');
    expect(html).toContain('aucune contribution prévue'); // US-033
    expect(html).toContain('Sujets proposés (max 5)');
  });

  it('rend l’accusé de réception après soumission', () => {
    const html = render(body({ receipt: 'CON-9' }));
    expect(html).toContain('votre input a bien été reçu');
    expect(html).toContain('CON-9');
  });

  it('rend l’état « Contribution soumise » pour un Draft Submitted', () => {
    const html = render(body({ draft: { ...pendingDraft, status: 'Submitted' } }));
    expect(html).toContain('Contribution soumise');
    // R5 : plus d'éditeur une fois soumis.
    expect(html).not.toContain('Soumettre ma contribution');
  });

  it('US-034 (R-AUDIT-04) : un Pending POST-renvoi affiche la bannière de renvoi + le motif (distinct d’un Pending initial)', () => {
    const withFeedback: RequestLineView = {
      ...pendingDraft,
      lastRevision: { atUtc: '2026-07-05T09:00:00Z', byProfileId: 'P03', feedback: 'Préciser la section budget.' },
    };
    const html = render(body({ draft: withFeedback }));
    expect(html).toContain('Demande renvoyée pour révision');
    expect(html).toContain('Préciser la section budget.');
    // Un Pending INITIAL (sans lastRevision) ne montre PAS la bannière.
    expect(render(body({}))).not.toContain('Demande renvoyée pour révision');
  });

  it('US-032 (R-AUDIT-05) : rend la dropzone de pièces jointes + le bouton « Enregistrer le brouillon »', () => {
    const html = render(body({ onSaveDraft: () => {} }));
    expect(html).toContain('Pièces jointes');
    expect(html).toContain('dropzone');
    expect(html).toContain('type="file"');
    expect(html).toContain('parcourir');
    expect(html).toContain('Enregistrer le brouillon');
  });

  it('US-032 : liste les pièces jointes retenues avec une action de suppression par item', () => {
    const html = render(body({
      attachments: [{ filename: 'annexe-finance.xlsx', contentType: 'x', sizeBytes: 1024, contentRef: 'upload://annexe-finance.xlsx' }],
    }));
    expect(html).toContain('annexe-finance.xlsx');
    expect(html).toContain('Retirer la pièce jointe annexe-finance.xlsx');
  });

  it('US-032 : un fichier au format invalide affiche un message actionnable (role=alert)', () => {
    const html = render(body({ attachmentError: 'malware.exe — Format non autorisé. Formats acceptés : .pdf, .docx, .xlsx, .pptx.' }));
    expect(html).toContain('role="alert"');
    expect(html).toContain('Format non autorisé');
  });
});
