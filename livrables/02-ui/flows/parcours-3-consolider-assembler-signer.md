# Flow : Consolider, assembler et faire signer le package de mission

**Agent**: @ui-designer
**Parcours UX source**: Parcours 3 (primaire) — `../../02-ux/user-journeys.md` (étapes 7-8 du parcours mission ; P03, P02, P06)
**Écrans impliqués**:
- [Espace mission (workspace)](../ecrans/espace-mission-workspace.md) — écran 4 (hub, onglets Documents / Logistique)
- [Consolidation & assemblage du document final](../ecrans/consolidation-assemblage-document.md) — écran 7
- [Sign-off (approbation)](../ecrans/sign-off-approbation.md) — écran 8
- (logistique spécialisée P06 : onglet **Logistique** de l'[espace mission](../ecrans/espace-mission-workspace.md), cloisonné par domaine)

**Personas**:
- **P03 (DSG / pivot DataDoc)** — rassemble, consolide, assemble, marque la version faisant foi, soumet, livre le package.
- **P06 (Mission / Protocole / RH / Finance)** — rattache le matériel spécialisé, cloisonné par domaine.
- **P02 (SGM — approbateur)** — relit, approuve ou renvoie pour correction.

**Status**: Draft

## Objectif du flow

Conduire une mission de l'état « inputs reçus dispersés » à un **package de mission verrouillé, univoque et prêt pour le SG**, en passant par : consolidation des Contributions reçues → assemblage d'un `FinalDocument` → marquage de la **version faisant foi** (RUX3, R-FIN-01) → rattachement du matériel spécialisé cloisonné (RUX4) → soumission au sign-off sur une **version figée** (R-FIN-04) → décision d'approbation tracée (R-SGN-01/02) → package verrouillé consultable par P01. Le flow garantit qu'à aucun moment plusieurs versions ne peuvent être confondues et qu'aucune version non approuvée ne peut être transmise au SG.

## Préconditions

- La mission existe et son workspace est provisionné (`MissionWorkspace`, R-MIS-01) ; `EngagementDecision = Approved` (R-ENG-04).
- Statut de mission courant : `InPreparation` (Mission Lifecycle Status, BC-02).
- Au moins une `Contribution` est `Submitted` et `selectableForAssembly = true` (R-CON-03). Sinon, l'écran 7 affiche l'état `[vide]` et renvoie vers le suivi des demandes (parcours 2).
- L'Access Profile actif de P03 autorise la consolidation/assemblage (BC-08, R-ACC-02).
- Pour le matériel `HighlyConfidential` : seul le P06 du domaine concerné y a accès (R-ACC-04).

## Étapes (chemin nominal)

| # | Acteur | Écran | Action UI | Composant | Transition d'état / Domain Event | Écran suivant |
|---|---|---|---|---|---|---|
| 1 | P03 | [Espace mission](../ecrans/espace-mission-workspace.md) (onglet Documents) | Ouvrir le workspace, consulter les inputs reçus | `TabbedWorkspace` + `RequestTable` (statut `Submitted` / `NoInputsIntended` / en retard) | — (lecture) | Espace mission |
| 2 | P03 | [Espace mission](../ecrans/espace-mission-workspace.md) | Lancer « Consolider / assembler » | Action primaire de l'onglet Documents | — | [Consolidation & assemblage](../ecrans/consolidation-assemblage-document.md) |
| 3 | P03 | [Consolidation & assemblage](../ecrans/consolidation-assemblage-document.md) | Sélectionner les Contributions à intégrer (multi-sélection) | `AssemblyPanel` (liste des inputs `selectableForAssembly`, source Department) | garde **R-CON-03** (seules `Submitted` + sélectables) | Consolidation & assemblage |
| 4 | P03 | [Consolidation & assemblage](../ecrans/consolidation-assemblage-document.md) | Ordonner les sections, choisir type/regroupement, prévisualiser | `AssemblyPanel` (ordre, `DocumentType`, `Grouping`, aperçu in-app) | — (état local `[assemblage]`) | Consolidation & assemblage |
| 5 | P03 | [Consolidation & assemblage](../ecrans/consolidation-assemblage-document.md) | « Assembler » (Generate Document) | CTA d'assemblage (`DocumentAssemblyService`) | **`DocumentAssembled`** (BC-04, R-FIN-02) | Consolidation & assemblage `[succès]` |
| 6 | P03 | [Consolidation & assemblage](../ecrans/consolidation-assemblage-document.md) | « Marquer comme version faisant foi » | `SourceOfTruthBadge` (bascule) | **`FinalDocumentVersionSuperseded`** sur l'ancienne version ; **R-FIN-01** (une seule `isCurrentSourceOfTruth`), **R-MIS-04** (un seul package faisant foi) | Consolidation & assemblage |
| 7 | P06 | [Espace mission](../ecrans/espace-mission-workspace.md) (onglet Logistique) | Rattacher les éléments logistique/protocole/RH/finance | `TabbedWorkspace` onglet Logistique cloisonné + `ConfidentialityBanner` | `LogisticsItem` attaché (BC-02) ; **R-ACC-04** (cloisonnement par domaine, RUX4) | Espace mission |
| 8 | P03 | [Consolidation & assemblage](../ecrans/consolidation-assemblage-document.md) | « Soumettre au sign-off » | CTA de soumission | **version figée R-FIN-04** ; `MissionLifecycleStatus` → `AwaitingSignOff` ; **`ApprovalRequested`** (BC-05) | [Sign-off](../ecrans/sign-off-approbation.md) |
| 9 | P02 | [Sign-off](../ecrans/sign-off-approbation.md) | Ouvrir, relire l'aperçu de la version figée + métadonnées de version | `SignOffPanel` (aperçu in-app) + `SourceOfTruthBadge` | `SignOff` : `Requested` → `InReview` (**`startReview`**) | Sign-off |
| 10 | P02 | [Sign-off](../ecrans/sign-off-approbation.md) | « Approuver » | `SignOffPanel` (décision `ApprovalDecision` immuable) + `AuditTrail` | `SignOff` → `Approved` (**`ApprovalGranted`**) ; **R-SGN-01/02** ; émet **`PackageReadyForTransmission`** ; `MissionLifecycleStatus` → `SignedOff` | Sign-off `[succès]` |
| 11 | P03 | [Espace mission](../ecrans/espace-mission-workspace.md) (onglet Documents) | « Marquer le package prêt pour le SG » | `MissionHeader` (`StatusBadge`) + `SourceOfTruthBadge` verrouillé | `MissionLifecycleStatus` → `Delivered` (garde **R-MIS-02** : sign-off `Approved`) ; **`MissionPackageDelivered`** | Espace mission (package verrouillé, consultable P01) |

## Branches et cas alternatifs

| Condition | Comportement UI | État résultant |
|---|---|---|
| **Renvoyé pour correction** (P02 clique « Renvoyer pour correction » + motif) | `SignOffPanel` exige un motif (bloquant : « Indiquez le motif du renvoi pour correction. ») ; motif poussé à P03 via `NotificationCenter` ; l'`AuditTrail` conserve la décision `ChangesRequested` immuable | `SignOff` → `ChangesRequested` (**`ChangesRequested`**) ; `MissionLifecycleStatus` retourne à `InPreparation` ; le badge du document repasse « À corriger » |
| **Nouvelle version après renvoi** (P03 corrige et ré-assemble) | Retour écran 7 : toute modification crée une **nouvelle version** ; l'ancienne est superseded (conservée, non courante). Nouveau « Marquer version faisant foi » puis nouvelle soumission | Nouvelle `DocumentVersion` faisant foi ; **`FinalDocumentVersionSuperseded`** ; **nouveau `SignOff` obligatoire (R-SGN-03)** — l'approbation antérieure n'est jamais reportée |
| **Logistique RH/Finance/protocole cloisonnée** (approbateur ou contributeur non habilité) | L'onglet/section Logistique hors périmètre **n'est pas rendu** (pas grisé, pas de fuite d'existence) ; `ConfidentialityBanner` rouge « Fortement confidentiel » pour l'habilité | Cloisonnement appliqué (**R-ACC-04**, RUX4) ; aucune fuite de titre/contenu sensible |
| **Sign-off à 1 niveau** (défaut MVP, R-SGN-04) | `SignOffPanel` affiche une seule étape d'approbation ; `Approved` déclenche directement `PackageReadyForTransmission` | `SignOff` mono-étape → `Approved` |
| **Sign-off à 2 niveaux** (q2 : relecture DSG puis validation SGM) | `SignOffPanel` affiche la piste multi-étapes ; `Approved` n'est atteint qu'après la dernière étape ; `AuditTrail` liste chaque approbateur/horodatage/version | `SignOff` multi-étapes ; `PackageReadyForTransmission` émis uniquement à la dernière approbation |
| **Rejet** (P02 rejette, hors renvoi) | `SignOffPanel` enregistre `Rejected` (immuable) ; P03 notifié | `SignOff` → `Rejected` ; toute reprise exige une nouvelle version **et** un nouveau SignOff (R-SGN-03) |
| **Aucun input reçu sélectionnable** | Écran 7 en `[vide]` : « Sélectionnez au moins un input » / renvoi vers le suivi des demandes | Pas d'assemblage possible (garde R-CON-03) — jamais de cul-de-sac (principe 4) |
| **Conflit de version détecté** | Bandeau écran 4 : « Une version plus récente existe. » ; blocage de l'action sur version périmée | Empêche la coexistence ambiguë (RUX3, R-FIN-01) |

## Moments de vérité UX

1. **Marquer la version faisant foi** (étape 6) — le `SourceOfTruthBadge` doit rendre la source unique **univoque et non ambiguë** (RUX3, principe 2 du design system). C'est le pivot anti-confusion du parcours.
2. **Soumettre au sign-off = figer la version** (étape 8) — l'UI doit signaler explicitement que le contenu est désormais **immuable** (R-FIN-04) : toute correction créera une nouvelle version.
3. **Décision d'approbation tracée** (étapes 10 / renvoi) — la trace qui/quand/quelle version (`AuditTrail`, R-SGN-02) est affichée là où la décision se prend (principe 7 « trace et responsabilité lisibles »).
4. **Package verrouillé prêt pour le SG** (étape 11) — le badge de statut global doit rendre impossible la livraison d'une mauvaise version (R-MIS-02) ; verrou visible et définitif pour cette version.
5. **Renvoi = nouveau cycle complet** — l'UI doit rendre évident qu'un renvoi impose une nouvelle version puis un **nouveau** sign-off (R-SGN-03), jamais un report d'approbation.

## États et feedbacks transverses

- **Chargement** : `[chargement]` pendant l'assemblage (étape 5) — doit rester fluide, aperçu in-app (pas de service externe, résidence M365).
- **Vide** : `[vide]` écran 7 quand aucune Contribution sélectionnable → renvoi vers le suivi des demandes.
- **Succès** : `[succès]` « Document final généré » (badge faisant foi appliqué) ; « Approbation demandée / accordée » ; « Package prêt pour le SG ».
- **Erreur** : assemblage sans input (« Sélectionnez au moins un input ») ; renvoi/rejet sans motif (bloquant) ; conflit de version.
- **Permission refusée** : `PermissionDeniedState` avec action de sortie si P03/P02 non habilité sur le workspace (R-ACC-02/06).
- **Cloisonné** : `[cloisonné]` — matériel et sections hors périmètre non rendus (R-ACC-04).
- **Notifications** : `ApprovalRequested`, `ChangesRequested`, `ApprovalGranted` remontent dans le `NotificationCenter` regroupées par mission (anti-surcharge RUX6, min. nécessaire R-NOT-01).

## Règles métier appliquées (invariants)

- **R-CON-03** — seules les Contributions `Submitted` et `selectableForAssembly` sont consommées à l'assemblage (étape 3).
- **R-FIN-01** — une seule version `isCurrentSourceOfTruth` par (mission, type[, regroupement]) ; assembler supersede l'ancienne (étape 6).
- **R-FIN-02** — un `FinalDocument` assemblé n'est composé que de Contributions conformes (étape 5).
- **R-FIN-04** — la soumission au sign-off **fige** le contenu de la version (immutabilité) (étape 8).
- **R-MIS-02** — pas de passage à `Delivered` sans sign-off `Approved` (étape 11).
- **R-MIS-04** — un seul Mission Package marqué source de vérité à tout instant.
- **R-SGN-01** — pas de transmission au SG sans `SignOff` `Approved` sur **cette version exacte** (étape 10 → 11).
- **R-SGN-02** — chaque décision est immuable et enregistre approbateur / horodatage / version (audit BC-10, R-AUD-01).
- **R-SGN-03** — après `ChangesRequested`/`Rejected`, nouvelle version = **nouveau** SignOff (branche renvoi).
- **R-SGN-04** — profondeur du workflow paramétrable 1 ou 2 niveaux (branches sign-off).
- **R-ACC-04** — matériaux `HighlyConfidential` (RH/Finance/protocole) restreints aux rôles autorisés dès le MVP (étape 7, RUX4).
- **R-MIS-05** — toute transition d'état émet un événement journalisable (BC-10).

## Accessibilité du parcours

- **Statuts jamais portés par la seule couleur** : chaque `StatusBadge` / `SourceOfTruthBadge` combine couleur + libellé + icône ; rôle ARIA annonçant l'état (design system, accessibilité).
- **Décisions au clavier** : les CTA « Assembler », « Marquer version faisant foi », « Soumettre », « Approuver », « Renvoyer » sont atteignables au clavier ; les modales de motif piègent le focus et se ferment par Échap.
- **Motif de renvoi** : champ requis annoncé par région live ; message d'erreur associé programmatiquement au champ.
- **Confidentialité annoncée** : `ConfidentialityBanner` annonce le niveau (aria) ; contenu cloisonné non rendu (pas seulement masqué visuellement).
- **Aperçus in-app** : rendus dans la plateforme (résidence M365), redimensionnables jusqu'à 200 % sans perte de fonction.

## Questions ouvertes

- **q2 (profondeur sign-off) — tranché (DEC-0016)** : **multi-étapes configurable** (1 à N étapes, ex. DSG puis SGM) ; n'impacte pas la structure des écrans (indicateur « Étape k/n »). Configuration par défaut à cadrer @po/@security-architect (G3/G4).
- Un seul `FinalDocument` par mission ou plusieurs typés (speech + briefing note + talking points) ? Le flow suppose plusieurs documents finaux typés ; à confirmer @architecte-metier.
- Le « package prêt pour le SG » (étape 11) est-il une action explicite de P03 ou automatiquement déclenché par `PackageReadyForTransmission` ? Hypothèse : action explicite tracée. À confirmer @po.
