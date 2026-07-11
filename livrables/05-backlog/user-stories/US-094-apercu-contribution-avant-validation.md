# US-094 : Prévisualiser le contenu d'une contribution avant de la valider

**Epic**: EPIC-03 — Demandes d'inputs & Contributions
**Feature**: F03.2 — Réception et contribution côté Department
**Persona**: P03 — DSG/Advisor (DataDoc, décide : valide / renvoie)
**Bounded Context**: BC-03 — Demandes d'inputs & Contributions
**Aggregate(s) touchés**: Contribution (lecture), DraftDocument (lecture)
**Priorité**: Must — **MVP** (arbitrage humain rendu le 2026-07-07 : intégré au MVP)
**Statut**: **Développée & testée (G5)** — Niveau 1 implémenté (back+front), tests verts (front vitest 335/335, back dotnet test 0 échec), threat model accepté (R-US094-02), **spec-review PASS (4,8/5)**. Flip formel `Prête` (G4) sans objet — l'US est déjà au-delà (G5). Reste : nettoyage éditorial mineur (T-SR-US094-PO-EDITO, @po). Niveau 2 (rendu binaire) = post-MVP (ADR-034).
**Complexité estimée**: M
**Portée technique**: Full-stack

> **Décision de priorisation (2026-07-07)** : l'humain intègre US-094 au **MVP**. Une **1re tranche front
> minimale est LIVRÉE** : composant `SourceFileLink` (foundation) qui adapte l'accès au fichier source au
> type de référence — fichier **local** (`file:`/UNC, dev) → « Ouvrir le fichier » ; document **SharePoint/
> M365** (`https:`, prod) → « Visualiser le document » —, câblé dans `ContributionReviewPanel` (porte de
> révision US-039), sûreté déléguée à `SafeLink`/US-046 (schéma en liste blanche, `rel=noopener`, texte
> inerte si refusé). Reste à faire pour clore l'US : **listage + rendu in-app des pièces jointes** (US-032
> `Attachments`) au grain de la contribution — **sous réserve** du verdict de faisabilité @architecte-technique
> (T-US094-ARCHI-FAISABILITE-PJ) ; à défaut, repli sur métadonnées + `SourceFileLink`. Preuves de la tranche
> livrée : `src/web/src/foundation/SourceFileLink.tsx` (+ test), câblage `ContributionReviewPanel.tsx`.

> **Origine** : Revue du parcours DataDoc (2026-07). **ÉCART DE SCOPE** (pas un bug d'implémentation).
> La porte de révision #1 (**US-039**) est câblée et fonctionne (`ContributionReviewPanel.tsx` monté sur
> `ConsolidationAssembly.tsx`, boutons Valider / Renvoyer, motif obligatoire US-034), MAIS l'aperçu au
> moment du contrôle est **pauvre** : le réviseur P03 ne voit qu'un **extrait de texte tronqué à 280
> caractères** (`ContributionReviewService.cs`, champ `ContentPreview`) + un **lien externe** « Ouvrir le
> fichier source » (US-046, `SourceFileLink`). Les **pièces jointes** de la contribution (US-032,
> `Attachments`) ne sont **ni listées ni rendues in-app** dans le panneau de révision. L'app sait pourtant
> faire un aperçu in-app riche, mais **ailleurs seulement** : US-045 (aperçu structuré du contenu
> **consolidé**, au sign-off / assemblage) et US-060/061 (rendu in-app du package **final**, consultation
> mobile SG). **Aucun visualiseur in-app n'existe au niveau de la contribution individuelle au moment du
> contrôle.** Traçabilité intake : la porte de révision avant assemblage était explicite
> (`Input client/09_exigences_fonctionnelles_exprimees.md:29` — « Send input(s) back to revision »), mais
> un **aperçu in-app complet de chaque contribution au moment du contrôle** n'a **pas** été spécifié comme
> US dédiée — il s'est traduit par un simple lien externe (US-046). D'où l'écart.
>
> **Décision humaine 2026-07-07** : formaliser cette US et la router au PO pour priorisation. Statut
> **Proposed** — **ne PAS marquer Prête** tant que l'arbitrage MVP / post-MVP n'est pas rendu par l'humain,
> et tant que la faisabilité du rendu des pièces jointes n'est pas confirmée par @architecte-technique.

