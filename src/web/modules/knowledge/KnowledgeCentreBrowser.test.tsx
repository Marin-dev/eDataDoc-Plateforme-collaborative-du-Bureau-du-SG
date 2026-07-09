// US-081/082 — Preuve L3/UI (rendu SSR) de l'écran Knowledge Centre : montage (Chargement), parcours regroupé
// par catégorie, badge de confidentialité (jamais couleur seule), action de réemploi RÉSERVÉE P03 (R5 : non
// rendue sinon), état Vide avec sortie (zéro cul-de-sac), et libellés bilingues (R4).
import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { Dialog } from '../../src/foundation';
import {
  KnowledgeCentreBody,
  KnowledgeCentreBrowser,
  ReusePanel,
  ReuseTargetPicker,
  type KnowledgeCentreBodyProps,
} from './KnowledgeCentreBrowser';
import { confidentialEntry, editableMissions, emptyView, makeKnowledgeCentreApi, populatedView, reportEntry } from './_knowledgeCentreFakes';

function render(node: React.ReactNode): string {
  // REFONTE UI (ADR-024) : plus de FluentProvider ; l'apostrophe échappée est re-décodée pour les assertions.
  return renderToStaticMarkup(<>{node}</>).replace(/&#x27;/g, "'");
}

const body = (over: Partial<KnowledgeCentreBodyProps> = {}) => (
  <KnowledgeCentreBody
    api={makeKnowledgeCentreApi()}
    view={populatedView}
    canReuse={false}
    onExitToSearch={() => {}}
    onOpenMission={() => {}}
    {...over}
  />
);

describe('US-081/082 · KnowledgeCentreBrowser (SSR)', () => {
  it('monte l’écran (titre FR + état Chargement au premier rendu)', () => {
    const html = render(<KnowledgeCentreBrowser api={makeKnowledgeCentreApi()} canReuse={false} />);
    expect(html).toContain('Knowledge Centre'); // titre
    expect(html).toContain('Chargement du Knowledge Centre');
  });

  it('US-081 · parcours regroupé par catégorie (libellés FR)', () => {
    const html = render(body());
    expect(html).toContain('Rapports de mission'); // MissionReport FR
    expect(html).toContain('Modèles'); // Template FR
    expect(html).toContain('Documents corporate clés'); // KeyCorporateDocument FR
    expect(html).toContain('Mission Report — Sommet économique régional');
  });

  it('US-081 · navigation PAR CATÉGORIES en tablist (clavier) avec compteur par catégorie', () => {
    const html = render(body());
    // Patron ARIA tablist (fondation Tabs : roving tabindex + flèches/Home/End).
    expect(html).toContain('role="tablist"');
    expect(html).toContain('aria-label="Catégories du Knowledge Centre"');
    // Compteur par catégorie dans le libellé d'onglet (group.entries.length).
    expect(html).toMatch(/Rapports de mission \(\d+\)/);
  });

  it('US-081 · une entrée confidentielle porte un badge doublé libellé + icône (R3, jamais couleur seule)', () => {
    const html = render(body());
    expect(html).toContain('Confidentiel'); // libellé
    expect(html).toContain('Confidentialité : Confidentiel (Confidential)'); // aria-label bilingue (R4)
    // Département affiché « Direction » (ADR-023 / R4), EN canonique en aria-label.
    expect(html).toContain('Direction : HR');
  });

  it('US-082 · le panneau de réemploi P03 affiche l’aperçu + compteur + déclencheur de la MODALE (aria-haspopup=dialog)', () => {
    const html = render(<ReusePanel api={makeKnowledgeCentreApi()} entry={reportEntry} canReuse={true} />);
    expect(html).toContain('Réutilisations : 0'); // compteur K8 visible
    // R-AUDIT-09 : le choix de la mission cible s'ouvre dans une MODALE (déclencheur aria-haspopup="dialog").
    expect(html).toContain('aria-haspopup="dialog"');
    expect(html).toContain('Réutiliser dans une mission'); // libellé du déclencheur
    // Modale FERMÉE au premier rendu : le sélecteur (et son chargement) ne sont pas encore montés.
    expect(html).not.toContain('Chargement de vos missions éditables');
    expect(html).not.toContain('role="dialog"');
  });

  it('E5 · l’aperçu docké câble le VISUALISEUR E4 sur le contenu texte GARDÉ (contentUrl serveur, pas des métadonnées)', () => {
    // T-E5-KNOWLEDGE-CONTENT-READ : le panneau d'aperçu monte le DocumentViewer sur l'URL du contenu texte
    // gardé (entryContentUrl → GET /knowledge-centre/{entryId}/content). Le titre de l'aperçu reprend l'entrée ;
    // l'ancien aperçu « métadonnées seules » (inlineText) est remplacé par le vrai contenu servi derrière la garde.
    const html = render(<ReusePanel api={makeKnowledgeCentreApi()} entry={reportEntry} canReuse={true} />);
    expect(html).toContain(`Aperçu — ${reportEntry.title}`); // titre du visualiseur docké
    // Le visualiseur charge un contentUrl (état Chargement du binaire), pas l'ancien texte de métadonnées.
    expect(html).not.toContain('Le contenu détaillé est consultable dans la mission');
    // Résidence des données : le rendu reste in-app (aucune redirection externe).
    expect(html).toContain('aucun contenu n’est envoyé à un service externe');
  });

  it('US-082 (R-AUDIT-09) · le sélecteur de mission cible est présenté dans une MODALE accessible (role=dialog, aria-modal, focus piégé)', () => {
    // Composition EXACTE rendue par ReusePanel quand la modale est ouverte : le Dialog fondation (focus piégé,
    // Échap = annuler, retour du focus à l'ouvrant — cf. Dialog.tsx) enveloppe le sélecteur des missions éditables.
    const html = render(
      <Dialog open onClose={() => {}} title="Réutiliser dans une mission cible">
        <ReuseTargetPicker
          phase="ready"
          targets={editableMissions}
          target={editableMissions[0].missionId}
          busy={false}
          onSelectTarget={() => {}}
          onReuse={() => {}}
          onRetry={() => {}}
        />
      </Dialog>,
    );
    expect(html).toContain('role="dialog"');
    expect(html).toContain('aria-modal="true"');
    expect(html).toContain('Réutiliser dans une mission cible'); // titre de la modale
    expect(html).toContain('<select'); // le SÉLECTEUR de mission cible vit DANS la modale
    expect(html).toContain('MIS-DEMO-01');
  });

  it('F5/US-082 · le sélecteur propose les missions ÉDITABLES (plus de saisie d’ID libre) + action de réemploi', () => {
    const html = render(
      <ReuseTargetPicker
        phase="ready"
        targets={editableMissions}
        target={editableMissions[0].missionId}
        busy={false}
        onSelectTarget={() => {}}
        onReuse={() => {}}
        onRetry={() => {}}
      />,
    );
    expect(html).toContain('Mission cible'); // sélecteur de MissionWorkspace cible (F5)
    expect(html).toContain('<select'); // un SÉLECTEUR natif, non une saisie d'ID libre
    expect(html).toContain('MIS-DEMO-01'); // mission éditable présélectionnée (issue de la liste serveur)
    expect(html).toContain('Réutiliser dans une mission'); // action de réemploi
  });

  it('F5/US-082 · aucune mission éditable → message explicite, pas de saisie qui échouerait (zéro cul-de-sac)', () => {
    const html = render(
      <ReuseTargetPicker
        phase="ready"
        targets={[]}
        target=""
        busy={false}
        onSelectTarget={() => {}}
        onReuse={() => {}}
        onRetry={() => {}}
      />,
    );
    expect(html).toContain('Aucune mission éditable');
    expect(html).not.toContain('Réutiliser dans une mission');
  });

  it('F5/US-082 · missions éditables indisponibles → reprise (Réessayer)', () => {
    const html = render(
      <ReuseTargetPicker
        phase="error"
        targets={[]}
        target=""
        busy={false}
        onSelectTarget={() => {}}
        onReuse={() => {}}
        onRetry={() => {}}
      />,
    );
    expect(html).toContain('Missions éditables indisponibles');
    expect(html).toContain('Réessayer');
  });

  it('US-082 · l’action de réemploi n’est PAS rendue pour un rôle non habilité (R5, pas grisée)', () => {
    const html = render(<ReusePanel api={makeKnowledgeCentreApi()} entry={reportEntry} canReuse={false} />);
    expect(html).toContain('réservée à l’Advisor'); // message R5
    expect(html).not.toContain('Réutiliser dans une mission');
  });

  it('US-082 · le panneau porte la garde de confidentialité + trace de résidence des données', () => {
    const html = render(<ReusePanel api={makeKnowledgeCentreApi()} entry={confidentialEntry} canReuse={true} />);
    expect(html).toContain('aucun contenu n’est envoyé à un service externe'); // résidence des données (G0 q8)
    expect(html).toContain('Confidentiel');
  });

  it('US-081 · sans entrée sélectionnée, le panneau invite à choisir un contenu (aucun cul-de-sac)', () => {
    const html = render(body({ canReuse: true }));
    expect(html).toContain('Sélectionnez un contenu');
    expect(html).not.toContain('Réutiliser dans une mission'); // pas d'action tant qu'aucune entrée n'est choisie
  });

  it('US-081 · état Vide propose une sortie vers la recherche (zéro cul-de-sac)', () => {
    const html = render(body({ view: emptyView }));
    expect(html).toContain('Aucun contenu réutilisable pour votre profil');
    expect(html).toContain('Revenir à la recherche');
  });

  it('US-081 · aucune fuite : une vue vide n’expose aucun titre d’entrée', () => {
    const html = render(body({ view: emptyView }));
    expect(html).not.toContain('Sommet économique régional');
  });
});
