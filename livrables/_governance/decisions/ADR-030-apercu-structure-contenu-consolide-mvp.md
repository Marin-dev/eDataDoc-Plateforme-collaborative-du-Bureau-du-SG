# ADR-030 : Aperçu STRUCTURÉ du contenu consolidé au MVP (rendu texte in-app, pas de fichier binaire)

## Status
Accepted

> **Arbitrée (Accepted) par le porteur / Chef de projet le 2026-07-07** (revue des parcours utilisateurs).
> Changement de périmètre assumé : ajout d'un besoin **NOUVEAU** (rendu du contenu texte consolidé)
> absent de l'intake, issu de la revue des parcours (2026-07) et d'une réserve de recette G6
> (Lane E, risque R-G6R-04). Proposée par @po, acceptée par arbitrage humain. Débloque US-045.

## Context

La revue des parcours (2026-07, Sujet 4) demande un **aperçu du document** permettant à P03 (relecture
avant soumission, US-050), P02 (relecture avant sign-off, US-051) et P01 (consultation du matériel final,
US-061) de **lire le contenu** de la version consolidée.

État actuel :
- **ADR-028** (Accepted) n'offre qu'un **récapitulatif ordonné de métadonnées** (Direction source +
  libellé du deliverable + rang), **sans le contenu** des contributions.
- Le rendu du **contenu réel** était orienté vers un **viewer binaire M365/SharePoint** (seam
  `getAssemblyPreview`, ADR-016) et un chantier de **PDF rendu serveur** (tâches T-014-ARCHI-SEAM-APERCU
  / T-013-DEV-APERCU, risque R-G6R-04), tous **non disponibles au MVP** (Graph/Managed Identity post-MVP,
  DEC-0077).

L'humain a **tranché une option intermédiaire** : un **aperçu STRUCTURÉ in-app** = rendu **lisible du
contenu texte** des contributions consolidées (sections/contenu), + **liste des docs/contributions
sources** composant la version, + **marqueur « version faisant foi »**. **Pas** de rendu de fichier
binaire au MVP.

## Decision

Retenir l'**aperçu structuré in-app** au MVP (porté par **US-045**) :

1. La zone Aperçu rend le **contenu texte** des contributions **validées/retenues** (US-039/US-040),
   organisé en **sections dans l'ordre d'assemblage** (US-041), entièrement dans la plateforme — aucune
   donnée ne sort (G0 q8, R-SRC-01).
2. Elle affiche la **liste des sources** (`DocumentVersion._sourceContributions`) et le **marqueur
   « version faisant foi »** (R-FIN-01, source unique de vérité) uniquement sur la version faisant foi.
3. Le contenu texte est **neutralisé au sink** au rendu (ADR-013) ; garde d'accès serveur + cloisonnement
   C2/C3 (US-003).
4. Le **rendu de fichier binaire** (DOCX/PDF fidèle à la mise en page) reste un **seam explicite
   post-MVP** (ADR-016 / DEC-0077). Cette ADR **précise ADR-028** (le récapitulatif de métadonnées est
   enrichi du contenu texte) et **redirige** le chantier binaire (T-013/T-014) vers le post-MVP.

## Alternatives Considered

- **Statu quo ADR-028 (métadonnées seules)** : rejeté — ne répond pas au besoin de **lire le contenu**
  exprimé en revue.
- **Rendu binaire complet (viewer M365 / PDF serveur) au MVP** : rejeté au MVP — dépend de
  Graph/Managed Identity post-MVP (DEC-0077) et d'un moteur de rendu de contenu non fiable à
  sandboxer (charge disproportionnée) ; conservé comme cible post-MVP.
- **Rendu HTML riche ad hoc du contenu** : rejeté — un rendu texte sectionné + neutralisation au sink
  suffit et évite un rendu non cloisonné de contenu potentiellement confidentiel.

## Consequences

- **+** P03/P02/P01 peuvent **lire** le contenu consolidé au MVP, sans sortie de données, avec
  neutralisation anti-injection ; réserve R-G6R-04 traitée par une option MVP réaliste.
- **+** Le seam binaire M365 reste clairement identifié (pas de faux « aperçu » binaire non cloisonné).
- **−** L'aperçu ne montre pas la **mise en page finale exacte** (rendu binaire) ; documenté comme limite
  MVP, livré avec l'intégration Graph/viewer post-MVP.
- **−** Nécessite d'exposer/consolider le **contenu texte** des contributions dans le modèle d'aperçu
  (impact @architecte-technique / @developpeur — voir tâches).

## Impacted Agents

- @sponsor / Chef de projet : **arbitrer** ce changement de périmètre (Proposed → Accepted/Rejected).
- @architecte-technique : modèle d'aperçu structuré (contenu texte + sources) ; statut du seam binaire M365 (post-MVP).
- @developpeur : câbler l'aperçu structuré (US-045) après acceptation.
- @qa : vérifier contenu texte + liste des sources + marqueur « version faisant foi » + neutralisation ; pas de rendu binaire attendu au MVP.
- @ui-designer : annoter `consolidation-assemblage-document.md` / `consultation-mobile-sg.md` / `sign-off-approbation.md`.
- @security-architect : confirmer neutralisation au sink et cloisonnement de l'aperçu.
