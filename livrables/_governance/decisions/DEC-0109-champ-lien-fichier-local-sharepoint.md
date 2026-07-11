# DEC-0109 : Champ « chemin / lien fichier » (local en dev, URL SharePoint en prod) sur contribution/document

**Statut**: Accepted — arbitrée par le porteur / Chef de projet le 2026-07-07
**Soulevé par**: @po (revue des parcours utilisateurs 2026-07, Sujet 4 ④)
**Décidé par**: Porteur / Chef de projet (arbitrage humain, 2026-07-07) — débloque US-046
**Date**: 2026-07-07
**Phase**: G4 (backlog) — impacte G3/architecture

## Contexte

La revue des parcours (Sujet 4, ④) demande que chaque **contribution** et chaque **document/version**
porte un champ **« chemin / lien »** vers le fichier source réel. Ce besoin est **implicite dans
l'existant** (`Input client/07_processus_et_workflows.md:22` — SharePoint) mais **n'a jamais été posé
comme exigence UI**. C'est donc un besoin **à formaliser** (changement de périmètre mineur).

Décision d'implémentation **validée par l'humain** en revue :
- chemin **local** en environnement de développement, **URL SharePoint** en production ;
- renseigné **au moment de la contribution / de l'upload** ;
- **stocké tel quel** (pas de réécriture serveur) ;
- **affiché comme lien ouvrable**.

Le MVP ne récupère, ne rend ni ne valide le **contenu** du fichier pointé (distinct de l'aperçu
structuré, US-045) : il conserve et affiche le **lien**.

## Décision (proposée)

Ajouter, au MVP, un champ **« chemin / lien »** (chaîne, optionnel) porté par la **Contribution** (BC-03)
et le **Document/DocumentVersion** (BC-04), avec le comportement ci-dessus. Portée par **US-046**.

Garde-fous de sûreté d'affichage (non négociables) :
- valider le **schéma** contre une liste autorisée (`https` ; `file`/UNC en dev uniquement) ;
- **rejeter/neutraliser** `javascript:` et schémas dangereux ;
- **neutraliser au sink** au rendu (ADR-013) ; lien avec `rel="noopener noreferrer"` ;
- garde d'accès serveur + cloisonnement (US-003) ; journaliser la saisie/modification du lien.

## Alternatives considérées

- **Ne pas formaliser (statu quo)** — rejeté : le lien vers le fichier source réel est perdu, la
  plateforme n'offre pas de pont vers M365/SharePoint attendu par les utilisateurs.
- **Intégrer M365/Graph pour résoudre/embarquer le fichier au MVP** — rejeté au MVP : dépend de
  Graph/Managed Identity post-MVP (DEC-0077) ; disproportionné. Conservé post-MVP.
- **Valider l'existence de la cible** — rejeté au MVP : le lien est **informatif** ; la validation se
  limite à la sûreté d'affichage.

## Conséquences

- **+** Pont explicite vers le fichier source (dev local / prod SharePoint) sans intégration lourde.
- **+** Sûreté d'affichage encadrée (schéma, neutralisation, `noopener`), cloisonnement respecté.
- **−** Ajout d'un champ de domaine sur Contribution et Document/Version (impact modèle — @architecte-technique).
- **−** Le lien peut pointer vers une cible inaccessible/obsolète (informatif au MVP) ; documenté comme limite.

## Agents impactés

@sponsor / Chef de projet (arbitrage), @architecte-technique (champ de domaine, stockage, validation de
schéma), @developpeur (US-046), @security-architect (schéma autorisé + neutralisation + cloisonnement),
@ui-designer (saisie sur draftzone/assemblage, affichage du lien), @qa (abuse cases schéma dangereux).
