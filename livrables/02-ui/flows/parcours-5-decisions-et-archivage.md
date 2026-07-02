# Flow : Capturer les décisions, publier le report et archiver / Capture decisions, publish report and archive

**Agent**: @ui-designer
**Parcours UX source**: Parcours 5 (secondaire) — « Capturer les decisions et archiver » — `../../02-ux/user-journeys.md`
**Écrans impliqués**:
- `../ecrans/espace-mission-workspace.md` (écran 4 — pivot, onglets Décisions / Documents / Historique)
- `../ecrans/capture-decisions-archivage.md` (écran 10 — clôture, mission report, archivage)
- `../ecrans/administration-acces.md` (écran 13 — publication org-wide par P07)
- `../ecrans/sign-off-approbation.md` (écran 8 — pré-condition d'audit amont, référencé)
**Personas**: P03 (Desk / DSG, pivot), P05 (Support opérationnel), P02 (SGM, arbitrage), P07 (Admin DataDoc, publication)
**Status**: Draft

## Objectif du flow

Transformer une mission réalisée en mémoire d'organisation exploitable : capturer les
décisions et suites à donner (Outcomes) de façon tracée, clôturer la mission, enrichir puis
publier le Mission Report à l'échelle de l'organisation, et archiver le workspace comme source
de record. Le flow matérialise les étapes 10-11 du parcours mission et relie l'écran 4 (pivot),
l'écran 10 (clôture) et l'écran 13 (publication réservée admin), en rendant visibles deux
garde-fous : la **publication org-wide sous confirmation explicite et réversible** et
l'**archivage bloqué tant que les conditions ne sont pas remplies**.

## Préconditions

- La mission existe et son cycle de vie a atteint (ou dépasse) `Delivered` — c'est-à-dire que
  le package a été livré au SG après un `SignOff` approuvé (R-SGN-01 / R-MIS-02, cf.
  `../ecrans/sign-off-approbation.md`). La capture d'outcomes concerne une mission réalisée.
- Un `MissionReport` existe déjà à l'état `Unpublished` : il est créé automatiquement à la
  création de la mission (R-REP-01), il n'est donc jamais à générer manuellement — seulement à
  enrichir puis publier.
- L'Access Profile courant est habilité : P03/P05 sur l'onglet Décisions et l'archivage ; **P07
  uniquement** pour publier/dépublier (R-REP-03 / R-ACC-05).
- Le badge `SourceOfTruthBadge` de l'onglet Documents (écran 4) désigne sans ambiguïté la
  version faisant foi (RUX3, R-FIN-01) — l'archive s'appuiera sur elle.

## Étapes (chemin nominal)

| # | Acteur | Écran | Action UI | Composant | Transition d'état / Domain Event | Écran suivant |
|---|---|---|---|---|---|---|
| 1 | P03/P05 | Espace mission — onglet Décisions (`../ecrans/espace-mission-workspace.md`) | Ouvrir la mission réalisée, onglet **Décisions / Decisions** ; cliquer « Capturer une décision / Capture decision » | `TabbedWorkspace` (onglet Decisions) → CTA vers écran 10 | — (navigation) | `../ecrans/capture-decisions-archivage.md` |
| 2 | P03/P05 | Capture décisions & archivage (`../ecrans/capture-decisions-archivage.md`) | Saisir une décision structurée : type (Commitment / Decision / FollowUpAction), description, responsable, échéance ; « Enregistrer / Save » | `DecisionCapture` (vide → saisie → enregistré) | `DecisionRecord` créé et **tracé auteur+date** (R-DEC-01) → Domain Event `OutcomeCaptured` | reste écran 10 |
| 3 | P03 | Capture décisions & archivage | Cliquer « Clôturer la mission / Close mission » | `MissionHeader` `StatusBadge` + CTA de clôture | `MissionLifecycleStatus` : `Delivered`→`Executed`→`OutcomesCaptured` → Domain Events `MissionExecuted`, `MissionOutcomesCaptured` ; journalisés (R-MIS-05 / R-AUD-01) | reste écran 10 (bloc Mission Report activé) |
| 4 | P03/P05 | Capture décisions & archivage — bloc Mission Report | Relire le **brouillon pré-généré** du report (métadonnées : titre, dates, lieu, pays, personnes par catégorie — **pas de nominatif**) ; enrichir si besoin | `StatusBadge` (MissionReport = « Non publié / Unpublished ») + éditeur métadonnées | `MissionReport` : `Unpublished`→`Enriched (Unpublished)` → Domain Event `MissionReportEnriched` | reste écran 10 → renvoi vers écran 13 pour publier |
| 5 | P07 | Administration & accès — supervision (`../ecrans/administration-acces.md`) | Ouvrir le report enrichi ; cliquer « Publier org-wide / Publish org-wide » | Bloc supervision reports + action de publication | **Modale de confirmation explicite** (voir branche) puis `MissionReport` : `Enriched`→`Published` → Domain Event `MissionReportPublished` ; journalisé (R-REP-02/03, R-AUD-01) | reste écran 13 / retour écran 10 |
| 6 | P03/P05 | Capture décisions & archivage — bloc Archivage | Renseigner métadonnées/tags légers ; cliquer « Archiver / Archive » | Bloc archivage + `StatusBadge` (Mission) | **Garde R-ARC-01/R-MIS-03** : autorisé seulement si mission `Executed` + Mission Report existant → `MissionLifecycleStatus`→`Archived` ; `ArchivedMission` créé, lien calendaire redirigé (R-ARC-02) → Domain Event `MissionArchived` | état final — `[succes]` « Mission archivée / Mission archived » |

## Branches et cas alternatifs

| Condition | Comportement UI | État résultant |
|---|---|---|
| **Publication — confirmation explicite** (RUX4, R-REP-02) | À l'action « Publier / Publish », ouvrir une modale : « Ce report deviendra visible org-wide. Confirmer ? / This report will become organisation-wide visible. Confirm? » ; focus piégé, Échap = annuler, CTA primaire « Publier ». Rien n'est publié sans ce clic. | Sur confirmation : `Published`. Sur annulation : reste `Enriched (Unpublished)`, aucun event émis. |
| **Publication réversible / dépublication** (R-REP-03, R-ACC-05) | Sur un report `Published`, P07 dispose de « Dépublier / Unpublish » (même modale de confirmation). Action réservée admin : masquée pour P03/P05. | `Published`→`Unpublished` → Domain Event `MissionReportUnpublished` ; journalisé (R-AUD-01). |
| **Publication tentée par un non-admin** (R-REP-03 / R-ACC-05) | Le CTA de publication n'est **pas rendu** pour P03/P05 (moindre privilège, principe 3). En cas d'accès direct à la route : `PermissionDeniedState` avec sortie vers l'écran 10. | Aucun changement d'état ; refus tracé. |
| **Archivage bloqué — conditions non remplies** (R-ARC-01 / R-MIS-03) | Si la mission n'est pas `Executed` **ou** si le Mission Report est absent, le bouton « Archiver / Archive » est **désactivé** avec libellé d'explication : « Archivage possible après clôture de la mission et existence du report / Archiving available once the mission is executed and a report exists. » Jamais d'échec silencieux (principe 4). | Reste à l'état courant (`Delivered`/`Executed` non éligible) ; aucun `MissionArchived` émis. |
| **Outcome sans description** (R-DEC-01) | `DecisionCapture` en `format invalide` : message inline « Décrivez la décision / Describe the decision » ; enregistrement bloqué jusqu'à saisie valide. | Décision non enregistrée ; pas d'`OutcomeCaptured`. |
| **Report déjà publié au moment de l'archivage** | L'archivage reste autorisé (condition = report *existant*, pas nécessairement publié) ; l'archive s'aligne sur la version faisant foi (R-FIN-01). | `Archived` ; report conserve son statut de publication. |

## Moments de vérité UX

1. **La décision n'échappe plus au shadow IT** : la capture structurée et tracée (auteur/date,
   R-DEC-01) remplace WhatsApp/e-mail. L'accusé d'enregistrement doit être immédiat et lisible.
