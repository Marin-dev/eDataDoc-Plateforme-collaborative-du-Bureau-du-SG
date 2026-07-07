# Écran : Consolidation & assemblage du document final

**Agent**: @ui-designer
**Source UX**: wireframe écran 7 (Consolidation & assemblage du document final)
**Source domaine**: BC-04 Document Production & Assembly (Aggregate `FinalDocument`, Domain Service `DocumentAssemblyService`) ; VO `DocumentType`, `Grouping`, `DocumentVersion` ; invariants R-FIN-01, R-FIN-02, R-FIN-04 ; BC-03 Contribution (R-CON-03, sélectabilité) ; BC-02 Mission Orchestration (R-MIS-04, un seul package faisant foi) ; BC-08 (cloisonnement des inputs) ; BC-05 (soumission au sign-off)
**Persona**: P03 (DSG / pivot DataDoc — orchestrateur de la mission)
**User Story / Flow**: Parcours 3 « Consolider / assembler / sign-off ». Route `/missions/{id}/documents/assembler`. Enchaîne vers l'écran 8 (sign-off).
**Prototype**: `/livrables/02-ui/prototypes/consolidation-assemblage-document.html` (production-grade, 5 états démontrés)
**Status**: Ready for review

## Intention

Permettre à P03 de **sélectionner les Contributions reçues**, d'en **ordonner les sections**, de **prévisualiser** puis d'**assembler** un `FinalDocument`, et enfin de **marquer la version faisant foi** (RUX3, R-FIN-01) avant de la soumettre au sign-off. L'assemblage est **simple au MVP** (pas d'automatisation OpenXML avancée). L'écran rend la version qui fait foi **toujours évidente** (`SourceOfTruthBadge`, principe 2) et empêche toute ambiguïté de version.

## Layout

Ouvert depuis le workspace mission (écran 4, onglet Documents). `MissionHeader` en tête (titre, type, dates, `StatusBadge` global, `ConfidentialityBadge`). `ConfidentialityBanner` si la mission est Confidentielle / Fortement confidentielle.

Corps en `AssemblyPanel`, trois zones :

- **Gauche — Inputs reçus / Received inputs** (≈ 35%) : liste des Contributions **sélectionnables** (R-CON-03), une par Department source, avec statut, Department, deliverable et pastille de confidentialité. Cases à cocher. En-tête : sélecteur de `DocumentType` (Speech / Briefing Note / Talking Points / Key Issues / Context Document / Biography / Other) et de `Grouping` (Par type / Par sujet clé / Par réunion / Par direction).
- **Centre — Ordre des sections / Section order** (≈ 30%) : liste réordonnable (drag & drop + boutons monter/descendre, accessibles clavier) des inputs sélectionnés dans l'ordre du document final.
- **Droite — Aperçu / Preview** (≈ 35%) : rendu du document final assemblé, en lecture ; bloc version en pied avec `SourceOfTruthBadge` et le CTA « Marquer comme version faisant foi ». **Impl MVP (ADR-028)** : aperçu **léger in-app** (récapitulatif ORDONNÉ des sections retenues — Direction source + libellé + rang), aucun contenu binaire récupéré ; le rendu binaire complet (`getAssemblyPreview` via viewer M365/SharePoint) reste un **seam** livré avec l'intégration Graph (post-MVP).

Barre d'actions basse : « Assembler / Generate Document » (assemblage), puis « Marquer version faisant foi » et « Soumettre au sign-off / Submit for sign-off » (-> écran 8).

## Composants

| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `MissionHeader` | Contexte mission + statut global | `MissionWorkspace` | par `MissionLifecycleStatus` | Statut attendu ici : InPreparation -> PackageAssembled |
| `ConfidentialityBanner` | Niveau de confidentialité du contenu assemblé | `ConfidentialityLevel` | Public (masqué) / Confidentiel / Fortement confidentiel | En tête ; annoncé lecteur d'écran |
| `AssemblyPanel` | Sélection inputs + ordre + aperçu | Contributions sélectionnables, `DocumentType`, `Grouping` | vide / sélection / assemblage / succès | Consomme R-CON-03 ; produit un `FinalDocument` (R-FIN-02) |
| Liste **Inputs reçus** (`RequestTable` en mode sélection) | Contributions `Submitted` + `selectableForAssembly` | `Contribution[]` (filtrées R-CON-03 + droits) | vide / disponibles / partiellement sélectionnées | N'affiche que les inputs consommables ; les non-`selectableForAssembly` (reset R-CON-02) sont exclus/désactivés avec explication |
| Sélecteur `DocumentType` / `Grouping` | Critère d'assemblage/regroupement | VO `DocumentType`, `Grouping` | défaut / choisi | Un `FinalDocument` par (Mission, DocumentType[, grouping]) — cadre R-FIN-01 |
| Zone **Ordre des sections** | Réordonner les sections | inputs sélectionnés | vide / ordonné | Drag & drop **et** commandes clavier (monter/descendre) |
| Aperçu / Preview | Rendu du document assemblé | `FinalDocument` (brouillon d'assemblage) | vide / généré / obsolète | Rendu **dans la plateforme** (M365/SharePoint), pas de service externe (G0 q8) |
| `SourceOfTruthBadge` | Marqueur univoque « Version faisant foi » | `isCurrentSourceOfTruth`, `version`, date | faisant foi / version antérieure / en attente d'approbation | Composant premier (RUX3) ; marquage applique R-FIN-01 (supersession) |
| CTA « Assembler / Generate Document » | Lance `DocumentAssemblyService` | inputs sélectionnés, type, grouping | actif si >=1 input / désactivé sinon | Émet `DocumentAssembled` |
| CTA « Marquer version faisant foi » | Fixe la version courante | `FinalDocument` | disponible après assemblage | Une seule version faisant foi par (mission, type) — supersède la précédente (conservée) |
| CTA « Soumettre au sign-off » | Passe au sign-off | `FinalDocId@version` | disponible sur version marquée | Fige le contenu (R-FIN-04) ; émet `ApprovalRequested` (BC-05) -> écran 8 |
| `EmptyState` / `ErrorState` | États transverses avec sortie | message + CTA | — | Vide -> renvoi vers suivi des demandes (écran 11) |

## Alignement domaine

- **Termes métier utilisés**: Contribution (Inputs Received), Final Document, Document Assembly / Generate Document, Document Type, Grouping, Source of Truth (Version faisant foi), Document Version, Mission Package. Libellés FR + noms canoniques EN (décision d2 / DEC-0021 : bilingue).
- **Règles métier visibles ou protégées**:
  - R-CON-03 : seules les Contributions `Submitted` **et** `selectableForAssembly` sont consommables — la liste n'expose que celles-ci.
  - R-FIN-02 : un `FinalDocument` `origin = Assembled` n'est composé que de Contributions conformes à R-CON-03.
  - R-FIN-01 : pour un couple (Mission, DocumentType[, grouping]), **une seule** version `isCurrentSourceOfTruth` ; marquer une nouvelle version supersède la précédente (conservée, non courante).
  - R-FIN-04 : la soumission au sign-off **fige** le contenu de la version (immutabilité) ; toute modification ultérieure crée une nouvelle version.
  - R-MIS-04 : au niveau package, un seul Mission Package faisant foi à la fois (cohérent avec le badge).
- **Domain Events ou statuts exposés**: `DocumentAssembled`, `FinalDocumentVersionSuperseded` (BC-04) ; `ApprovalRequested` (BC-05) à la soumission ; statut mission passant `PackageAssembled` puis `AwaitingSignOff`.
- **Bounded Context concerné**: BC-04 (cœur d'assemblage), consommant BC-03 (R-CON-03), interagissant avec BC-02 (statut/package) et BC-05 (soumission), sous gardes BC-08.

## Liaison données

Client API : `documentsApi` (+ lecture `requestsApi` pour les contributions, `missionApi` pour l'en-tête), instanciés dans `src/web/src/app/apis.ts`.

| Zone / composant | Agrégat & BC | Client API + opération (contrat cible) | Champs consommés | Action / événement |
|---|---|---|---|---|
| `MissionHeader` + `ConfidentialityBanner` | `MissionWorkspace` (BC-02) | `missionApi.getWorkspace(missionId)` | `title`, `type`, `dates`, `lifecycleStatus`, `confidentialityLevel` | lecture |
| Liste **Inputs reçus** (colonne gauche) | `Contribution` (BC-03) | `requestsApi.listAssemblableContributions(missionId)` — projection **filtrée R-CON-03 + droits** | `contributionId`, `sourceDepartment`, `deliverableLabel`, `status=Submitted`, `selectableForAssembly=true`, `confidentialityLevel` | sélection (checkbox) |
| Sélecteurs `DocumentType` / `Grouping` | VO `DocumentType`, `Grouping` (BC-04) | — (état local, envoyé à l'assemblage) | valeur choisie | paramètre d'assemblage |
| Ordre des sections | ordre de composition (BC-04) | — (état local, envoyé à l'assemblage) | `orderedContributionIds[]` | réordonnancement (clavier + DnD) |
| Aperçu / `SourceOfTruthBadge` | `FinalDocument@version` (BC-04) | `documentsApi.getAssemblyPreview(missionId, draftId)` | `version`, `isCurrentSourceOfTruth`, contenu rendu M365 | lecture |
| CTA « Assembler » | `FinalDocument` (BC-04) | `documentsApi.assemble(missionId, { documentType, grouping, orderedContributionIds })` | retourne `finalDocId@version` | émet `DocumentAssembled` |
| CTA « Marquer version faisant foi » | `FinalDocument` (BC-04) | `documentsApi.markSourceOfTruth(finalDocId, version)` | `isCurrentSourceOfTruth=true` | émet `FinalDocumentVersionSuperseded` (supersession atomique, R-FIN-01) |
| CTA « Soumettre au sign-off » | `SignOff` cible (BC-05) | `documentsApi.submitForSignOff(finalDocId, version)` | fige la version (R-FIN-04) | émet `ApprovalRequested` → écran sign-off |

**Règles rôle / confidentialité (à appliquer côté service, pas seulement UI)** :
- N'exposer que les `Contribution` `Submitted` **et** `selectableForAssembly` (R-CON-03) et dans le périmètre de droits du profil (cloisonnement BC-08 / R-ACC-04) — les autres **ne sont pas renvoyées**.
- Seul un profil habilité sur la mission (typiquement P03/DSG) peut assembler/marquer/soumettre ; sinon état « Accès refusé ».
- Une seule version faisant foi par (Mission, DocumentType[, grouping]) — R-FIN-01 / R-MIS-04.

## États de l'écran

- **Chargement**: squelette des trois zones ; liste des inputs en cours de récupération.
- **Vide**: aucun input reçu -> `EmptyState` « Aucun input reçu pour l'instant / No inputs received yet » + CTA vers le **suivi des demandes** (écran 11) — pas de cul-de-sac.
- **Succès**: après assemblage, aperçu généré ; après marquage, `SourceOfTruthBadge` « Version faisant foi » appliqué ; message « Document final généré ». Après soumission : confirmation + redirection vers le sign-off (écran 8).
- **Erreur**:
  - Assemblage sans input sélectionné : « Sélectionnez au moins un input / Select at least one input » (CTA « Assembler » désactivé tant que 0 sélection).
  - Conflit de version (une version plus récente existe) : bandeau « Une version plus récente existe » empêchant un marquage obsolète (protège RUX3 / R-FIN-01).
  - Échec d'assemblage : `ErrorState` inline, sélection conservée, CTA « Réessayer ».
- **Permission refusée**: P03 non habilité sur la mission -> `PermissionDeniedState` + retour au calendrier/missions. Inputs hors périmètre de droits **non listés** (cloisonnement, pas de fuite).
- **Offline / dégradé**: non prioritaire (desktop-first, session longue) ; en cas de perte réseau, la sélection/ordre local n'est pas perdu, réessai possible.

## Responsive

Desktop-first (densité d'information, sessions longues P03). Largeur cible `layout.appMaxWidth`. Sous 1100 px, les trois zones s'empilent : Inputs -> Ordre -> Aperçu, avec la barre d'actions collée en bas. Sous 900 px : `SideNav` en hamburger. Réordonnancement toujours réalisable au clavier.

## Accessibilité

- Réordonnancement des sections : alternative clavier obligatoire (boutons monter/descendre + annonce `aria-live` de la nouvelle position) en complément du drag & drop.
- `SourceOfTruthBadge` : état annoncé (« version faisant foi » / « version antérieure » / « en attente d'approbation ») ; jamais couleur seule (libellé + icône).
- Cases de sélection des inputs : labels explicites (Department + deliverable) ; focus visible.
- Aperçu : contenu textuel accessible (pas d'image-only) ; contraste AA.
- `ConfidentialityBanner` annoncé au lecteur d'écran.

## Données sensibles affichées

- Contenu du **document final** (Confidentiel à Fortement confidentiel) et des Contributions sources : `ConfidentialityBanner` obligatoire ; rendu **dans la plateforme** M365/SharePoint, aucune sortie de l'écosystème (G0 q8).
- Cloisonnement des inputs par droit : P03 ne voit que les Contributions de son périmètre ; les matériaux `HighlyConfidential` (RH/Finance/protocole) restent restreints (R-ACC-04) même en assemblage.
- **À faire relire par @appsec-reviewer** : agrégation d'inputs de niveaux de confidentialité hétérogènes dans un même document final (niveau résultant + droits de lecture du document assemblé).

## Handoff développeur

- Liste des inputs : projection **filtrée R-CON-03** (uniquement `Submitted` + `selectableForAssembly`) **et** par droits d'accès ; ne pas renvoyer les Contributions non consommables ni hors périmètre.
- Un input passé `selectableForAssembly = false` (reset Draft, R-CON-02) doit disparaître ou être désactivé avec explication ; si présent dans un assemblage antérieur, signaler l'incohérence.
- « Assembler » -> `DocumentAssemblyService` par (DocumentType, Grouping) ; assemblage **simple** au MVP (concaténation ordonnée des sections), OpenXML avancé différé. Émet `DocumentAssembled`.
- « Marquer version faisant foi » -> `isCurrentSourceOfTruth = true` avec supersession atomique de la précédente pour le même (Mission, DocumentType[, grouping]) — R-FIN-01, émet `FinalDocumentVersionSuperseded`.
- « Soumettre au sign-off » -> **fige** la version (R-FIN-04) et crée un `SignOff` sur `FinalDocId@version` (BC-05) ; toute édition ultérieure crée une nouvelle version (nouveau sign-off requis, R-SGN-03).
- Un seul document final courant par type ; côté package, garantir R-MIS-04 (un seul package faisant foi).
- Libellés d'états et badge : consommer le mapping du design system (`FinalDocument` -> Source of Truth / version antérieure).

## Questions ouvertes

- **Un seul document final par mission ou plusieurs** (speech + briefing note + talking points) ? Défaut retenu par le domaine : plusieurs documents finaux typés — à confirmer @architecte-metier (impacte le sélecteur `DocumentType` et la notion de package).
- Regroupement (`Grouping`) exposé dès le MVP ou par défaut « Par type » uniquement ? (renvoi @po / @architecte-metier).
- Niveau de confidentialité résultant d'un document assemblant des inputs hétérogènes : hérité du plus élevé ? (renvoi @security-architect / @architecte-metier).
- Édition post-assemblage du contenu (retouche manuelle) vs assemblage pur : périmètre MVP ? (renvoi @architecte-metier — impacte R-FIN-04).
