// US-060 / US-062 — Preuve L3/UI (rendu SSR, react-dom/server) de la « Consultation SG mobile ».
// Écran refonte UI (ADR-024, lane V4) : plus aucun @fluentui à l'exécution — le rendu SSR ne dépend
// donc plus de FluentProvider (comme le pilote « Espace mission »). Aucune nouvelle dépendance.
//  - US-060 : MONTAGE de la liste focalisée (état Chargement / skeleton).
//  - US-061 (bonus) : marqueur « Version faisant foi » sur le document courant, doublé d'un libellé + icône.
//  - US-062 : l'état DÉGRADÉ hors ligne rend un OfflineBanner clair (jamais de cul-de-sac), avec reprise
//    qui REVÉRIFIE les droits serveur avant réaffichage — matérialise le résiduel R-G5-05 (cache offline).
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { SgMobileConsultation, DocumentPane } from './SgMobileConsultation';
import { ProfileProvider } from '../../src/app/ProfileContext';
import type { FinalDocumentPreview } from './missionApi';
import { makeMissionApi } from './_fakes';

// React échappe l'apostrophe en &#x27; : on la re-décode pour asserter sur le texte lisible.
function render(node: React.ReactNode): string {
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const preview: FinalDocumentPreview = {
  finalDocId: 'FD-1',
  title: 'Package de briefing — Sommet',
  inAppPreviewUri: '/preview/FD-1',
  isCurrentSourceOfTruth: true,
};

describe('US-060 · Consultation SG mobile (SSR, refonte Tailwind/DaisyUI)', () => {
  it('monte la liste focalisée (titre + état Chargement) avec bandeau de confidentialité', () => {
    // Rendu SOUS ProfileProvider comme dans l'app (la topbar mobile héberge le sélecteur de profil).
    const html = render(
      <ProfileProvider>
        <SgMobileConsultation api={makeMissionApi()} />
      </ProfileProvider>,
    );
    expect(html).toContain('Mes prochaines missions');
    expect(html).toContain('Chargement des missions');
    // Bandeau de confidentialité TOUJOURS présent sur cette vue (contenu hautement sensible).
    expect(html).toContain('Fortement confidentiel');
  });

  it('anti-cul-de-sac : la vue plein écran expose le sélecteur de profil (le SG peut sortir de son rôle)', () => {
    // Régression du « piège SG » : /m/missions est rendu HORS AppShell ; sans ce sélecteur, le SG (P01),
    // vers qui l'accueil redirige, ne pourrait NI changer de profil NI naviguer (US-093, commodité d'UI).
    const html = render(
      <ProfileProvider>
        <SgMobileConsultation api={makeMissionApi()} />
      </ProfileProvider>,
    );
    expect(html).toContain('Changer de profil');
  });

  it('US-061 : rend l’aperçu in-app avec marqueur « Version faisant foi » (libellé + icône)', () => {
    const html = render(
      <DocumentPane state="shown" preview={preview} offlineSince={null} onBack={() => {}} onRetry={() => {}} onResume={() => {}} />,
    );
    expect(html).toContain('Package de briefing — Sommet');
    expect(html).toContain('Version faisant foi');
    expect(html).toContain('iframe'); // aperçu rendu IN-APP (aucune donnée ne sort)
  });

  it('US-061 : une version NON courante n’est jamais présentée comme faisant foi', () => {
    const html = render(
      <DocumentPane
        state="shown"
        preview={{ ...preview, isCurrentSourceOfTruth: false }}
        offlineSince={null}
        onBack={() => {}}
        onRetry={() => {}}
        onResume={() => {}}
      />,
    );
    expect(html).toContain('Version non courante');
    expect(html).not.toContain('Version faisant foi');
  });

  it('US-062 : état hors ligne dégradé — bannière claire + reprise revérifiant les droits', () => {
    const html = render(
      <DocumentPane state="offline" preview={null} offlineSince="2026-07-03T12:00:00Z" onBack={() => {}} onRetry={() => {}} onResume={() => {}} />,
    );
    expect(html).toContain('Hors ligne');
    expect(html).toContain('Reprendre'); // reprise
    expect(html).toContain('La reprise revérifie vos droits'); // revalidation serveur avant réaffichage
  });
});