2. **La publication org-wide est un acte maîtrisé** : confirmation explicite + réversibilité
   (RUX4). L'utilisateur comprend la portée (« org-wide ») avant de confirmer, jamais après.
3. **L'archivage ne trahit pas l'utilisateur** : le blocage est **expliqué**, pas subi ; le
   bouton désactivé indique précisément la condition manquante (zéro cul-de-sac).
4. **La responsabilité est lisible là où elle se joue** : l'onglet Historique (`AuditTrail`,
   écran 4) et la supervision (écran 13) montrent qui a publié/archivé, quand, sur quelle
   version (principe 7).

## États et feedbacks transverses

- **Chargement** : `[chargement]` lors de la génération/relecture du brouillon de report et de
  l'archivage (opération de bascule d'état).
- **Vide** : `[vide]` onglet Décisions sans outcome → invite à « Capturer une décision ».
- **Succès** : `[succes]` « Décision enregistrée », « Mission report publié / published »,
  « Mission archivée / archived » via région ARIA live.
- **Erreur** : `ErrorState` avec reprise sur échec de publication ou d'archivage (jamais
  d'échec silencieux) ; « Réessayer / Retry ».
- **Permission refusée** : `PermissionDeniedState` si un non-admin atteint l'action de
  publication (R-REP-03).