## User Story
En tant que DSG/Advisor (DataDoc),
je veux prévisualiser dans l'application le contenu complet de chaque contribution reçue — le texte
intégral **et** ses pièces jointes — au moment où je la contrôle dans le panneau de révision,
afin de décider en connaissance de cause de la **valider** ou de la **renvoyer**, sans dépendre d'un
extrait tronqué ni d'un lien externe pour juger du contenu.

## Contexte
La porte de révision #1 (US-039) présente aujourd'hui, pour chaque contribution `Submitted`, un extrait
de texte tronqué (280 caractères, `ContentPreview`) et un lien externe vers le fichier source (US-046).
Pour **contrôler réellement** une contribution avant de la valider, le DataDoc doit pouvoir lire le
**contenu texte intégral** de la contribution et **consulter ses pièces jointes** sans sortir de l'app.
Le read model d'aperçu structuré introduit par **US-045** (texte inline neutralisé des contributions,
`IContributionTextProvider` / `IContributionCatalog`) est **réutilisé** ici, mais appliqué au grain de la
**contribution individuelle en attente de révision** (et non de la version consolidée). L'affichage/rendu
des **pièces jointes** (US-032, `Attachments`) est ajouté au panneau de révision (US-039). L'aperçu ne
change **rien** aux décisions : Valider / Renvoyer (motif obligatoire) restent portés par US-039/US-034.
Bilingue : libellés FR, entités canoniques EN en tooltip/aria-label (Contribution, Attachment, Draft
Document). Objectif directeur G0 : « workflow le plus simple possible » — l'aperçu réduit les allers-retours.

## Invariants / règles métier
- L'aperçu ne rend que les contributions du **périmètre autorisé** du DataDoc (cloisonnement Department serveur, cohérent US-040/US-039) ; une contribution hors périmètre n'est **jamais** prévisualisable (pas de fuite d'existence).
- L'aperçu porte sur une contribution au statut `Submitted` **en attente de révision** (pré-décision) ; il est en **lecture seule** et ne modifie ni le contenu, ni le statut, ni la classification de la contribution.
- L'aperçu **réutilise** le read model texte d'US-045 (texte inline neutralisé) appliqué à la **contribution individuelle** ; il complète le champ `ContentPreview` tronqué de la file de révision (US-039) sans le remplacer côté liste.
- La liste des **pièces jointes** (US-032) énumère chaque `Attachment` de la contribution ; le rendu in-app d'une pièce jointe est **sous réserve du modèle de stockage** (voir Hypothèses) — à défaut, l'app affiche au minimum les **métadonnées** de la pièce (nom, type, taille) + le lien sûr US-046, sans dégrader vers un cul-de-sac.
- La décision (Valider / Renvoyer) reste exclusivement portée par US-039 (validation) et US-034 (renvoi, motif obligatoire) ; US-094 n'ajoute **aucune** transition d'état.

## Exigences non fonctionnelles
- États **Chargement** (skeleton de l'aperçu — texte + liste de PJ), **Vide** (contribution sans contenu texte ni pièce jointe → message clair, pas de cul-de-sac), **Erreur** (échec de chargement → action « Réessayer »), **Permission refusée** (contribution hors périmètre → sortie, sans révéler l'existence).
- Latence de rendu de l'aperçu p95 < 2 s ; contenu paginé/scindé par section si volumineux.
- Accessibilité : aperçu et liste de pièces jointes navigables au clavier et par lecteur d'écran ; type/statut d'une pièce jamais signalé par la couleur seule (libellé + icône) ; `lang` correct ; focus visible.
- Le rendu de l'aperçu n'ajoute **aucune nouvelle librairie** cliente sans arbitrage architecte (cohérent contrainte projet).

## Exigences sécurité
- **Autorisation attendue** : l'aperçu d'une contribution n'est rendu qu'à un DataDoc habilité sur la mission (garde serveur réelle, cohérente US-039/US-003) ; **jamais** décidé uniquement dans l'UI. P04/P05 n'accèdent pas à l'aperçu de contrôle.
- **Cloisonnement Department serveur** : le serveur ne renvoie l'aperçu que pour une contribution du périmètre autorisé ; une contribution hors périmètre → **refus NEUTRE** (404, cohérent US-039 AB-01 « non-fuite d'existence »), journalisé — pas de 403 révélateur, pas de fuite d'existence de la contribution/Department.
- **Neutralisation au sink** : le texte de la contribution est **échappé/neutralisé** au rendu (anti-injection au sink, ADR-013) — aucun HTML/script issu d'une contribution n'est exécuté. **Aucun rendu de binaire non contrôlé** : une pièce jointe n'est **pas** rendue comme contenu actif ; conformément à ADR-013/ADR-030, aucun appel binaire externe / viewer M365 (résidence des données G0 q8). Le rendu in-app d'une pièce jointe, s'il est retenu, se limite à un affichage **passif/sandboxé** de types sûrs, décidé côté serveur.
- **Journalisation/audit** : la consultation de l'aperçu d'une contribution peut être **tracée** (qui / quand / quelle contribution) selon la classification (C2 par défaut, C3 si confidentielle) ; **pas de log du contenu** lui-même. Les refus d'accès sont journalisés en append-only.
- **Manipulation selon classification** : l'aperçu hérite du niveau de classification de la contribution (US-032) ; pas de fuite hors portée ; le contenu C3 n'est rendu qu'aux habilités.
- **Abuse case** : (a) P04/P05 tente d'ouvrir l'aperçu de contrôle d'une contribution → refus serveur + journalisation ; (b) un DataDoc tente d'ouvrir l'aperçu d'une contribution hors de son périmètre (accès direct) → refus **neutre** (404) sans révéler l'existence ; (c) contribution contenant du HTML/script → neutralisée au rendu ; (d) pièce jointe de type non sûr → non rendue en contenu actif (métadonnées + lien sûr seulement).

