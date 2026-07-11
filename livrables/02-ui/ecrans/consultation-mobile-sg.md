# Écran : Consultation mobile du SG / SG mobile consultation

**Agent**: @ui-designer
**Source UX**: wireframe écran 9 (Consultation mobile du SG)
**Source domaine**: BC-02 Mission Orchestration (`MissionWorkspace`, `MissionPackage`, statut `Delivered`/`AwaitingSignOff`, R-MIS-02, R-MIS-04) ; BC-04 (`FinalDocument`, `isCurrentSourceOfTruth`, R-FIN-01) ; BC-05 Approval & Sign-off (garde R-SGN-01) ; BC-08 Access & Confidentiality (`ConfidentialityLevel`, R-ACC-01/02, R-ACC-04, R-ACC-06)
**Persona**: P01 — Secrétaire général (SG), consultation seule, usage mobile en mobilité (RUX5)
**User Story / Flow**: Parcours 4 « Consultation SG » — accéder en 1 à 2 taps à la version faisant foi du jour, en lecture seule, y compris en connexion instable.
**Prototype**: `/livrables/02-ui/prototypes/consultation-mobile-sg.html` (mobile-first, colonne unique, sans SideNav desktop ; états Chargement / Succès / Vide / Erreur / Hors ligne démontrés)
**Status**: Ready for review

## Intention

Donner au SG un accès **immédiat, sûr et sans ambiguïté** au package de mission à jour,
depuis un mobile, en mobilité. L'écran est une **vue dédiée de consultation seule** : aucune
action d'édition, de partage ou de décision n'y est exposée. Le chemin nominal est le plus
court possible (liste focalisée → document en 1 à 2 taps, RUX1/RUX3). La règle absolue :
**ne jamais présenter un brouillon comme faisant foi**. Seuls les packages dont la version
exacte a été approuvée (SignOff `Approved`, R-SGN-01) et livrés au SG (statut `Delivered`,
R-MIS-02) sont ouvrables ; un package non encore approuvé s'affiche explicitement
« En attente d'approbation » sans jamais rendre son contenu accessible. La robustesse en
connexion instable (RUX5) est un objectif de premier plan : dernier contenu lu conservé,
bandeau « hors ligne » clair.

## Layout

Vue mobile responsive dédiée (variante de l'`AppShell` en mode replié — pas de `SideNav`
déployée). Disposition en pile verticale, pleine largeur, cibles tactiles >= 44 px.

- **Barre supérieure mobile** : logo eDataDoc réduit + libellé « Mes prochaines missions /
  My upcoming missions » + accès profil (P01). Pas de recherche globale ni de centre de
  notifications encombrant (anti-surcharge RUX6).
- **`ConfidentialityBanner`** (global) : bandeau de tête signalant le niveau de
  confidentialité du contenu affiché ; **toujours présent** pour cette vue (contenus
  hautement sensibles par défaut).
