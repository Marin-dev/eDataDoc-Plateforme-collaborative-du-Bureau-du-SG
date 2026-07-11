# US-050 : Demander l'approbation d'une version

**Epic**: EPIC-05 — Sign-off & Transmission au SG (BC-05)
**Feature**: F05.1 — Sign-off d'une version
**Persona**: P03 — DSG/Advisor (consolide/assemble, demande l'approbation)
**Bounded Context**: BC-05 — Sign-off & Approbation
**Aggregate(s) touchés**: SignOff
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

> **Complément (revue des parcours 2026-07 — Sujet 4, Porte #2)** : le modèle validé par l'humain
> précise l'amont de cette demande d'approbation : **P03 relit la version consolidée** (aperçu structuré,
> US-045) **avant de la soumettre** au sign-off. La demande d'approbation matérialise cette soumission.
> L'aval (P02 approuve ou renvoie avec commentaire) est porté par US-051 ; le renvoi produit une nouvelle
> version (US-054).

## User Story
En tant que P03 — DSG/Advisor, je veux demander l'approbation d'une version précise, afin de lancer le processus de Sign-off qui autorisera la transmission au SG.

## Contexte
Le DSG/Advisor soumet une version précise (FinalDocId@version ou MissionPackage@version) à l'approbation. Cela crée un SignOff au statut `Requested` et fige la version soumise (R-FIN-04, voir US-044). Le workflow est le plus simple possible : mono-étape par défaut, avec un moteur multi-étapes configurable de 1..N (DEC-0016, R-SGN-04). L'écran affiche le StatusBadge et « Étape k/n ». Écran : sign-off-approbation.

## Invariants / règles métier
- R-SGN-04 : profondeur du Sign-off configurable de 1 à N étapes ; défaut mono-étape.
- Lien R-FIN-04 : la version soumise est figée à la création du SignOff.
- Un SignOff est créé au statut `Requested` sur une cible = FinalDocId@version ou MissionPackage@version.
- Machine à états : `Requested` -> (startReview) -> `InReview`.

## Exigences non fonctionnelles
- « Étape k/n » visible dès la création (n = profondeur configurée, k = 1 au départ).
- État Chargement lors de la soumission ; État Erreur avec cause claire.
- Accessibilité : StatusBadge jamais couleur seule ; action de soumission opérable au clavier.

## Exigences sécurité
- Autorisation : seul un P03 habilité sur la mission peut demander l'approbation (vérification serveur réelle).
- Validation : la cible doit être une version figeable et existante ; sinon refus.
- Journalisation/audit : la demande est tracée (qui/quand/cible/version) en append-only, horodatage serveur.
- Classification : le SignOff hérite de la classification (C2/C3) de la version cible ; le cloisonnement C3 s'applique à sa visibilité.
- Abuse case : demander l'approbation d'une version inexistante ou non figeable -> refus.

## Découpage Back / Front
- **Back** : création d'un SignOff au statut `Requested` sur une cible FinalDocId@version ou MissionPackage@version ; R-SGN-04 (profondeur 1..N configurable, défaut mono-étape) ; figement de la version soumise (lien R-FIN-04, US-044) ; machine à états `Requested` -> `InReview` ; autorisation P03 habilité vérifiée serveur ; validation cible figeable et existante sinon refus ; journal append-only (qui/quand/cible/version, horodatage serveur) ; héritage classification C2/C3 et cloisonnement C3.
- **Front** : écran `02-ui/ecrans/sign-off-approbation.md` — action de soumission au Sign-off, StatusBadge (jamais couleur seule) et « Étape k/n » visible dès la création ; états **Chargement** (soumission en cours), **Vide** (aucune version faisant foi soumissible), **Erreur** (cause claire, aucune version figée), **Permission refusée** (soumission indisponible pour un P03 non habilité) ; composants `02-ui/ui-kit/` (StatusBadge, indicateur d'étape, bouton de soumission).

## Critères d'acceptation
```gherkin
Scenario: [front] Nominal - demande d'approbation mono-étape
Given je suis P03 habilité sur M1
And une version faisant foi v1 existe pour un FinalDocument de M1
When je demande l'approbation de FinalDocId@v1
Then un SignOff "Requested" est créé sur FinalDocId@v1
And v1 est figée
And "Étape 1/1" est affichée

Scenario: [front] Nominal - Mission Package multi-étapes configuré
Given un preset multi-étapes 1..N est configuré pour M1 (n=2)
When je demande l'approbation de MissionPackage@v1
Then un SignOff "Requested" est créé
And "Étape 1/2" est affichée

Scenario: [front] Etat Erreur - échec de soumission
Given je suis P03 habilité sur M1
When la soumission au Sign-off échoue
Then un message d'erreur explicite s'affiche
And aucune version n'est figée

Scenario: [serveur] Permission refusée - demande sur mission non habilitée
Given je suis P03 non habilité sur M9
When je tente de demander l'approbation d'une version de M9
Then le serveur refuse l'opération
And le refus est journalisé

Scenario: [serveur] Abuse - demander l'approbation d'une version inexistante
Given je référence une version inexistante ou non figeable
When je demande l'approbation
Then le serveur rejette la demande
And aucun SignOff n'est créé
And la tentative est journalisée
```

## Hors périmètre
- Routage dynamique par règles complexes (au MVP : presets, configuration admin — US-092).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 3)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/sign-off-approbation.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-04/BC-05) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-21, R-FIN-04)
