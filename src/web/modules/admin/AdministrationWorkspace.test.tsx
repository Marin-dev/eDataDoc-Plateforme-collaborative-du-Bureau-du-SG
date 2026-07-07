// F6 — Preuve L3/UI (rendu SSR) de l'écran Administration des accès (US-090/091/092/093) :
// permission refusée hors P07 (R-ACC-06), montage (Chargement) pour P07, matrice Rôle × Périmètre + état
// Vide (US-090), ACL de confidentialité + état Vide + marquage C3 sans couleur seule (US-091), profondeur
// de sign-off effective avec invariant « min 1 étape » et presets (US-092), garde-fou fail-closed autorisé
// vs bloqué (US-093).
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import {
  AdminBody,
  AdministrationWorkspace,
  ConfidentialityAcl,
  GuardrailPanel,
  ProfileMatrix,
  SignOffScopeConfig,
} from './AdministrationWorkspace';
import {
  allowedStatus,
  blockedStatus,
  makeAdminApi,
  sampleDepths,
  sampleEntitlements,
  sampleProfiles,
  sampleReference,
} from './_fakes';

function render(node: React.ReactNode): string {
  // React échappe l'apostrophe en &#x27; : on la re-décode pour asserter sur le texte lisible (pilote).
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const bundle = {
  profiles: sampleProfiles,
  reference: sampleReference,
  entitlements: sampleEntitlements,
  guardrail: allowedStatus,
  depths: sampleDepths,
};

describe('F6 · AdministrationWorkspace (SSR)', () => {
  it('R-ACC-06 · un non-admin voit « Permission refusée » et AUCUNE donnée admin', () => {
    const html = render(<AdministrationWorkspace api={makeAdminApi()} isAdmin={false} />);
    expect(html).toContain('Accès réservé à l’administration');
    // Aucune donnée d'administration ne fuit (pas de matrice, pas d'ACL).
    expect(html).not.toContain('Permission Scope');
    expect(html).not.toContain('P04-FIN');
  });

  it('P07 · monte l’écran (état Chargement au premier rendu)', () => {
    const html = render(<AdministrationWorkspace api={makeAdminApi()} isAdmin />);
    expect(html).toContain('Administration des accès');
    expect(html).toContain('Chargement de l’administration des accès');
  });

  // ----- T-011 (ADR-021, R-G6R-03) : découvrabilité du Journal d'audit depuis l'Administration -----
  it('T-011 · le header rend un lien vers l’écran /audit (présent que l’on soit admin ou non)', () => {
    for (const isAdmin of [true, false]) {
      const html = render(<AdministrationWorkspace api={makeAdminApi()} isAdmin={isAdmin} onOpenAudit={() => {}} />);
      // Le journal reste un écran autonome (/audit, US-004) atteint par un vrai lien — pas de vue embarquée.
      expect(html).toContain('href="/audit"');
      expect(html).toContain('Consulter le Journal d’audit');
    }
  });

  it('rend les 4 onglets de l’administration (tablist)', () => {
    const html = render(<AdminBody api={makeAdminApi()} bundle={bundle} />);
    expect(html).toContain('Profils &amp; rôles');
    expect(html).toContain('Cloisonnement &amp; confidentialité');
    expect(html).toContain('Profondeur de sign-off');
    expect(html).toContain('Garde-fou mode simulé');
  });

  // ----- US-090 : profils & rôles -----
  it('US-090 · onglet Profils rend la matrice Rôle × Périmètre + le formulaire de création', () => {
    const html = render(<AdminBody api={makeAdminApi()} bundle={bundle} initialTab="profiles" />);
    expect(html).toContain('P04-FIN'); // profil cloisonné
    expect(html).toContain('Toutes les Directions'); // périmètre transverse (P03/P07) — « Direction » (ADR-023)
    expect(html).not.toContain('Toutes les Departments'); // jamais le mot anglais brut en UI FR
    expect(html).toContain('Enregistrer le profil');
    // R4 : rôle affiché en FR + canonique EN accessible.
    expect(html).toContain('Advisor / DSG');
  });

  it('US-090 · état Vide de la matrice quand aucun profil', () => {
    const html = render(<ProfileMatrix profiles={[]} />);
    expect(html).toContain('Aucun profil d’accès défini');
  });

  // ----- US-091 : cloisonnement & confidentialité -----
  it('US-091 · la MATRICE 2D Direction × Niveau ; C3 marqué sans couleur seule (icône ⚠ + libellé)', () => {
    const html = render(<ConfidentialityAcl entitlements={sampleEntitlements} />);
    // Vraie table matricielle (spec administration-acces.md l.112), plus une liste à plat.
    expect(html).toContain('<table');
    expect(html).toContain('Matrice Direction × Niveau de confidentialité');
    expect(html).toContain('Finance'); // ligne Direction
    expect(html).toContain('HR'); // 2e ligne Direction
    expect(html).toContain('Confidentiel'); // colonne C2
    expect(html).toContain('Fortement confidentiel'); // colonne C3
    expect(html).toContain('⚠'); // doublage non-couleur (R3) sur l'en-tête C3
    // « Direction » (ADR-023), jamais « Department » brut en UI FR.
    expect(html).toContain('>Direction<');
  });

  it('US-091 · état Vide de l’ACL', () => {
    const html = render(<ConfidentialityAcl entitlements={[]} />);
    expect(html).toContain('Aucune habilitation de confidentialité');
  });

  it('US-091 · onglet Confidentialité rappelle la source de vérité unique + restriction C3', () => {
    const html = render(<AdminBody api={makeAdminApi()} bundle={bundle} initialTab="confidentiality" />);
    expect(html).toContain('source de vérité unique');
    expect(html).toContain('R-ACC-04');
    expect(html).toContain('Habiliter (ajouter à l’ACL)');
  });

  // ----- US-092 : profondeur de sign-off -----
  it('US-092 · profondeur mono-étape par défaut affichée pour une portée non réglée', () => {
    const html = render(
      <SignOffScopeConfig scope={{ key: 'Speech', fr: 'Discours', en: 'Speech' }} depth={undefined} busy={false} onApply={() => {}} />,
    );
    expect(html).toContain('Mono-étape (1)');
    expect(html).toContain('Discours');
    // Presets disponibles (mono-étape / deux étapes).
    expect(html).toContain('Deux étapes (DSG → SGM)');
  });

  it('US-092 · une portée à deux étapes affiche la profondeur et l’ordre des étapes', () => {
    const html = render(
      <SignOffScopeConfig
        scope={{ key: 'BriefingNote', fr: 'Note de briefing', en: 'Briefing Note' }}
        depth={{ scopeKey: 'BriefingNote', depth: 2, steps: ['P03', 'P02'] }}
        busy={false}
        onApply={() => {}}
      />,
    );
    expect(html).toContain('2 étapes');
  });

  it('US-092 · onglet Sign-off rappelle l’invariant « au moins une approbation » (0 interdit)', () => {
    const html = render(<AdminBody api={makeAdminApi()} bundle={bundle} initialTab="signoff" />);
    expect(html).toContain('Au moins une approbation');
    expect(html).toContain('R-SGN-04');
  });

  // ----- US-093 : garde-fou mode simulé -----
  it('US-093 · garde-fou AUTORISÉ (non-production) — statut + environnement, jamais couleur seule', () => {
    const html = render(<GuardrailPanel status={allowedStatus} />);
    expect(html).toContain('Mode simulé autorisé');
    expect(html).toContain('NonProduction');
    expect(html).toContain('✓'); // doublage non-couleur (R3)
  });

  it('US-093 · garde-fou BLOQUÉ (production) — fail-closed visible', () => {
    const html = render(<GuardrailPanel status={blockedStatus} />);
    expect(html).toContain('Mode simulé bloqué');
    expect(html).toContain('Production');
    expect(html).toContain('interdit en production');
    expect(html).toContain('⛔'); // doublage non-couleur (R3)
  });

  it('US-093 · onglet Garde-fou explique le comportement fail-closed', () => {
    const html = render(<AdminBody api={makeAdminApi()} bundle={bundle} initialTab="guardrail" />);
    expect(html).toContain('fail-closed');
    expect(html).toContain('Mode simulé autorisé'); // statut chargé (bundle)
    expect(html).toContain('Rafraîchir le statut');
  });
});
