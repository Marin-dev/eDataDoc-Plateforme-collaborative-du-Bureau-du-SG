# US-046 : Lien / chemin de fichier sur contribution et document

**Epic**: EPIC-04 — Production documentaire & Source unique de vérité
**Feature**: F04.1 — Consolidation & assemblage (champ porté aussi par la Contribution, BC-03)
**Persona**: P04 — Contributeur (renseigne à la contribution) ; P03 — DSG/Advisor (renseigne à l'upload, consulte) ; P01/P02 (consultent le lien)
**Bounded Context**: BC-04 — Document Production & Assembly ; BC-03 — Contribution (champ sur la Contribution)
**Aggregate(s) touchés**: Contribution, FinalDocument / DocumentVersion
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

> **Origine** : Revue des parcours utilisateurs (2026-07) — Sujet 4, **lien fichier**. **BESOIN
> NOUVEAU / à formaliser** : implicite dans l'existant (`Input client/07_processus_et_workflows.md:22`
> — SharePoint), jamais posé comme exigence UI. Décision d'implémentation validée par l'humain :
> chaque document/contribution porte un champ **« chemin / lien »** — **chemin local en dev, URL
> SharePoint en prod** — renseigné au moment de la contribution/upload, **stocké tel quel**, et
> **affiché comme lien ouvrable**. **COMPLÈTE US-032 / US-041 / US-042.** **Changement de périmètre
> arbitré : DEC-0109 (Accepted 2026-07-07).**

## User Story
En tant que contributeur (P04) ou DataDoc (P03),
je veux renseigner et voir un lien/chemin de fichier sur une contribution ou un document,
afin d'accéder au fichier source réel (chemin local en dev, URL SharePoint en prod) depuis la plateforme.

## Contexte
Au MVP, le contenu binaire réel des documents vit hors de la base (M365/SharePoint en prod, système de
fichiers local en dev). Pour ne pas perdre le lien vers le fichier, chaque **Contribution** (à la
soumission, US-032) et chaque **Document/DocumentVersion** (à l'upload manuel, US-042, ou à l'assemblage,
US-041) porte un champ **« chemin / lien »** : une chaîne renseignée par l'utilisateur, **stockée telle
quelle** (chemin local `\\...` ou `file:///...` en dev, URL `https://...sharepoint...` en prod), et
**affichée comme lien ouvrable**. Le MVP ne récupère, ne rend ni ne valide le contenu du fichier pointé :
il conserve et affiche le lien. La validation se limite à la **sûreté d'affichage** (schéma autorisé,
neutralisation anti-injection) — pas à l'existence de la cible.

