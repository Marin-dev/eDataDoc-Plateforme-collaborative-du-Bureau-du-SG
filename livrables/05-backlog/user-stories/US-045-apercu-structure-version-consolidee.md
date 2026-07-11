# US-045 : Aperçu structuré d'une version consolidée

**Epic**: EPIC-04 — Production documentaire & Source unique de vérité
**Feature**: F04.2 — Source unique de vérité & versioning
**Persona**: P03 — DSG/Advisor (produit/relit) ; P02 — SGM (relit avant sign-off) ; P01 — SG (consulte le matériel final)
**Bounded Context**: BC-04 — Document Production & Assembly
**Aggregate(s) touchés**: FinalDocument / DocumentVersion, Contribution (lecture)
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

> **Origine** : Revue des parcours utilisateurs (2026-07) — Sujet 4, **aperçu du document**. **BESOIN
> NOUVEAU** (absent de l'intake ; réserve de recette G6 Lane E, 2026-07-04, risque R-G6R-04). Option
> **validée par l'humain : aperçu STRUCTURÉ** = rendu **lisible du contenu texte** des contributions
> consolidées (sections/contenu) + **liste des docs/contributions sources** composant la version +
> **marqueur « version faisant foi »**. **PAS** de rendu de fichier binaire au MVP. Cette US
> **COMPLÈTE US-041/US-043/US-061** et **précise/redirige ADR-028** (qui n'offrait qu'un récapitulatif
> ordonné de métadonnées) et le chantier de rendu binaire M365 (T-013-DEV-APERCU / T-014-ARCHI), qui
> reste **post-MVP**. **Changement de périmètre arbitré : ADR-030 (Accepted 2026-07-07).**

## User Story
En tant que P03 (puis P02 avant sign-off, et P01 en consultation),
je veux un aperçu structuré et lisible du contenu consolidé — le texte des contributions assemblées, la liste des sources, et un marqueur clair de la version faisant foi,
afin de vérifier la composition et le contenu du document sans dépendre d'un rendu de fichier binaire.

## Contexte
Aujourd'hui la zone « Aperçu » de l'assemblage n'affiche qu'un récapitulatif ordonné de sections
(Direction source + libellé + rang — ADR-028), et le rendu du contenu réel dépendait d'un viewer
binaire M365 non disponible au MVP. L'humain tranche pour un **aperçu structuré in-app** : afficher le
**contenu texte** des contributions consolidées, organisé en sections dans l'ordre d'assemblage, plus
la **liste des sources** (docs/contributions composant la version) et le **marqueur « version faisant
foi »** (source unique de vérité, R-FIN-01). Aucune donnée ne sort de la plateforme (G0 q8). L'aperçu
sert trois moments : P03 relit avant de soumettre (porte #2, US-050), P02 relit avant sign-off (US-051),
P01 consulte le matériel final (US-061). Le rendu binaire fidèle (mise en page DOCX/PDF via M365) reste
un **seam explicite post-MVP** (ADR-016 / DEC-0077).

## Invariants / règles métier
- L'aperçu structuré rend le **contenu texte** des contributions **retenues et validées** (US-039/US-040) composant la version, dans l'ordre d'assemblage (US-041).
- La **liste des sources** énumère les contributions/documents de la version (`DocumentVersion._sourceContributions`).
- Le **marqueur « version faisant foi »** n'apparaît que sur la version faisant foi (R-FIN-01, source unique de vérité — cohérent US-043/US-061) ; jamais sur une version supersédée.
- Aucun contenu binaire n'est récupéré ni envoyé à un service externe (résidence des données, R-SRC-01 / G0 q8).
- L'aperçu reflète la version demandée (figée si soumise à approbation, US-044) — pas un état intermédiaire non figé quand la version est en revue.

## Exigences non fonctionnelles
- Latence de rendu de l'aperçu p95 < 2 s ; contenu paginé/scindé par section si volumineux.
- États **Chargement** (skeleton de sections), **Vide** (version sans contenu consolidé → message + sortie), **Erreur** (« Réessayer »).
- Accessibilité : structure de sections navigable au clavier et par lecteur d'écran (titres de section) ; marqueur « version faisant foi » = libellé + icône (jamais couleur seule) ; `lang` correct.

## Exigences sécurité
- **Autorisation attendue** : l'aperçu n'est rendu qu'aux rôles habilités sur la mission/version (garde serveur réelle, US-003) ; cloisonnement C2/C3 respecté ; le contenu confidentiel hors portée n'est pas rendu.
- **Validation / neutralisation** : le contenu texte des contributions est **échappé/neutralisé** au rendu (anti-injection au sink, ADR-013) — pas d'exécution de HTML/script issu d'une contribution.
- **Journalisation/audit** : l'accès à l'aperçu d'une version peut être journalisé (qui/quand/version) selon la classification ; pas de log du contenu lui-même.
- **Manipulation selon classification** : aperçu soumis au niveau de classification de la version ; pas de fuite hors portée.
- **Abuse case** : un rôle non habilité tente d'ouvrir l'aperçu d'une version hors portée → refus serveur + journalisation, sans révéler l'existence détaillée ; injection via le contenu d'une contribution → neutralisée au rendu.

## Découpage Back / Front
- **Back** : exposer, pour une version donnée, un modèle d'aperçu structuré = { sections ordonnées avec **contenu texte** des contributions validées/retenues, **liste des sources** (`_sourceContributions`), drapeau « version faisant foi » (R-FIN-01) } ; garde d'accès serveur (US-003) + cloisonnement C2/C3 ; **neutralisation** du texte au sink (ADR-013) ; aucun appel binaire externe ; refléter la version figée si en revue (US-044). Le seam de rendu binaire M365 reste **non implémenté** (post-MVP).
- **Front** : écran `02-ui/ecrans/consolidation-assemblage-document.md` (aperçu côté P03/assemblage) + réutilisable en consultation `02-ui/ecrans/consultation-mobile-sg.md` (P01, US-061) et sur l'écran de sign-off (P02, US-051) ; rendu des sections texte + liste des sources + marqueur « version faisant foi » ; états **Chargement**/**Vide**/**Erreur**/**Permission refusée** ; composants `02-ui/ui-kit/` (sections, badge version faisant foi, liste sources).

## Critères d'acceptation
```gherkin
Scenario: [front] Aperçu structuré du contenu consolidé (P03)
Given une version consolidée avec 3 contributions validées assemblées dans un ordre donné
When j'ouvre l'aperçu de la version
Then je vois le contenu texte des 3 contributions, en sections, dans l'ordre d'assemblage
And je vois la liste des sources (contributions/documents composant la version)

Scenario: [front] Marqueur "version faisant foi" sur la seule version faisant foi
Given une version V2 fait foi et V1 a été supersédée
When j'ouvre l'aperçu de V2 puis de V1
Then le marqueur "version faisant foi" apparaît sur V2
And n'apparaît pas sur V1 (supersédée)

Scenario: [serveur] Aucun appel binaire / aucune sortie de données
Given une version consolidée
When l'aperçu structuré est calculé
Then aucun contenu binaire n'est récupéré ni envoyé à un service externe (résidence des données)

Scenario: [serveur] Neutralisation d'une contribution contenant du HTML/script
Given une contribution retenue contient du texte avec des balises/script
When l'aperçu structuré est rendu
Then le contenu est échappé/neutralisé (aucune exécution)

Scenario: [serveur] Permission refusée — version hors portée
Given je suis un rôle non habilité sur la mission de la version
When je tente d'ouvrir l'aperçu de cette version (accès direct)
Then le serveur refuse l'accès
And aucune donnée ni existence détaillée n'est révélée
And le refus est journalisé

Scenario: [front] État Vide — version sans contenu consolidé
Given une version sans contribution consolidée
When j'ouvre l'aperçu
Then un message "Aucun contenu à prévisualiser" s'affiche avec une action de sortie
```

## Hors périmètre
- **Rendu de fichier binaire (DOCX/PDF) fidèle à la mise en page** via viewer M365/SharePoint — **post-MVP** (ADR-016 / DEC-0077 ; seam `getAssemblyPreview`).
- Édition du contenu depuis l'aperçu.
- Filigrane serveur / rendu PDF côté serveur de l'aperçu de réutilisation (piste distincte R-G6R-04 / T-013-T-014 — post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 3/4)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/consolidation-assemblage-document.md ; livrables/02-ui/ecrans/consultation-mobile-sg.md ; livrables/02-ui/ecrans/sign-off-approbation.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-04) ; ADR-028 (récap ordonné — précisé par ADR-030) ; ADR-030 (Accepted — aperçu structuré) ; ADR-016/DEC-0077 (rendu binaire M365 post-MVP)
- Security: livrables/10-security/security-requirements.md (cloisonnement C2/C3 ; ADR-013 neutralisation au sink)
- US liées: US-041 (assemblage — complétée), US-043 (source unique de vérité — complétée), US-061 (version faisant foi), US-039/US-040 (contributions validées/retenues)
```