## Découpage Back / Front
- **Back** : exposer, pour une **contribution individuelle** en attente de révision (statut `Submitted`, mission donnée), un modèle d'aperçu = { **texte intégral neutralisé** de la contribution (réutilise `IContributionTextProvider` / read model US-045 au grain contribution), **liste des pièces jointes** (US-032 `Attachments` : nom, type MIME, taille, `SourceFileLink` sûr US-046), drapeau de classification }. Garde serveur DataDoc habilité (403 pour P04/P05) + cloisonnement Department (refus **neutre 404** hors périmètre). Neutralisation du texte au sink (ADR-013) ; **aucun appel binaire externe** ; pas de rendu de binaire non contrôlé. Journalisation de la consultation (selon classification) et des refus, append-only. Endpoint additif (p. ex. `GET /api/v1/missions/{m}/contributions/{c}/preview`) — **contrat exact à confirmer @architecte-technique**.
- **Front** : écran `02-ui/ecrans/request-centre-department.md` **et** `02-ui/ecrans/consolidation-assemblage-document.md` (le panneau de révision `ContributionReviewPanel` est monté sur l'assemblage, P03) : enrichir le panneau de révision d'un **aperçu in-app riche** de la contribution sélectionnée = texte intégral neutralisé (au lieu de l'extrait 280 car.) + **liste/rendu des pièces jointes** (rendu passif des types sûrs, sinon métadonnées + `SafeLink` US-046) ; états **Chargement** (skeleton), **Vide** (ni texte ni PJ → message guidant), **Erreur** (« Réessayer »), **Permission refusée** (masqué hors P03 — R5, aucun leak), **Succès** (aperçu affiché) ; réutiliser le composant d'aperçu structuré d'US-045 (`StructuredContentPreview`) appliqué au grain contribution ; composants `02-ui/ui-kit/` (sections de contenu, liste de pièces jointes avec icône de type jamais couleur seule, badges, boutons Valider/Renvoyer inchangés US-039/US-034).

## Critères d'acceptation
```gherkin
Scenario: [front] Aperçu in-app complet du texte d'une contribution avant décision
Given je suis P03 habilité sur la mission M1
And une contribution de Department A est en Draft Status = Submitted, en attente de révision
When j'ouvre le panneau de révision de cette contribution
Then je vois le contenu texte INTÉGRAL de la contribution (pas seulement un extrait de 280 caractères)
And les actions "Valider" et "Renvoyer pour révision" restent disponibles (US-039/US-034)

Scenario: [front] Liste et consultation des pièces jointes dans le panneau de révision
Given une contribution Submitted comporte 2 pièces jointes (US-032)
When j'ouvre son aperçu de contrôle
Then les 2 pièces jointes sont listées (nom, type, taille)
And je peux consulter chaque pièce jointe sans sortir de l'application quand son type est rendable en toute sécurité
And à défaut de rendu in-app sûr, un lien source sûr (US-046) est proposé sans cul-de-sac

Scenario: [serveur] Neutralisation d'une contribution contenant du HTML/script
Given une contribution retenue contient du texte avec des balises/script
When l'aperçu de contrôle est rendu
Then le contenu est échappé/neutralisé (aucune exécution)
And aucune pièce jointe n'est rendue comme contenu actif non contrôlé

Scenario: [serveur] Aucune sortie de données / aucun appel binaire externe
Given une contribution avec pièces jointes
When l'aperçu de contrôle est calculé
Then aucun contenu n'est envoyé à un service externe ni récupéré via un viewer binaire externe (résidence des données G0 q8)

Scenario: [serveur] Cloisonnement — aperçu d'une contribution hors périmètre refusé sans fuite
Given je suis P03 non habilité sur la mission M9
When je tente d'ouvrir l'aperçu d'une contribution de M9 (accès direct)
Then le serveur refuse de façon NEUTRE (404)
And aucune donnée ni l'existence de la contribution/Department n'est révélée
And le refus est journalisé

Scenario: [serveur] Abuse — un contributeur/Support tente d'ouvrir l'aperçu de contrôle
Given je suis P04 (contributeur) ou P05 (Support/Coordinator)
When je tente d'ouvrir l'aperçu de contrôle d'une contribution
Then l'action est refusée côté serveur (403)
And la tentative est journalisée

Scenario: [front] État Vide — contribution sans contenu ni pièce jointe
Given une contribution Submitted sans texte ni pièce jointe
When j'ouvre son aperçu de contrôle
Then un message "Aucun contenu à prévisualiser" s'affiche
And les actions Valider / Renvoyer restent accessibles sans cul-de-sac
```

## Hors périmètre
- **Rendu binaire fidèle à la mise en page** (DOCX/PDF via viewer M365/SharePoint) d'une pièce jointe — **post-MVP** (ADR-016 / DEC-0077 ; cohérent avec le seam post-MVP d'US-045).
- Édition/annotation du contenu de la contribution ou de ses pièces jointes depuis l'aperçu (le DataDoc valide ou renvoie, il n'édite pas — cohérent US-039).
- Comparaison entre versions successives d'une contribution renvoyée/resoumise (post-MVP).
- Aperçu du contenu **consolidé** (couvert par US-045) et du package **final** (couvert par US-060/061) — US-094 se limite au grain de la **contribution individuelle** au moment du contrôle.