- **`OfflineBanner`** (bandeau d'état réseau) : masqué quand en ligne ; affiché en tête,
  sous le bandeau de confidentialité, dès que la connexion est instable/perdue.
- **Zone 1 — Liste focalisée** : cartes des missions à venir **dont le package est prêt**
  uniquement (une carte par mission), triées par date. Chaque carte : titre de la mission
  (ou libellé cloisonné), date/heure, `StatusBadge` (Livrée au SG) et `SourceOfTruthBadge`
  + date de mise à jour. Tap sur la carte → ouvre la vue document (tap 1 → tap 2).
- **Zone 2 — Vue document** (plein écran, empilée après tap) : en-tête compact (titre,
  `SourceOfTruthBadge` + date de mise à jour, niveau de confidentialité), rendu du
  `FinalDocument` en lecture plein écran, rendu **dans la plateforme** (M365/SharePoint,
  aucun service externe, G0 q8), bouton retour vers la liste. **Aucune barre d'actions
  d'édition/partage**.

## Composants

| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `AppShell` (variante mobile) | Cadre mobile replié (pas de sidebar) | Persona actif P01 | mobile | Nav latérale masquée ; hamburger minimal ou absent (consultation seule) |
| `ConfidentialityBanner` | Signale le niveau de confidentialité du contenu | `ConfidentialityLevel` (BC-08) | Confidentiel / Fortement confidentiel | Toujours rendu ici ; annonce ARIA du niveau ; rouge pour HighlyConfidential (R-ACC-04) |
| `OfflineBanner` | Signale la lecture hors ligne / dégradée | état réseau, horodatage du dernier contenu chargé | en ligne (masqué) / hors ligne / reconnexion | Region live polie ; message « Hors ligne — dernier contenu chargé le [date/heure] » (RUX5) |
| `MissionCard` (liste focalisée) | Carte d'une mission à venir avec package prêt | `MissionId`, titre (ou libellé cloisonné), date, statut, version faisant foi | prêt / cloisonné / en attente d'approbation | N'affiche **que** les missions avec package livré (R-MIS-02) ; 1 tap → document |
| `StatusBadge` | Statut de mission (badge générique) | `MissionLifecycleStatus` | Livrée au SG (Delivered, success) / En attente d'approbation (AwaitingSignOff, warning) | Mapping design-system ; libellé FR + tooltip EN (d2) ; jamais couleur seule |
| `SourceOfTruthBadge` | Marqueur univoque « Version faisant foi » | `isCurrentSourceOfTruth`, version, date de mise à jour | faisant foi / en attente d'approbation | Composant premier (RUX3) ; « en attente d'approbation » ne rend jamais le contenu |
| `DocumentViewer` (lecture seule) | Rendu plein écran du document final dans la plateforme | `FinalDocId@version`, contenu M365 | chargement / affiché / indisponible / hors ligne (cache) | Aucun contrôle d'édition/partage/téléchargement sortant (G0 q8) ; zoom/redimension jusqu'à 200% |
| `EmptyState` | Liste vide (aucun package prêt) | message + orientation | — | « Aucun package prêt pour vos prochaines missions » ; pas de cul-de-sac |
| `ErrorState` | Échec de chargement récupérable | message + « Réessayer » | — | Distinct de l'état hors ligne (erreur serveur vs réseau) |
| `PermissionDeniedState` | Contenu hors périmètre P01 | message neutre | — | Ne révèle jamais l'existence d'un contenu cloisonné (R-ACC-06) |

## Alignement domaine

- **Termes métier utilisés** : Mission (Mission Workspace, vue consultation), Mission Package /
  Package de mission, Final Document / Document final, Source of Truth / Version faisant foi,
  Delivery / Mise à disposition SG, Confidentiality Level / Niveau de confidentialité, Access
  Profile / Profil d'accès (P01 SGL).
- **Règles métier visibles ou protégées** :
  - **R-SGN-01** (protégée) : un package n'est **ouvrable** que si un SignOff `Approved` porte
    sur **cette version exacte**. La vue mobile ne rend aucun contenu tant que cette garde
    n'est pas satisfaite.
  - **R-MIS-02** (visible) : seuls les packages `Delivered` (livrés au SG) apparaissent dans la
    liste ouvrable ; un package `AwaitingSignOff` s'affiche « En attente d'approbation » sans
    contenu.
  - **R-FIN-01 / R-MIS-04** (visible) : une seule version fait foi ; le `SourceOfTruthBadge`
    et la date de mise à jour lèvent l'ambiguïté de version (RUX3).
  - **R-ACC-01/02, R-ACC-04, R-ACC-06** (protégées) : cloisonnement — le contenu hors
    périmètre P01 n'existe pas à l'écran (pas de fuite d'existence), matériaux
    `HighlyConfidential` restreints ; aucun partage sortant (G0 q8).
- **Domain Events ou statuts exposés** : statuts `Delivered` (Livrée au SG), `AwaitingSignOff`
  (En attente d'approbation) ; conséquence lisible de `PackageReadyForTransmission` /
  `ApprovalGranted` (BC-05) et `MissionPackageDelivered` (BC-02). L'écran est **consommateur**
  d'événements, il n'en émet aucun (lecture seule).
- **Bounded Context concerné** : BC-02 (statut/livraison), BC-04 (version faisant foi),
  BC-05 (garde d'approbation), BC-08 (accès/confidentialité). Lecture seule, aucune écriture.

## Liaison données

Client API : `missionApi` (liste des missions livrées) + `documentsApi` (document faisant foi), instanciés dans `src/web/src/app/apis.ts`. Écran **lecture seule** : aucune écriture, aucun événement émis.

| Zone / composant | Agrégat & BC | Client API + opération (contrat cible) | Champs consommés | Action |
|---|---|---|---|---|
| Liste `MissionCard` | `MissionWorkspace` / `MissionPackage` (BC-02) | `missionApi.listDeliveredForConsultation()` — projection **filtrée serveur** : `Delivered` **et** SignOff `Approved` (R-SGN-01 / R-MIS-02) | `missionId`, `title` (ou libellé cloisonné), `sessionDate`, `lifecycleStatus`, `packageReady`, `isCurrentSourceOfTruth`, `updatedAt` | tap → ouvre document |
| Carte « En attente d'approbation » | `MissionPackage` (BC-02/BC-05) | même projection, statut `AwaitingSignOff` | statut ; **pas de contenu** | non ouvrable |
| `DocumentViewer` (plein écran) | `FinalDocument@version` (BC-04) | `documentsApi.getDeliveredDocument(missionId)` | `version`, `isCurrentSourceOfTruth`, `updatedAt`, `confidentialityLevel`, contenu rendu M365 | lecture seule (zoom 200%) |
| `OfflineBanner` + cache | dernier contenu lu | cache local (best-effort responsive) | horodatage du dernier chargement | lecture (dégradé) |

**Règles rôle / confidentialité (garde serveur)** :
- Ne renvoyer que les packages `Delivered` dont la version courante porte un SignOff `Approved` (R-SGN-01) — **jamais** le contenu d'un package non approuvé.
- `SourceOfTruthBadge` lit `isCurrentSourceOfTruth` + version + date ; une seule version fait foi par mission (R-FIN-01).
- Cloisonnement P01 (BC-08 / R-ACC-06) : aucun contenu ni titre hors périmètre ; le **cache** respecte les mêmes restrictions (pas de mise en cache de contenu cloisonné pour un profil non habilité).
- Aucune action d'édition / partage / téléchargement sortant (G0 q8).

## États de l'écran

- **Chargement** : squelettes de cartes dans la liste ; spinner discret dans le
  `DocumentViewer`. `aria-busy` sur la région concernée.
- **Vide** : `EmptyState` — « Aucun package prêt pour vos prochaines missions / No package
  ready for your upcoming missions ». Orientation : « Les documents apparaîtront ici dès
  qu'ils seront approuvés ». Jamais un écran mort.
- **Succès** : liste des missions à package prêt ; ouverture du document en 1 à 2 taps ;
  `SourceOfTruthBadge` « Version faisant foi » + date de mise à jour visibles.
- **Erreur** : `ErrorState` récupérable — « Impossible de charger ce document. Réessayer. »
  Distinct de l'état hors ligne. Bouton « Réessayer ».
- **Permission refusée** : `PermissionDeniedState` — message neutre, sans révéler l'existence
  d'un contenu cloisonné (R-ACC-06). Aucun titre confidentiel exposé.
- **En attente d'approbation** (état métier clé, RUX3) : la mission peut apparaître avec
  `StatusBadge` « En attente d'approbation » et `SourceOfTruthBadge` « en attente
  d'approbation » ; le contenu **n'est pas ouvrable** (R-SGN-01). Jamais un brouillon présenté
  comme final.
- **Offline / dégradé** (obligatoire pour cette vue, RUX5) : `OfflineBanner` en tête —
  « Hors ligne — vous consultez le dernier contenu chargé le [date/heure] ». Le dernier
  document/liste consulté reste lisible depuis le cache ; les contenus non préchargés
  affichent « Indisponible hors ligne ». Aucune action d'écriture n'existant, aucun risque de
  perte de saisie. Reconnexion → rafraîchissement silencieux + retrait du bandeau ; si la
  version faisant foi a changé, la date de mise à jour est actualisée (RUX3).

## Responsive

Vue **mobile-first dédiée** (variante responsive de l'écran 9). Pile verticale pleine
largeur ; navigation latérale masquée ; interactions au pouce, cibles tactiles >= 44x44 px ;
texte redimensionnable jusqu'à 200% sans perte de fonction. En montée d'écran (tablette/
paysage), la liste peut passer en 2 colonnes mais le document reste en lecture plein écran
prioritaire. Desktop non ciblé pour P01 (P01 utilise la vue de consultation ; les rôles de
production sont desktop-first).

## Accessibilité

- Contraste AA (4.5:1 texte, 3:1 composants) ; `warning`/`danger` jamais seuls porteurs de
  sens (libellé + icône systématiques sur les badges).
- Focus visible (`focus.ring` 2 px, 3:1) ; navigation clavier complète même sur mobile
  (clavier externe/lecteur d'écran mobile).
- Rôles ARIA : `StatusBadge` annonce l'état ; `ConfidentialityBanner` annonce le niveau ;
  `OfflineBanner` et accusés en region live polie ; `SourceOfTruthBadge` annonce
  « Version faisant foi, mise à jour le [date] ».
- Termes EN canoniques doublés d'un `aria-label` FR (d2) ; attribut `lang` cohérent.
- Respect de `prefers-reduced-motion`.

## Données sensibles affichées

Documents finaux **hautement sensibles** (contenu stratégique, potentiellement
`HighlyConfidential` RH/Finance/protocole). Vue **consultation seule** : pas d'édition, pas
de téléchargement sortant, **pas de partage sortant** (G0 q8) ; rendu **dans la plateforme**
M365/SharePoint, aucun envoi à un service externe. Le `ConfidentialityBanner` est toujours
présent. Le cloisonnement (R-ACC-06) garantit qu'aucun contenu hors périmètre P01 n'apparaît,
titres confidentiels inclus. Le cache hors ligne doit respecter les mêmes restrictions de
périmètre (pas de contenu cloisonné mis en cache pour un profil non habilité) — à confirmer
avec @appsec-reviewer.

## Handoff développeur

- Filtrer la liste côté service pour n'exposer **que** les missions dont le `MissionPackage`
  est `Delivered` **et** dont la version courante porte un SignOff `Approved` (R-SGN-01 /
  R-MIS-02). Ne jamais renvoyer le contenu d'un package non approuvé.
- Le `SourceOfTruthBadge` lit `isCurrentSourceOfTruth` + version + date ; garantir cohérence
  R-FIN-01 (une seule version faisant foi affichée par mission/type).
- `DocumentViewer` en lecture seule, sans contrôle de partage/téléchargement sortant ; rendu
  via M365/SharePoint embarqué (aucune dépendance externe, G0 q8).
- Stratégie hors ligne **best-effort responsive** par défaut (cache du dernier contenu lu +
  `OfflineBanner`) ; un mode hors ligne « réel » complet est hors périmètre MVP par défaut
  (voir Questions ouvertes). Le cache respecte le cloisonnement d'accès.
- États obligatoires à câbler : chargement, vide, succès, erreur récupérable, permission
  refusée, en attente d'approbation, hors ligne.
- Tokens/composants réutilisés du design system : `ConfidentialityBanner`,
  `SourceOfTruthBadge`, `StatusBadge`, `EmptyState`, `ErrorState`, `PermissionDeniedState`,
  `AppShell` (variante mobile). Cibles tactiles >= 44 px (token accessibilité).
- Stack-agnostique : aucune librairie imposée (d1 arbitré en G3). Composants décrits par
  rôle/état.

## Questions ouvertes

- **Mode hors ligne réel vs best-effort responsive au MVP** (issue de l'écran 9, défaut :
  responsive best-effort) — impacte la stratégie de cache et la sécurité du contenu mis en
  cache. Owner : @architecte-technique (G3) + @appsec-reviewer.
- Politique de mise en cache des documents **hautement sensibles** sur l'appareil mobile
  (chiffrement au repos, purge à la déconnexion/expiration) — à trancher avec
  @appsec-reviewer / @security-architect (G3).
- Confirmer avec @architecte-metier / @ux le libellé UI unique côté SG (Mission vs
  Engagement) pour éviter le double sens en consultation.
