# DEC-0072 : Promouvoir les actions d'écriture dans la matrice d'autorisation partagée ?

**Statut**: Décidé
**Soulevé par**: @developpeur
**Décidé par**: Chef de projet
**Date**: 2026-07-02T17:33:51.111Z
**Phase**: G5

## Contexte

Le module d'accès (BC-08) expose une liste fermée d'actions autorisables. Or 4 modules (planning, mission, demandes, documents) ont dû créer chacun leur propre petite règle d'autorisation locale car leurs actions d'écriture n'y figuraient pas. Résultat : la règle d'accès n'est plus définie à un seul endroit. Faut-il remonter ces actions dans la matrice d'autorisation unique (un seul point de vérité, recommandé) ou tolérer des règles locales par module ?

## Décision

**Promouvoir les actions d'écriture dans la matrice d'autorisation partagée (point de vérité unique).**
Décision déléguée (answers.json `DEC-0072`), tranchée par @developpeur au mieux.

Les capacités d'écriture des modules BC-01 (planning), BC-02 (mission), BC-03 (demandes) et BC-04
(documents) sont ajoutées à l'ensemble fermé `AccessAction` et déclarées dans `AuthorizationMatrix.Default()`
(source de vérité role × action, refus par défaut). Actions promues :
`RegisterInvitation`, `DecideEngagement`, `ManageMeetings`, `ProvisionMission`, `TransitionMission`,
`AttachLogistics`, `CreateInputRequest`, `CancelRequest`, `ReturnForRevision`, `ConsolidateContributions`,
`AssembleFinalDocument`, `UploadFinalDocument`, `MarkSourceOfTruth`, `SubmitForSignOff`.

### Justification

- Aligne le projet sur `security.md` / SEC-REQ-05..10 : une seule matrice role × action, testable, sans
  règle d'autorisation dupliquée susceptible de dériver entre modules.
- Le cloisonnement Department et l'habilitation « sur la mission » (ACL de ressource) restent appliqués
  **en plus** par la garde — la matrice ne porte que la **capacité de base**.

### Alternatives écartées

- *Tolérer des règles locales par module* : rejetée — c'est précisément la dispersion qui a motivé la
  question (règle d'accès non définie à un seul endroit).

### Conséquences / phasage

- **Fait en G5** : l'énumération `AccessAction` et `AuthorizationMatrix.Default()` deviennent la source de
  vérité (ajout additif, compile sans casser les lanes).
- **À l'intégration transverse (avant G6)** : migrer les politiques de commande locales (`*CommandPolicy`)
  pour qu'elles consomment `AuthorizationMatrix.IsPermitted` sur la capacité, en ne conservant localement
  que les contrôles de ressource (ownership, cloisonnement, habilitation mission). Ce refactor change des
  signatures de constructeur et doit être validé par les tests exécutés en CI (cf. R-G5-04).

## Statut de traitement
Appliqué (code + doc). Reporté dans `agent-io/resolutions.json`.