## Invariants / règles métier
- Le champ « chemin / lien » est **optionnel** au MVP mais, s'il est renseigné, il est **stocké tel quel** (pas de réécriture serveur) et affiché comme lien ouvrable.
- Le champ appartient à la Contribution (BC-03) et/ou au Document/DocumentVersion (BC-04) ; il suit la version (une nouvelle version, US-054, peut porter son propre lien).
- Le lien est **informatif** : le MVP ne télécharge pas et ne rend pas le contenu pointé (distinct de l'aperçu structuré US-045).
- Cohérence dev/prod : le format attendu diffère (chemin local vs URL SharePoint) mais le champ et son comportement d'affichage sont identiques.

## Exigences non fonctionnelles
- États : **Vide** (aucun lien → champ absent/discret, pas d'erreur), **Succès** (lien affiché et ouvrable), **Erreur** (schéma non autorisé → message de saisie).
- Accessibilité : le lien a un nom accessible explicite (pas « cliquez ici ») ; ouverture dans un nouvel onglet annoncée ; `:focus-visible`.

## Exigences sécurité
- **Autorisation attendue** : le lien n'est visible que pour les rôles habilités sur la contribution/document (garde serveur, US-003, cloisonnement) ; pas de fuite de chemin hors portée.
- **Validation des entrées** : au stockage, valider le **schéma** contre une liste autorisée (ex. `https`, et `file`/UNC en dev uniquement) ; **neutraliser** la chaîne au rendu (anti-injection au sink, ADR-013) ; rejeter/neutraliser `javascript:` et autres schémas dangereux ; `rel="noopener noreferrer"` sur le lien.
- **Journalisation/audit** : la saisie/modification du lien est tracée (qui/quand/quelle entité) ; le contenu pointé n'est pas journalisé.
- **Manipulation selon classification** : un lien vers une ressource confidentielle suit le cloisonnement de l'entité porteuse ; pas d'affichage hors portée.
- **Abuse case** : saisie d'un lien `javascript:...` ou d'un schéma non autorisé → rejeté/neutralisé, pas exécuté ; un rôle hors portée tente de lire le lien → refus serveur + journalisation.

## Découpage Back / Front
- **Back** : ajouter le champ « chemin / lien » (chaîne) sur la Contribution (BC-03) et le Document/DocumentVersion (BC-04) ; stocker tel quel ; valider le schéma contre une liste autorisée (rejeter/neutraliser `javascript:` et schémas dangereux) ; neutralisation au sink (ADR-013) ; garde d'accès + cloisonnement (US-003) ; journaliser saisie/modification ; le champ suit la version (US-054).
- **Front** : saisie du lien à la contribution `02-ui/ecrans/espace-contribution-draftzone.md` (US-032) et à l'upload/assemblage `02-ui/ecrans/consolidation-assemblage-document.md` (US-041/US-042) ; affichage en **lien ouvrable** (nom accessible, `rel="noopener noreferrer"`, nouvel onglet) sur les écrans de consultation ; états **Vide** (pas de lien), **Succès** (lien affiché), **Erreur** (schéma refusé) ; composants `02-ui/ui-kit/` (champ, lien).

## Critères d'acceptation
```gherkin
Scenario: [front] Renseigner un lien à la soumission d'une contribution (P04)
Given je soumets une contribution (US-032)
When je renseigne le champ "chemin / lien" avec une URL SharePoint https://...
Then le lien est enregistré tel quel
And il s'affiche ensuite comme lien ouvrable sur la contribution

Scenario: [serveur] Stockage tel quel du chemin local en dev
Given en environnement de développement je renseigne un chemin local (UNC/file)
When la contribution est enregistrée
Then le chemin est stocké tel quel sans réécriture serveur

Scenario: [serveur] Schéma dangereux rejeté / neutralisé
Given je saisis un lien "javascript:alert(1)"
When la valeur est soumise
Then elle est rejetée ou neutralisée
And aucun script n'est exécutable au rendu

Scenario: [front] Lien ouvrable et sûr
Given une contribution/document porte un lien https valide
When j'affiche l'entité
Then le lien est ouvrable, avec un nom accessible et rel="noopener noreferrer"

Scenario: [serveur] Permission refusée — lien hors portée
Given une contribution hors de mon périmètre porte un lien
When je tente de lire cette contribution (accès direct)
Then le serveur refuse et ne révèle pas le lien
And le refus est journalisé

Scenario: [front] État Vide — aucun lien renseigné
Given une contribution sans lien
When je l'affiche
Then aucun lien n'est présenté (pas d'erreur), le champ reste discret
```

## Hors périmètre
- Téléchargement / rendu du contenu pointé par le lien (le MVP ne récupère pas le fichier — voir US-045 pour l'aperçu structuré du contenu consolidé, distinct).
- Vérification d'existence/validité de la cible (le lien est informatif au MVP).
- Intégration Graph/M365 pour résoudre ou embarquer le fichier (post-MVP, DEC-0077).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md ; intake `Input client/07_processus_et_workflows.md:22` (SharePoint)
- Journey: livrables/02-ux/user-journeys.md (parcours 2/3)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/espace-contribution-draftzone.md ; livrables/02-ui/ecrans/consolidation-assemblage-document.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-03/BC-04) ; DEC-0109 (Accepted — champ lien fichier local/SharePoint)
- Security: livrables/10-security/security-requirements.md ; ADR-013 (neutralisation au sink)
- US liées: US-032 (soumettre contribution — complétée), US-041 (assembler — complétée), US-042 (uploader — complétée), US-054 (nouvelle version)
```
