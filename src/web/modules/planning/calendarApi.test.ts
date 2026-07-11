// US-010 (R-AUDIT-09) — Preuve L2 (front) : le client calendrier sérialise les filtres FilterBar
// (type d'engagement + niveau de confidentialité) dans la query string → RECHARGEMENT serveur. Aucun
// paramètre « niveau d'accès » n'est jamais transmis (R-ACC-02). fetch est bouchonné.
import { afterEach, describe, expect, it, vi } from 'vitest';
import { createHttpCalendarApi } from './calendarApi';

afterEach(() => {
  vi.restoreAllMocks();
});

function stubFetch() {
  const calls: string[] = [];
  vi.stubGlobal(
    'fetch',
    vi.fn(async (url: string) => {
      calls.push(url);
      return { status: 200, ok: true, json: async () => [] } as Response;
    }),
  );
  return calls;
}

const window = { from: '2026-08-01T00:00:00Z', to: '2026-08-31T00:00:00Z' };

describe('US-010 · calendarApi — filtres serveur type/confidentialité', () => {
  it('place type ET confidentiality dans la query string quand fournis', async () => {
    const calls = stubFetch();
    await createHttpCalendarApi().getCalendar(window, { type: 'Meeting', confidentiality: 'Confidential' });
    expect(calls).toHaveLength(1);
    expect(calls[0]).toContain('/api/v1/calendar?');
    expect(calls[0]).toContain('type=Meeting');
    expect(calls[0]).toContain('confidentiality=Confidential');
  });

  it("n'ajoute aucun filtre quand absent (query = from/to seuls)", async () => {
    const calls = stubFetch();
    await createHttpCalendarApi().getCalendar(window);
    expect(calls[0]).toContain('from=');
    expect(calls[0]).toContain('to=');
    expect(calls[0]).not.toContain('type=');
    expect(calls[0]).not.toContain('confidentiality=');
  });
});