- **Cloisonné** : `[cloisonne]` — un report `Unpublished` reste restreint aux admins DataDoc
  jusqu'à publication (RUX4, R-REP-02) ; aucune fuite d'existence pour les non-habilités.

## Règles métier appliquées (invariants)

- **R-DEC-01** — toute décision capturée est tracée (auteur, date).
- **R-REP-01** — le Mission Report est créé automatiquement (Unpublished), jamais généré à la main.
- **R-REP-02** — visibilité org-wide seulement après `Published`.
- **R-REP-03 / R-ACC-05** — publication / dépublication réservée aux admins DataDoc (P07).
- **R-MIS-03 / R-ARC-01** — archivage uniquement si mission `Executed` **et** Mission Report existant.
- **R-ARC-02** — l'archive est préservante (source de record) ; le lien calendaire pointe vers l'archive.
- **R-FIN-01** — une seule version faisant foi par (mission, type) ; l'archive s'y aligne.
- **R-MIS-05 / R-AUD-01** — toute transition d'état et toute publication sont journalisées (qui / quand / version).
- **R-SGN-01 / R-MIS-02** (amont) — la mission n'a pu être livrée qu'après sign-off approuvé.

## Accessibilité du parcours

- Formulaire `DecisionCapture` entièrement navigable au clavier ; labels explicites, erreurs
  annoncées en région live.
- Les modales de confirmation de publication/dépublication piègent le focus, se ferment par
  Échap et exposent un `aria-describedby` décrivant la portée org-wide.
- Le bouton « Archiver » désactivé porte un `aria-disabled` et une explication accessible
  (tooltip + texte associé) : la raison du blocage est lue par le lecteur d'écran.
- `StatusBadge` (états mission et report) annonce l'état canonique (EN) via `aria-label` FR,
  jamais la couleur comme seul porteur d'information.
- Cibles tactiles ≥ 44 px ; respect de `prefers-reduced-motion` sur l'ouverture des modales.

## Questions ouvertes

- Jeu de métadonnées / tags minimal à l'archivage utile à la recherche (BC-07) — renvoi
  `@architecte-metier` / `@ux` (repris comme entrée du Parcours 6).
- La dépublication doit-elle exiger un motif tracé (comme le renvoi de sign-off) ? Défaut
  proposé : motif recommandé non bloquant — à confirmer `@po`.
- Périmètre exact de l'action de publication : uniquement depuis l'écran 13 (Administration) ou
  aussi in-situ depuis l'écran 10 sous rôle P07 ? Le flow prévoit les deux points d'entrée sans
  dupliquer la garde d'accès.
