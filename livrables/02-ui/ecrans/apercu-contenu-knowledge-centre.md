# Écran / Surface : Aperçu du contenu réel — Knowledge Centre (Real-content Preview)

**Agent**: @ux
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/02-ui/ecrans/recherche-knowledge-centre.md` (`PreviewPanel`, `ReusePanel`, cloisonnement)
- `livrables/05-backlog/user-stories/US-081-parcourir-knowledge-centre.md` et `US-082-reutiliser-contenu-anterieur.md` (Notes de périmètre MVP, R-G6R-04)
- `livrables/09-feedback/recette-acceptation.md` §4 Lane E (réserve (a)) ; `_governance/risks/R-G6R-04-*.md`
- `livrables/02-ui/design-system.md` (tokens Fluent 2 + identité eDataDoc, indicateur de confidentialité, R5)
- `livrables/04-architecture-technique/architecture-applicative.md` (BC-04 = métadonnées + **référence** M365 ; contenu dans **SharePoint/M365** via `M365Gateway`/Graph, ADR-005 ; résidence G0 q8)
- `livrables/10-security/security-requirements.md` (SEC-REQ-05 refus par défaut ; SEC-REQ-10 journalisation)
- `.claude/rules/ui-frontend-quality.md` (R1–R7), `.claude/rules/security.md`
**Status**: Draft — **conception pré-production** (implémentation différée jusqu'à la couture de contenu BC-04/M365 ; R-G6R-04)

---

## 0. Cadre et positionnement

Cette surface **complète** l'écran `recherche-knowledge-centre.md` : elle spécifie ce que
le `PreviewPanel` doit rendre **quand le contenu réel devient disponible**, pour lever la
réserve (a) de la recette Lane E — *« pas d'aperçu du contenu réel : P03 ne peut pas vérifier
ce qu'il réutilise »* (R-G6R-04). Elle ne remplace pas l'écran hôte ; elle en précise le
panneau d'aperçu et son cycle d'états.

> **Statut de construction (honnête, DoD)** — Ce livrable est une **conception**, pas une
> tranche livrée. Le **contenu documentaire** vit dans **SharePoint/M365** et n'est accessible
> que via `M365Gateway`/Graph (ADR-005) ; cette **couture n'est pas câblée au MVP** (recherche
> légère non-IA, aucune donnée ne sort — G0 q8). Tant que le seam est vide, l'aperçu **reste
> métadonnées seules** au MVP/préversion (décision de périmètre consignée dans US-081/082).
> L'aperçu du contenu réel est un item de **durcissement pré-production** : cette spec le
> **conçoit** ; `@developpeur` l'**implémente** une fois le seam disponible (tâche routée,
> §9). Ce n'est **pas** une couche produit masquée en `PASS_WITH_RISK` : le MVP a déjà décidé
> « métadonnées seules » comme périmètre, et l'aperçu est ajouté **après**.

**Principe directeur de sécurité** : *un aperçu ne doit jamais montrer plus que ce que
l'utilisateur a déjà le droit de voir dans la mission source.* L'aperçu n'ouvre **aucun**
nouveau canal d'exfiltration. Le cloisonnement (Department + Confidentiality Level) et le
**refus par défaut** (SEC-REQ-05) gouvernent l'aperçu **avant** le rendu, côté serveur —
exactement comme le parcours et la réutilisation.

---

## 1. Intention

Permettre à un utilisateur habilité (pivot **P03 — DSG/Advisor**) de **vérifier le contenu
réel** d'une entrée du Knowledge Centre (Mission Report publié, Final Document, template,
référence) **avant** de déclencher « Réutiliser dans une mission », **sans** :

- exposer un contenu hors de son périmètre (Department + Confidentiality Level) ;
- révéler l'existence d'un objet non autorisé ;
- faire sortir le moindre octet de contenu vers un service externe / IA (résidence, G0 q8).

Bénéfice : restaurer la **confiance dans le geste de réutilisation** (pain point #12, KPI K8),
en remplaçant « je réutilise à l'aveugle depuis des métadonnées » par « je vois ce que je
réutilise, dans mon périmètre, sans copier-coller ».

---

## 2. Portée

**Dans le périmètre de cette conception :**
- Le `PreviewPanel` enrichi : rendu du **contenu réel** (aperçu paginé lecture seule) d'une
  entrée sélectionnée dans `SearchResultsList`.
- Le contrat d'états complet de l'aperçu (Chargement, Vide, Succès, Erreur, **Permission
  refusée**, Offline/dégradé).
- Le traitement de la **confidentialité** dans l'aperçu (bandeau, filigrane, restriction des
  gestes d'export selon le niveau).
- L'articulation aperçu → action « Réutiliser » (l'aperçu **précède et informe** le geste, ne
  le remplace pas).

**Hors périmètre (inchangé / ailleurs) :**
- L'implémentation du seam de contenu BC-04/M365 (routée `@developpeur` + `@architecte-technique`, §9).
- La recherche plein-texte / facettes (BC-07, autre lane).
- Le **sélecteur de mission cible** (réserve (b), R-G6R-05 — routée `@developpeur`/`@po`).
- L'édition / le diff / la fusion de contenu (post-MVP).
- L'aperçu **éditable** : l'aperçu est **strictement lecture seule**.

---

## 3. Personas et droits

| Persona | Usage de l'aperçu | Note |
|---|---|---|
| **P03 — DSG/Advisor** (pivot) | Vérifie un Mission Report / Final Document avant de le reprendre comme base d'une nouvelle mission | Chemin de valeur K8 |
| P01 SG, P05 Coordinator, P02 Chef de bureau, autres | Consultent l'aperçu d'un contenu **de leur périmètre** pour s'y référer | Rendu filtré par droits ; « Réutiliser » n'apparaît que pour les rôles habilités à réutiliser (R5, déjà acté Lane E) |
| Rôle **non habilité** à l'entrée | **Ne voit ni l'entrée ni son aperçu** | L'entrée n'existe pas dans sa liste (cloisonnement en amont) ; un deep-link ⇒ état « Permission refusée » neutre, sans détail |

L'aperçu **n'accorde aucun droit** : il consomme la même politique d'accès (BC-08,
`IKnowledgeAccessPolicy`) que `Browse`/`Consult`. Le front ne reçoit jamais un flux d'aperçu
d'une entrée non autorisée.

---

## 4. Layout

L'aperçu occupe la **zone droite** de l'écran hôte (`recherche-knowledge-centre.md`), en
remplacement du placeholder « métadonnées seules » du `PreviewPanel`. Il est **contextuel** au
résultat sélectionné dans la liste de gauche.

```
+----------------------------------------------------------------------+
| PreviewPanel  (zone droite de l'écran Knowledge Centre)              |
+----------------------------------------------------------------------+
| ConfidentialityBanner  [⚠ Fortement confidentiel — RH]  (si classé)  |  <- région annoncée
+----------------------------------------------------------------------+
| En-tête d'aperçu                                                     |
|  Titre de l'entrée                    [StatusBadge] [SourceOfTruth]  |
|  Type · Department · Date · Mission d'origine (réf.)                 |
|  ─────────────────────────────────────────────────────────────────  |
| Barre d'outils d'aperçu (lecture seule)                             |
|  [◀ p.2/8 ▶]   [Ajuster ⤢]   [Ouvrir dans M365 ↗ (si autorisé)]     |
+----------------------------------------------------------------------+
|                                                                     |
|   Zone de rendu du contenu (viewer in-app, filigrane si confidentiel)|
|   ┌───────────────────────────────────────────────────────────────┐ |
|   │  [ page rendue du document — image/pages Graph, lecture seule ]│ |
|   │                                                               │ |
|   │             ·  filigrane diagonal « Confidentiel — {user} »  ·│ |
|   └───────────────────────────────────────────────────────────────┘ |
|                                                                     |
+----------------------------------------------------------------------+
| Pied d'action                                                       |
|  « Aperçu — lecture seule. Aucun contenu n'est envoyé hors de la     |
|   plateforme. »                        [ Réutiliser dans une mission ]|
+----------------------------------------------------------------------+
```

- **En-tête d'aperçu** : reprend les métadonnées déjà spécifiées (titre, `StatusBadge`,
  `SourceOfTruthBadge` sur un Final Document, type, Department, date, mission d'origine).
  L'aperçu **ajoute** la zone de rendu **sous** cet en-tête ; les métadonnées ne disparaissent
  jamais (elles restent le socle de vérification, disponible même si le rendu échoue).
- **Barre d'outils** : pagination (documents multi-pages), ajustement à la largeur, et —
  **conditionnel au niveau et aux droits** — « Ouvrir dans M365 » (renvoi vers la bibliothèque
  SharePoint source, dans la session M365 de l'utilisateur ; pas un service tiers). Aucune
  action d'export/impression ajoutée par la plateforme au-delà de ce que M365 autorise déjà.
- **Zone de rendu** : viewer **in-app** paginé, **lecture seule**, filigrane si confidentiel.
- **Pied d'action** : rappel de résidence + action primaire « Réutiliser dans une mission »
  (inchangée, déjà spécifiée). L'aperçu est le **préalable informé** du geste K8.

---

## 5. Composants

| Composant | Rôle | Données | États | Notes d'implémentation |
|---|---|---|---|---|
| `PreviewPanel` (enrichi) | Conteneur de l'aperçu contextuel | entrée sélectionnée + flux d'aperçu | vide / chargement / aperçu / indisponible / permission refusée / offline | Étend le composant existant ; **ne remplace pas** l'en-tête métadonnées |
| `PreviewHeader` | En-tête : titre, badges, métadonnées de vérification | title, kind, Department, date, missionRef, StatusBadge, SourceOfTruthBadge | par statut | Reste rendu même si la zone de contenu échoue (dernier recours de vérification) |
| `ConfidentialityBanner` | Bandeau du niveau du contenu ouvert | ConfidentialityLevel de l'entrée | Public (masqué) / Confidentiel / Fortement confidentiel | Composant du design system ; **région annoncée** (a11y) |
| `PreviewViewer` | Rendu **in-app** paginé, lecture seule, du contenu réel | pages rendues (image/PDF via Graph) + n° page | chargement / page rendue / page indisponible | **Jamais** d'`<iframe>` vers un service tiers ; rendu depuis le seam M365/Graph (§7) |
| `PreviewToolbar` | Pagination, ajustement, « Ouvrir dans M365 » | pageIndex/pageCount, capacités selon droits+niveau | actif / désactivé | « Ouvrir dans M365 » **masqué** (pas grisé) si non autorisé (R5) |
| `Watermark` | Filigrane de dissuasion sur contenu classé | libellé niveau + identité de l'utilisateur + horodatage | présent (si Confidentiel/Fortement) / absent | Décoratif visuellement mais **porteur de responsabilité** ; `aria-hidden` (doublé par le bandeau) |
| `Button` « Réutiliser dans une mission » | Action primaire de réemploi (inchangée) | entrée source + mission cible | actif / désactivé / en cours / succès | Rendu **seulement** pour les rôles habilités (R5) ; l'aperçu ne la conditionne pas mais la **précède** |
| `EmptyPreviewState` | Aucun aperçu possible (contenu non rendu / non prévisualisable) | raison + repli métadonnées | — | Zéro cul-de-sac : propose « Ouvrir dans M365 » (si autorisé) et garde les métadonnées visibles |
| `ErrorPreviewState` | Rendu momentanément indisponible | message + CTA « Réessayer » | — | N'affecte **que** la zone de contenu ; en-tête + « Réutiliser » restent disponibles |
| `PermissionDeniedState` | Deep-link vers une entrée non autorisée | message neutre + retour recherche | — | **Aucun** détail sur l'objet (titre, existence, Department) — non-divulgation |

---

## 6. États de l'écran (contrat complet — R2)

| État | Convention | Comportement | Règle |
|---|---|---|---|
| **Chargement** | `[chargement]` | Skeleton de la zone de rendu (pas de cadre blanc) ; en-tête métadonnées affiché immédiatement (déjà connu) ; message « Préparation de l'aperçu… » en région live | Le rendu peut être plus lent que les métadonnées ; ne jamais bloquer l'en-tête |
| **Vide (non prévisualisable)** | `[vide]` | Contenu existant mais **non rendu en aperçu** (format non pris en charge, entrée = référence/lien) ⇒ `EmptyPreviewState` : « Aperçu non disponible pour ce format. » + « Ouvrir dans M365 » (si autorisé) + métadonnées conservées | Jamais de cul-de-sac ; l'action « Réutiliser » reste possible depuis les métadonnées |
| **Succès** | `[succes]` | Contenu réel rendu in-app, paginé, lecture seule ; filigrane si classé ; « Réutiliser » disponible | Rendu **dans la plateforme** uniquement |
| **Erreur** | `[erreur]` | Rendu momentanément indisponible (seam M365 en échec/timeout) ⇒ `ErrorPreviewState` : « Aperçu momentanément indisponible. » + « Réessayer » ; en-tête + « Réutiliser » **restent** disponibles | Échec de rendu ≠ échec de la vérification par métadonnées |
| **Permission refusée** | `[cloisonne]` | 1) Cas nominal : l'entrée **n'existe pas** dans la liste ⇒ pas d'aperçu à ouvrir (pas d'écran d'erreur). 2) Deep-link vers une entrée non autorisée ⇒ `PermissionDeniedState` **neutre** (404 indistinct), retour à la recherche, **aucun** détail | Non-divulgation stricte (R-SRC-02, R-ACC-06, SEC-REQ-05) ; identique au comportement `Consult` |
| **Offline / dégradé** | — | Perte de session M365 / réseau ⇒ bandeau « Aperçu indisponible hors connexion » ; métadonnées déjà chargées restent lisibles ; « Réessayer » à la reconnexion | Desktop non prioritaire, mais le viewer dépend d'un flux réseau → à couvrir |

**Invariant transverse** : quel que soit l'état du **rendu**, le contrat de **cloisonnement**
ne se dégrade jamais. Un échec de rendu **n'ouvre jamais** un contenu hors droits en repli.

---

## 7. Rendu in-app & résidence des données (contrainte forte)

- Le contenu documentaire vit **exclusivement dans SharePoint/M365** (`architecture-applicative.md` :
  « Contenu des documents Word … SharePoint/M365 … fichier jamais dupliqué en base »). L'aperçu
  est produit **via `M365Gateway`/Graph** (ADR-005, `Sites.Selected`, moindre privilège) et rendu
  **dans la plateforme** — **jamais** via une `<iframe>` ou une API d'un service tiers/IA.
- **Aucune donnée ne sort** de l'écosystème plateforme/M365/Azure (G0 q8, R-SRC-01). Le flux
  d'aperçu (image de page, PDF rendu, ou viewer M365 embarqué dans la frontière de confiance)
  transite **serveur ↔ M365 ↔ front**, dans la session de l'utilisateur.
- **Re-vérification d'accès à la demande d'aperçu** : chaque requête d'aperçu ré-applique la
  politique BC-08 côté serveur **avant** d'appeler le gateway (refus par défaut). Le front ne
  reçoit un flux que si l'entrée est dans le périmètre courant.
- **Mécanisme de rendu retenu — PDF rendu serveur (décidé, Q-0106, 2026-07-04).** Le contenu
  M365 est **rendu en PDF côté serveur** (dans la frontière de confiance plateforme/Azure, via
  `M365Gateway`/Graph), puis servi au front comme flux lecture seule paginé. C'est l'option la
  plus sûre des trois envisagées (Graph natif / pages images / PDF serveur) au regard de nos
  contraintes : (1) **résidence** — le rendu se fait dans notre frontière, aucun octet de
  contenu ne transite par un viewer/service tiers ; (2) **filigrane** — apposé **serveur**,
  incrustable dans le PDF, non contournable côté client (§8) ; (3) **anti-fuite** — le front ne
  reçoit qu'un rendu (pas le fichier source natif ni un lien direct exploitable). Compromis
  accepté : coût CPU de rendu serveur + latence supérieure au lien Graph natif — atténué par
  pagination à la demande (`?page=n`) et re-check d'accès amont.
- **Pas de cache client persistant** du contenu classé : le flux PDF d'aperçu confidentiel
  n'est pas mis en cache disque côté navigateur (en-têtes `no-store` pour les niveaux
  Confidentiel / Fortement confidentiel) — dissuasion de l'exfiltration passive.

---

## 8. Confidentialité & anti-fuite dans l'aperçu

| Niveau (EN) | Libellé (FR) | Traitement de l'aperçu |
|---|---|---|
| Public / Internal | Interne | Aperçu standard, pas de bandeau, pas de filigrane |
| Confidential | Confidentiel | `ConfidentialityBanner` violet + **filigrane** diagonal « Confidentiel — {identité} — {horodatage} » ; `no-store` ; « Ouvrir dans M365 » selon droits |
| HighlyConfidential | Fortement confidentiel | Bandeau rouge + **filigrane** ; `no-store` ; **export/impression via la plateforme non ajoutés** (on ne fait que ce que M365 autorise déjà) ; consultation d'aperçu **journalisée** (auteur/horodatage/entrée) |

Règles :
- **Jamais la couleur seule** : niveau porté par icône + libellé (bandeau + pastille), conforme R3.
- Le **filigrane** est une dissuasion de capture d'écran ; il n'est **pas** un contrôle
  d'accès (le contrôle est serveur). Il est `aria-hidden` (l'information de niveau est déjà
  annoncée par le bandeau). **Depuis la décision « PDF rendu serveur » (Q-0106, §7), le
  filigrane est incrusté côté serveur dans le PDF** (identité + horodatage + niveau) — il ne
  peut pas être retiré par manipulation du DOM client. Ceci tranche l'arbitrage
  serveur-vs-client de §12 **en faveur du serveur**.
- **Journalisation** : l'ouverture d'un aperçu d'entrée classée est un événement de
  consultation (SEC-REQ-10, cohérent avec `KnowledgeEntryConsulted` de US-081) —
  auteur / horodatage / entrée / niveau. Un accès direct refusé est journalisé
  (`UnauthorizedEntryAccess`), **neutre** côté UI.
- **Aucune métadonnée hors périmètre** ne fuit via l'aperçu (ex. nom d'une mission d'origine
  confidentielle non autorisée) : l'en-tête n'affiche que ce que l'utilisateur peut déjà voir.

---

## 9. Accessibilité (R3)

- **Focus & clavier** : tabulation logique en-tête → barre d'outils (pagination, ajuster,
  ouvrir M365) → zone de rendu → « Réutiliser ». Pagination opérable au clavier (flèches +
  Entrée). Focus visible (`focus.ring` 2 px, ≥3:1) sur chaque élément interactif.
- **Régions live** : `ConfidentialityBanner` = région annoncée (niveau lu par le lecteur
  d'écran à l'ouverture) ; changement de page annoncé (« page 3 sur 8 ») ; état
  Chargement/Erreur annoncé (`role="status"`).
- **Viewer** : la zone de rendu porte un nom accessible (« Aperçu de {titre} ») ; les pages
  images ont un texte alternatif minimal (« page n de {titre} ») — pas le contenu OCR (pas
  d'extraction non maîtrisée). Le filigrane décoratif est `aria-hidden="true"`.
- **Bilingue (DEC-0021)** : libellés FR affichés, entités EN canoniques (Knowledge Centre,
  Mission Report, Final Document, Source of Truth) en tooltip/`aria-label`.
- **Mouvement** : ouverture du panneau et transition de page respectent `prefers-reduced-motion`.
- **Cibles tactiles** ≥ 44×44 px (pagination, ajuster) sur la vue < 900 px (le panneau passe
  en plein écran avec bouton retour, comme l'écran hôte).

---

## 10. Alignement domaine & règles métier visibles

- **Termes** : Aperçu (Preview), Knowledge Centre, Mission Report, Final Document, Version
  faisant foi (Source of Truth), Confidentiel / Fortement confidentiel (Confidentiality Level),
  Department, Access Profile, Réutiliser dans une mission. Libellés FR + noms canoniques EN.
- **Règles protégées / visibles** :
  - **R-SRC-02 / R-ACC-06 / SEC-REQ-05** — aperçu filtré par droits côté serveur, refus par
    défaut ; aucune fuite d'existence ; deep-link non autorisé ⇒ 404 neutre.
  - **R-REP-02** — un Mission Report n'est prévisualisable que s'il est **Published** (l'entrée
    n'existe pas sinon).
  - **R-ARC-02 / R-FIN-01** — un Final Document affiché porte son statut « Version faisant foi »
    (`SourceOfTruthBadge`) ; l'aperçu d'une **version antérieure** l'indique clairement (ne pas
    laisser croire qu'on réutilise la version qui fait foi si ce n'est pas le cas).
  - **G0 q8 / R-SRC-01** — rendu in-app, aucun contenu vers un service externe/IA.
- **Bounded Contexts** : BC-06 (entrée), BC-04 (contenu Final Document + référence M365),
  BC-08 (garde d'accès), M365Gateway (rendu). L'aperçu est **read-only** : aucun événement de
  publication/modification produit.

---

## 11. Handoff développeur (implémentation différée)

À implémenter **une fois la couture de contenu BC-04/M365 disponible** (§7) :

1. **Endpoint d'aperçu** (patron ADR-015, aucune nouvelle librairie ; `Microsoft.Graph` déjà
   approuvé) : `GET /api/v1/knowledge/entries/{id}/preview` (+ `?page=n`), qui **ré-applique la
   politique BC-08** (`IKnowledgeAccessPolicy.CanAccess`, Department + Confidentiality Level,
   refus par défaut) **avant** d'appeler `M365Gateway`. Retour neutre `404` si non autorisé
   (indistinct d'absent) — jamais `403` révélateur.
2. **Rendu via `M365Gateway`/Graph — PDF rendu serveur (décidé Q-0106)** : produire le flux
   d'aperçu comme **PDF rendu côté serveur** dans la frontière de confiance, servi paginé au
   front (lecture seule). **Jamais** d'`<iframe>` vers un service tiers ; **jamais** de contenu
   routé vers un service IA/externe ; **jamais** de lien Graph direct exposé au client.
   `Sites.Selected`, moindre privilège (ADR-005), throttling/backoff (RT-01).
3. **Confidentialité** : **filigrane incrusté serveur** dans le PDF (décidé Q-0106) pour
   Confidentiel / Fortement confidentiel ; en-têtes `no-store` (et `Content-Disposition: inline`)
   sur ces niveaux ; **journaliser** la consultation d'aperçu (SEC-REQ-10, réutiliser
   `KnowledgeEntryConsulted`).
4. **États front** : implémenter les 6 états (§6) avec `PreviewViewer`, `EmptyPreviewState`,
   `ErrorPreviewState`, `PermissionDeniedState` (composants du design system) ; en-tête et
   « Réutiliser » **indépendants** de l'état du rendu.
5. **Preuve L3/UI** (DoD) exigée à l'implémentation : rendu d'un aperçu autorisé (P03) ;
   deep-link non autorisé ⇒ 404 neutre ; contenu classé ⇒ bandeau + filigrane + `no-store` ;
   format non prévisualisable ⇒ `EmptyPreviewState` avec repli M365 ; échec seam ⇒
   `ErrorPreviewState` + « Réessayer ». Ces preuves conditionnent la levée de R-G6R-04.

**Dépendance bloquante d'implémentation** : le **mécanisme de rendu** est désormais **tranché**
(Q-0106 = **PDF rendu serveur**, §7/§12). Reste à cadrer par `@architecte-technique` (T-014) la
**disponibilité du seam** de contenu M365/Graph (phase de câblage). La **conception** (ce
document) n'est pas bloquée ; l'**implémentation** (T-013) l'est jusqu'au câblage du seam.

---

## 12. Questions ouvertes

- ~~**Mécanisme de rendu d'aperçu**~~ **TRANCHÉ (Q-0106, 2026-07-04) = PDF rendu serveur.** Le
  contenu M365 est rendu en PDF côté serveur (frontière de confiance), servi paginé lecture
  seule (§7, §11.2). Option la plus sûre pour la résidence, le filigrane serveur et l'anti-fuite.
- ~~**Filigrane** : serveur vs client~~ **TRANCHÉ (conséquence de Q-0106) = serveur** — incrusté
  dans le PDF, non contournable côté client (§8).
- **Disponibilité du seam** (renvoi `@architecte-technique`, tâche T-014) : à quelle phase la
  couture BC-04/M365 est-elle câblée (post-MVP, avant production) ? Conditionne le déclenchement
  de la tâche `@developpeur` (T-013). **Seule question restant ouverte** avant implémentation.
- **Formats prévisualisables** au MVP-durci (Word/PDF finaux d'abord ; templates, références) —
  liste à confirmer `@architecte-metier` / `@po`. *(Note : le rendu PDF serveur homogénéise le
  format de sortie ; la question porte sur les formats **source** convertibles.)*

---

## 13. Traçabilité

- **Amont** : `recherche-knowledge-centre.md` (`PreviewPanel`), US-081/US-082 (Notes de
  périmètre MVP), recette Lane E réserve (a), R-G6R-04, `design-system.md`,
  `architecture-applicative.md` (seam BC-04/M365), `security-requirements.md` (SEC-REQ-05/10).
- **Aval** : `@developpeur` (implémentation du `PreviewPanel` enrichi + endpoint d'aperçu, une
  fois le seam disponible) ; `@architecte-technique` (mécanisme de rendu M365/Graph) ;
  `@qa` (cas de cloisonnement/non-divulgation de l'aperçu, états R2) ;
  `@appsec-reviewer` (revue de la surface d'aperçu : re-check d'accès, `no-store`, journalisation,
  filigrane, absence de canal d'exfiltration).
- Matrice : `livrables/_governance/traceability-matrix.md` (chaîner R-G6R-04 → cette conception →
  future implémentation → tests → appsec).
