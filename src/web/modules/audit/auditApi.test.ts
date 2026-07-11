// US-053 (R-AUDIT-09) — Preuve L2 (front) : le client de lecture du journal sérialise bien les filtres
// serveur VERSION et ÉTAPE (eventType) dans la query string, et distingue le refus (403) des autres
// erreurs. Aucune identité/horodatage n'est envoyé par le client (AB-09). fetch est bouchonné.
import { afterEach, describe, expect, it, vi } from 'vitest';
import { fetchAuditTrail } from './auditApi';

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

describe('US-053 · auditApi — filtres serveur version/étape', () => {
  it('place version ET eventType (étape) dans la query string', async () => {
    const calls = stubFetch(200, []);
    await fetchAuditTrail({ version: 'v3', eventType: 'ApprovalGranted' });
    expect(calls).toHaveLength(1);
    expect(calls[0]).toContain('version=v3');
    expect(calls[0]).toContain('eventType=ApprovalGranted');
  });

  it("n'ajoute pas les filtres absents (query minimale)", async () => {
    const calls = stubFetch(200, []);
    await fetchAuditTrail({ missionId: 'MIS-1' });
    expect(calls[0]).toContain('missionId=MIS-1');
    expect(calls[0]).not.toContain('version=');
    expect(calls[0]).not.toContain('eventType=');
  });

  it('mappe 403 sur un refus neutre (aucun contenu révélé)', async () => {
    stubFetch(403, undefined);
    const res = await fetchAuditTrail({ version: 'v1' });
    expect(res.kind).toBe('forbidden');
  });
});
