# US-043 : Garantir la Source of Truth unique par mission

**Epic**: EPIC-04 — Production documentaire & Source unique de vérité (BC-04)
**Feature**: F04.2 — Source of Truth & versionnage
**Persona**: P03 — DSG/Advisor (consolide/assemble, demande l'approbation)
**Bounded Context**: BC-04 — Production documentaire
**Aggregate(s) touchés**: FinalDocument (isCurrentSourceOfTruth), MissionPackage
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant que P03 — DSG/Advisor, je veux garantir une seule version faisant foi par (mission, Document Type[, grouping]), afin que chacun sache sans ambiguïté quelle version est la référence.

## Contexte
Pour éviter toute confusion, une seule version d'un Final Document est « faisant foi » (Source of Truth) par couple (mission, type[, grouping]). Toute nouvelle version supersède la précédente, qui est conservée (historique) mais n'est plus courante. Un badge « Version faisant foi » (FR) est visible partout où le document apparaît ; s'il n'est pas encore signé, le badge indique « en attente d'approbation ». Cible KPI : K4 (100% des missions avec version univoque). Écrans : consolidation-assemblage-document et espace-mission-workspace (SourceOfTruthBadge).

## Invariants / règles métier
- R-FIN-01 : au plus une version `isCurrentSourceOfTruth = true` par (mission, Document Type[, grouping]).
- R-MIS-04 : le Mission Package référence, par type/grouping, la version faisant foi courante.
- Toute nouvelle version faisant foi bascule automatiquement l'ancienne en non-courante (conservée).

## Exigences non fonctionnelles
- Le SourceOfTruthBadge n'utilise jamais la couleur seule : libellé + icône (a11y AA).
- Le badge « en attente d'approbation » est distinct visuellement et textuellement de « Version faisant foi ».
- État Vide : aucune version faisant foi -> le workspace l'indique clairement.
- Le badge est cohérent partout (workspace, écran de consolidation, liste des documents).

## Exigences sécurité
- Autorisation : seul un P03 habilité peut produire/basculer la version faisant foi (vérification serveur réelle).
- Validation : SEC-REQ-22 — le domaine garantit qu'une seule `isCurrentSourceOfTruth` existe ; la bascule est atomique.
- Journalisation/audit : chaque bascule de Source of Truth est tracée (ancienne version, nouvelle version, qui/quand) en append-only.
- Classification : la version faisant foi hérite de la classification (C2/C3) la plus élevée de son contenu ; l'affichage du badge respecte le cloisonnement C3.
- Abuse case : tentative de forcer deux versions « faisant foi » simultanées -> rejetée par le domaine.

## Découpage Back / Front
- **Back** : R-FIN-01 (au plus une `isCurrentSourceOfTruth = true` par (mission, type[, grouping])) ; R-MIS-04 (Mission Package référence la version faisant foi courante) ; bascule atomique de l'ancienne version en non-courante conservée (SEC-REQ-22) ; autorisation P03 habilité vérifiée serveur ; journal append-only de chaque bascule (ancienne/nouvelle version, qui/quand) ; héritage de classification C2/C3 ; refus domaine de deux versions faisant foi simultanées.
- **Front** : écrans `02-ui/ecrans/consolidation-assemblage-document.md` et `02-ui/ecrans/espace-mission-workspace.md` — SourceOfTruthBadge cohérent partout (workspace, consolidation, liste), libellé « Version faisant foi » vs « en attente d'approbation » distincts textuellement, jamais couleur seule (icône + libellé, AA) ; états **Chargement** (badge/document en cours de résolution), **Vide** (aucune version faisant foi indiquée clairement), **Erreur** (échec de résolution du badge + Réessayer), **Permission refusée** (cloisonnement C3 respecté à l'affichage) ; composants `02-ui/ui-kit/` (SourceOfTruthBadge / StatusBadge).

## Critères d'acceptation
```gherkin
Scenario: [serveur] Nominal - nouvelle version supersède l'ancienne
Given un FinalDocument type "BriefingNote" version v1 est faisant foi pour M1
When une version v2 est produite et devient faisant foi
Then v2 est la seule version "isCurrentSourceOfTruth" pour (M1, BriefingNote)
And v1 est conservée mais marquée non-courante
And le badge "Version faisant foi" pointe sur v2 partout

Scenario: [front] Badge - document non signé
Given une version faisant foi non encore approuvée pour M1
When j'affiche le workspace mission
Then le badge indique "en attente d'approbation"
And le statut n'est jamais signalé par la couleur seule

Scenario: [front] Etat Vide - aucune version faisant foi
Given aucune version faisant foi n'existe pour M2
When j'affiche le workspace mission M2
Then l'absence de version faisant foi est indiquée clairement

Scenario: [serveur] Abuse - deux versions faisant foi simultanées
Given une version faisant foi v1 pour (M1, BriefingNote)
When une opération tente de marquer v2 faisant foi sans basculer v1
Then le domaine rejette l'opération (SEC-REQ-22 / R-FIN-01)
And l'incohérence n'est jamais persistée
```

## Hors périmètre
- Comparaison / diff de versions (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 3)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/consolidation-assemblage-document.md ; livrables/02-ui/ecrans/espace-mission-workspace.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-04/BC-05) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-22)
