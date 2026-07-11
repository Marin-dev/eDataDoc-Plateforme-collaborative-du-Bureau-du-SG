// US-094 (ADR-034) — Preuve L2 (front) du CLIENT d'aperçu de contribution : la méthode appelle le bon
// endpoint additif, ne transmet AUCUN paramètre de rôle/périmètre (l'autorité reste serveur), et mappe
// fidèlement les statuts neutres (403 → forbidden, 404 → notfound). fetch est bouchonné (aucune I/O réelle).
import { afterEach, describe, expect, it, vi } from 'vitest';
import { createHttpRequestsApi } from './requestsApi';
import type { ContributionPreviewView } from './requestsApi';

afterEach(() => {
  vi.restoreAllMocks();
});

function stubFetch(status: number, body: unknown) {
  const calls: string[] = [];
  vi.stubGlobal(
    'fetch',
    vi.fn(async (url: string) => {
      calls.push(url);
      return {
        status,
        ok: status >= 200 && status < 300,
        json: async () => body,
      } as Response;
    }),
  );
  return calls;
}

const sample: ContributionPreviewView = {
  contributionId: 'CON-0001',
  departmentCode: 'DEPT-A',
  classification: 'Confidential',
  fullContent: 'Texte intégral neutralisé de la contribution.',
  attachments: [{ filename: 'brief.docx', contentType: 'application/pdf', sizeBytes: 2048 }],
  sourceFileLink: 'https://sharepoint.example/brief.docx',
};

describe('US-094 · requestsApi.getContributionPreview', () => {
  it('appelle GET /api/v1/missions/{m}/contributions/{c}/preview et parse l’aperçu', async () => {
    const calls = stubFetch(200, sample);
    const result = await createHttpRequestsApi().getContributionPreview('MIS-1', 'CON-0001');
    expect(calls).toHaveLength(1);
    expect(calls[0]).toContain('/api/v1/missions/MIS-1/contributions/CON-0001/preview');
    // Aucun paramètre de rôle/périmètre n'est jamais transmis (R-ACC-02) : l'URL n'en porte aucun.
    expect(calls[0]).not.toContain('role=');
    expect(calls[0]).not.toContain('scope=');
    expect(result.kind).toBe('ok');
    if (result.kind === 'ok') {
      expect(result.value.fullContent).toBe('Texte intégral neutralisé de la contribution.');
      expect(result.value.attachments[0].sizeBytes).toBe(2048);
    }
  });

  it('encode les identifiants dans le chemin (anti-injection d’URL)', async () => {
    const calls = stubFetch(200, sample);
    await createHttpRequestsApi().getContributionPreview('MIS 1', 'CON/../x');
    expect(calls[0]).toContain('/api/v1/missions/MIS%201/contributions/CON%2F..%2Fx/preview');
  });

  it('mappe 403 → forbidden (neutre) sans exposer de corps', async () => {
    stubFetch(403, {});
    const result = await createHttpRequestsApi().getContributionPreview('MIS-1', 'CON-0001');
    expect(result.kind).toBe('forbidden');
  });

  it('mappe 404 → notfound (neutre — hors périmètre / introuvable indistincts)', async () => {
    stubFetch(404, {});
    const result = await createHttpRequestsApi().getContributionPreview('MIS-1', 'CON-9999');
    expect(result.kind).toBe('notfound');
  });
});