## Hypothèses
- **H1 (faisabilité du rendu des pièces jointes)** : le rendu in-app d'une pièce jointe dépend du **modèle de stockage** des `Attachments` (US-032 : contrôle MIME/extension/taille + antimalware avant stockage) et de la disponibilité d'un flux sûr côté serveur. **À confirmer avec @architecte-technique** : si le stockage ne permet pas un rendu passif sûr au MVP, la portée pièces jointes se limite aux **métadonnées + lien sûr US-046**, et le rendu in-app riche des PJ devient post-MVP (à acter par ADR/DEC).
- **H2 (réutilisation US-045)** : le read model `StructuredPreview` / `IContributionTextProvider` d'US-045 est réutilisable au **grain de la contribution individuelle** (et pas seulement de la version consolidée) — à confirmer @architecte-technique (endpoint dédié vs paramétrage de l'existant).
- **H3 (priorisation)** : le classement MVP vs post-MVP de cette US relève d'un **arbitrage humain** (tâche PO ci-après) ; le statut reste **Proposed** jusqu'à cet arbitrage.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md ; intake `Input client/09_exigences_fonctionnelles_exprimees.md:29`
- Journey: livrables/02-ux/user-journeys.md (parcours 2/3)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/request-centre-department.md ; livrables/02-ui/ecrans/consolidation-assemblage-document.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-03/BC-04) ; livrables/04-architecture-technique/contrats-techniques-partages-revue-parcours.md (Contrat 5 — read model d'aperçu à réutiliser) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-15/19/20 ; cloisonnement C2/C3) ; ADR-013 (neutralisation au sink) ; ADR-030 (aperçu structuré, aucun rendu binaire externe)
- US liées (amont/aval) :
  - US-039 (porte de révision #1 — valider ; panneau de révision hôte de l'aperçu) — **complète**
  - US-034 (renvoyer une contribution pour révision, motif obligatoire) — décision aval inchangée
  - US-040 / US-041 (consolider / assembler — seules les contributions validées passent) — aval
  - US-045 (aperçu structuré du contenu consolidé — **read model réutilisé**)
  - US-046 (champ lien/chemin fichier — `SafeLink`, repli sûr des pièces jointes)
  - US-032 (compléter/soumettre — source des `Attachments` prévisualisés)
