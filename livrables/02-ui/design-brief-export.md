# Design Brief Export — eDataDoc (refonte UI, prêt Google Stitch)

**Agent**: @ui-designer (avec @ux)
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/02-ux/personas.md`, `user-journeys.md`
- `livrables/02-ui/design-system.md`, `handoff-dev.md`, `ecrans/*.md`
- `livrables/03-architecture-metier/bounded-contexts.md`, `ubiquitous-language.md`
- `src/web/src/app/AppShell.tsx`, `routes.tsx`, `screens.tsx`, `ProfileContext.tsx`
- `Input client/03_Cartographie-des-processus.md`, `04_Processus-detailles.md`
**Status**: Draft — livrable consolidé auto-portant pour régénération complète de l'UI

---

## But de ce document

**Un seul fichier**, auto-portant, à coller par sections dans Google Stitch pour **refaire toute l'UI**
d'eDataDoc. Il **ne régénère ni le domaine ni les personas** (validés) : il corrige les défauts
d'**architecture d'information** et d'**implémentation** de l'app livrée dans `src/web`, puis fournit,
pour chaque écran, un prompt Stitch prêt à coller.

### Problèmes corrigés (constat sur `src/web`)

| # | Défaut observé (code) | Correction portée par ce brief |
|---|---|---|
| D1 | **Nav à plat** : 10 items sans hiérarchie dans `AppShell.NAV` | IA **groupée en 5 sections** (§1) |
| D2 | **Doublon** « Recherche & Knowledge Centre » (`/recherche`) vs « Knowledge Centre » (`/knowledge-centre`) | **Séparation nette** + relibellé (§1.2) |
| D3 | **4 placeholders** non implémentés : décision d'engagement, créer-demande, clôture, administration | **Conçus** dans l'inventaire (§3) + prompts Stitch (§5) |
| D4 | **Rôles P03/P05 mélangés** : `isDataDocRole = P03 \|\| P05` pour créer-demande **et** suivi/relance | **Tranche explicite** P03 vs P05 par écran (§1.3, §2) |
| D5 | **Accueil unique** `RequestsDashboard` pour tous, sans onboarding | **Accueil par rôle** + onboarding (§1.3) |

> **Périmètre gelé** : ce brief n'invente aucun nouveau parcours ni bounded context. Il s'appuie sur
> les 6 parcours de `user-journeys.md` et les BC-01…BC-10 de `bounded-contexts.md`.
> **Aucune modification de code** dans cette étape (G2).

### Tokens de marque (rappel pour tous les prompts Stitch)

Socle **Microsoft Fluent 2** + identité **eDataDoc**. Reprendre ces valeurs dans chaque prompt.

- **Police** : `Segoe UI, system-ui, sans-serif`.
- **Marque** : primaire `#0F4C81` (bleu profond), hover `#0B3A63`, subtle `#E8EFF6`.
- **Accent or** `#C8A15A` — **décoratif uniquement** (point du logo, filet de nav actif, illus. d'états vides), **jamais** porteur d'info ni ton de statut.
- **Neutres** : texte `#1B1B1B`, secondaire `#5C5C5C`, bordure `#D1D1D1`, surface `#FFFFFF`, fond app `#F5F6F8`.
- **Statuts** : succès `#0E7A0D`, warning `#8A6D00`, danger `#B10E1C`, info `#0F6CBD`. Jamais la couleur seule → toujours libellé + icône.
- **Confidentialité** : Confidentiel `#8A3FFC` (violet), Fortement confidentiel `#B10E1C` (rouge).
- **Espacement** 4/8/16/24/32 · **rayon** 4/8/12 · **sidebar** 280 px (repliable 64) · **largeur contenu** 1440 px centré · **cibles tactiles mobile** ≥ 44 px.
- **Bilingue** (DEC-0021) : libellé **FR affiché**, entité **EN canonique** en `aria-label`/tooltip. `Department` s'affiche **« Direction »** (ADR-023), jamais le mot anglais brut.

---

## 1. ARCHITECTURE D'INFORMATION CIBLE

### 1.1 Arbre de navigation **groupé en sections**

Remplace la liste à plat de `AppShell.NAV`. La navigation latérale (`SideNav`, 280 px) présente
**5 sections** intitulées ; les écrans **contextuels** (workspace, création, assemblage, sign-off,
draft zone) **ne sont pas** des items de nav — ils s'ouvrent depuis un écran parent. La TopBar
conserve **Recherche globale**, **Notifications** et **Sélecteur de profil**.

```
TopBar : [logo eDataDoc]  [🔍 Recherche globale ]        [Notifications ●]  [Profil ▾]
         (bannière permanente « MODE SIMULÉ » — jamais confondue avec une vraie auth)

SideNav (sections) :

▸ MON ESPACE
    • Accueil                         /            (tableau de bord PAR RÔLE + onboarding)

▸ CYCLE MISSION                       (BC-01 · BC-02 · BC-04 · BC-05)
    • Calendrier des missions         /calendrier
    • Invitations & décisions         /invitations
      └ (contextuel) Enregistrer une invitation   /invitations/nouvelle
      └ (contextuel) Décision d'engagement & réunions  /invitations/:id
      └ (contextuel) Créer une mission            /missions/nouvelle
      └ (contextuel) Espace mission               /missions/:id
      └ (contextuel) Consolidation & assemblage   /missions/:id/documents/assembler
      └ (contextuel) Sign-off & approbation       /missions/:id/documents/:docId/signoff
      └ (contextuel) Clôture & archivage          /missions/:id/cloture

▸ COLLABORATION                       (BC-03)
    • Request Centre                  /request-centre        (contributeur P04)
      └ (contextuel) Espace de contribution (Draft Zone)  /request-centre/:id
    • Suivi des demandes              /suivi-demandes        (orchestration P03/P05)
      └ (contextuel) Créer une demande d'inputs   /missions/:id/demandes/nouvelle

▸ CONNAISSANCE                        (BC-06 · BC-07)
    • Recherche                       /recherche             (recherche légère globale)
    • Knowledge Centre                /knowledge-centre      (parcourir par catégorie + réutiliser)

▸ GOUVERNANCE
    • Journal d'audit                 /audit
    • Administration des accès        /administration        (RÉSERVÉ P07 — non rendu sinon)

Hors sections (accès dédié) :
    • Consultation SG (mobile)        /m/missions            (accueil de P01 — vue mobile responsive)
```

**Règles de rendu de la nav :**
- Les **titres de section** sont des libellés non cliquables (groupes `role="group"` / `aria-label`), pas des liens.
- **Administration** : item **non rendu** hors P07 (R-ACC-06) — masqué, pas désactivé.
- L'onglet actif = **plus long préfixe** correspondant au chemin (logique déjà présente dans `AppShell.activeNavPath`, à conserver).
- Filet **or** (`#C8A15A`, 3 px) sur l'item actif = seul usage décoratif de l'accent.
- < 900 px : `SideNav` → menu hamburger (drawer) ; les sections deviennent des groupes repliables.

### 1.2 Dédoublonnage **Recherche vs Knowledge Centre**

**Décision : séparation nette (pas de fusion).** Ce sont deux capacités distinctes (BC-07 vs BC-06)
que l'app livrée confondait par un **libellé trompeur** (`/recherche` étiqueté « Recherche & Knowledge
Centre » alors qu'il ne rend que la recherche). On retire ce libellé combiné.

| Aspect | **Recherche** (`/recherche`) | **Knowledge Centre** (`/knowledge-centre`) |
|---|---|---|
| Libellé nav | **« Recherche »** | **« Knowledge Centre »** (EN conservé, `aria-label` FR « Centre de connaissances ») |
| BC | BC-07 Search & Discovery (read-only) | BC-06 Knowledge & Archive |
| Question utilisateur | « Je cherche **un** élément précis, où qu'il soit » | « Je **parcours** la mémoire organisationnelle par catégorie » |
| Interaction | Champ de requête + filtres → **liste de résultats** classés | Navigation **par catégories** (Mission Reports, Références, Templates, Guidelines) → aperçu |
| Point d'entrée | **Champ de recherche global de la TopBar** (partout) + item nav | Item nav |
| Action clé | Ouvrir un résultat **in-app** (jamais de sortie de données) | **Réutiliser** un élément dans la mission courante (réservé P03) |
| Cloisonnement | Résultats filtrés par droits **côté serveur** (R-SRC-02) | Contenus hors périmètre non rendus (R-ACC-04) |

**Ponts entre les deux (évitent la re-confusion) :**
- Le **champ global de la TopBar** alimente **toujours** `/recherche` (jamais le Knowledge Centre).
- Un résultat de recherche de **type report/référence** propose « Ouvrir dans le Knowledge Centre ».
- Le Knowledge Centre expose un bouton **« Rechercher »** qui passe la main à `/recherche` avec le contexte de catégorie pré-filtré.
- **Libellé retiré** : « Recherche & Knowledge Centre » n'apparaît plus nulle part.

### 1.3 Page d'accueil **PAR RÔLE** (P01→P07) + onboarding

Corrige D5 (`DashboardScreen` unique). L'**Accueil** (`/`) devient **role-aware** : au 1er rendu, la
plateforme reconnaît le persona simulé et affiche l'écran d'atterrissage + le CTA principal du rôle.
Chaque accueil affiche, **la première fois** (état `[onboarding]`), une carte d'accueil (1 phrase de
valeur + le CTA), remplacée ensuite par le contenu nominal.

| Rôle | 1er écran (atterrissage) | CTA principal | Onboarding (1 phrase) |
|---|---|---|---|
| **P01** Secrétaire Général | **Consultation SG mobile** `/m/missions` | **« Ouvrir la mission du jour »** | « Vos briefings finaux, toujours à jour, en 1-2 taps. » |
| **P02** Management SG | Accueil `/` filtré **« À décider / À approuver »** | **« Décider un engagement »** / « Approuver un document » | « Vos décisions d'engagement et sign-off, au même endroit, tracés. » |
| **P03** Advisor / DSG *(pivot)* | Accueil `/` **« Mes missions & demandes »** | **« Créer une mission »** | « Préparez une mission complète sans quitter l'outil. » + checklist de démarrage |
| **P04** Contributeur Department | **Request Centre** `/request-centre` | **« Voir mes demandes »** | « Une demande vous attend — répondez en quelques minutes. » |
| **P05** Support / Coordinateur | Accueil `/` **« Suivi & relances »** (focus tracking) | **« Enregistrer une invitation »** / « Relancer les retards » | « Fini le suivi Excel : l'état de chaque demande en un coup d'œil. » |
| **P06** Staff Mission/Protocol/RH/Finance | Accueil `/` **« Mes missions à équiper »** | **« Rattacher un élément logistique »** | « Vos éléments logistiques rattachés à la bonne mission, cloisonnés. » |
| **P07** Administrateur eDataDoc | **Administration des accès** `/administration` | **« Gérer les accès »** / « Publier un mission report » | « Attribuez les accès et publiez sans partage manuel. » |

**Trancher P03 vs P05 sur l'accueil** (cœur de D4) :
- **P03** (orchestrateur) : accueil orienté **production** — missions en cours, demandes à créer/consolider, documents à assembler. CTA = **Créer une mission**.
- **P05** (support) : accueil orienté **suivi** — invitations à enregistrer, demandes en attente/en retard, relances à envoyer. CTA = **Enregistrer une invitation**.
- Les deux voient « Suivi des demandes », mais **P05 y agit sur le cycle de vie** (relancer, annuler, clôturer) tandis que **P03 y crée** de nouvelles demandes et pilote sa mission.

---

## 2. MATRICE RÔLE × PARCOURS × ÉCRAN × ÉTAT

Six parcours (`user-journeys.md`) × P01–P07 × écrans traversés × états requis. Légende cellule :
**A** = acteur principal · **C** = contribue/consulte · **R** = lecture seule · **D** = décide ·
**·** = non concerné. États requis par écran : **Ch** Chargement · **V** Vide · **S** Succès ·
**E** Erreur · **AR** Accès refusé. (Tous les écrans user-facing implémentent au minimum Ch/V/S/E ;
**AR** est marqué là où le cloisonnement/rôle s'applique.)

### Parcours 1 — De l'invitation à la mission prête *(P05, P02, P03)*

| Écran traversé | P01 | P02 | P03 | P04 | P05 | P06 | P07 | États requis |
|---|:--:|:--:|:--:|:--:|:--:|:--:|:--:|---|
| Invitations & décisions (liste) `/invitations` | · | C | C | · | **A** | · | · | Ch · V · S · E |
| Enregistrer une invitation `/invitations/nouvelle` | · | · | · | · | **A** | · | · | Ch · S · E · **AR** (non-P05) |
| Décision d'engagement & réunions `/invitations/:id` | · | **D** | C | · | C | · | · | Ch · V · S · E · **AR** (décision réservée P02 ; réunions P03/P05) |
| Créer une mission `/missions/nouvelle` | · | · | **A** | · | C | · | · | Ch · V · S · E · **AR** (engagement non `Approved`) |
| Espace mission `/missions/:id` | · | C | **A** | · | C | C | · | Ch · V · S · E · **AR** (cloisonnement) |

**Tranche P03 / P05 ici** : **P05** enregistre l'invitation (US-011) et peut gérer les réunions ;
**P02** seul décide `Approve/Decline` ; **P03** crée la mission (US-020) — action **non ouverte à P05**
au niveau du CTA d'accueil, même si P05 peut co-piloter le workspace.

### Parcours 2 — Demander et recevoir des inputs *(P03, P05, P04)*

| Écran traversé | P01 | P02 | P03 | P04 | P05 | P06 | P07 | États requis |
|---|:--:|:--:|:--:|:--:|:--:|:--:|:--:|---|
| Créer une demande d'inputs `/missions/:id/demandes/nouvelle` | · | · | **A** | · | C | · | · | Ch · S · E · **AR** (réservé DataDoc) |
| Suivi des demandes `/suivi-demandes` | · | · | **A** (crée) | · | **A** (relance) | · | · | Ch · V · S · E · **AR** (non-DataDoc) |
| Request Centre `/request-centre` | · | · | · | **A** | · | · | · | Ch · V · S · E · **AR** |
| Espace de contribution (Draft Zone) `/request-centre/:id` | · | · | · | **A** | · | · | · | Ch · V · S · E · **AR** (non-contributeur) |

**Tranche P03 / P05 ici (cœur de D4)** : sur `/suivi-demandes` et la **création**, disambiguïser —
> **P03 CRÉE** la demande d'input (topic, audience, deadline, Directions ciblées) et pilote sa mission.
> **P05 RELANCE** : suit les statuts (reçu / en attente / en retard), envoie les relances tracées,
> annule/clôture une demande. Le bouton **« Créer une demande »** est le CTA de **P03** ; le bouton
> **« Relancer »** (par ligne en retard) est le geste de **P05**. Les deux rôles voient le tableau ;
> **les actions offertes diffèrent selon le rôle** (masquées, pas grisées).

### Parcours 3 — Consolider, assembler et faire signer *(P03, P02, P06)*

| Écran traversé | P01 | P02 | P03 | P04 | P05 | P06 | P07 | États requis |
|---|:--:|:--:|:--:|:--:|:--:|:--:|:--:|---|
| Espace mission → onglet Documents `/missions/:id` | · | C | **A** | · | C | C | · | Ch · V · S · E · **AR** |
| Espace mission → onglet Logistique `/missions/:id` | · | · | C | · | · | **A** | · | Ch · V · S · E · **AR** (cloisonné par domaine) |
| Consolidation & assemblage `/missions/:id/documents/assembler` | · | · | **A** | · | · | · | · | Ch · V · S · E · **AR** |
| Sign-off & approbation `/missions/:id/documents/:docId/signoff` | · | **D** | C (soumet) | · | · | · | · | Ch · V · S · E · **AR** (approbateur d'étape) |

**Tranche** : **P03** assemble et **soumet** au sign-off ; **P02** **approuve / renvoie** (décideur
d'étape) ; **P06** rattache le **matériel logistique/RH/finance cloisonné** (onglet Logistique masqué
hors domaine habilité — R-ACC-04).

### Parcours 4 — Le SG consulte le package final *(P01)*

| Écran traversé | P01 | P02 | P03 | P04 | P05 | P06 | P07 | États requis |
|---|:--:|:--:|:--:|:--:|:--:|:--:|:--:|---|
| Consultation SG (mobile) `/m/missions` | **A** | · | · | · | · | · | · | Ch · V · S · E · **Offline/dégradé** |

**Règle** : lecture seule ; **jamais** exposer un brouillon comme final (badge « Version faisant foi »
uniquement sur la version signée `Approved`, sinon « en attente d'approbation »). Cibles ≥ 44 px,
texte 200 %, robuste en connexion instable (RUX5).

### Parcours 5 — Capturer les décisions et archiver *(P03, P05, P02, P07)*

| Écran traversé | P01 | P02 | P03 | P04 | P05 | P06 | P07 | États requis |
|---|:--:|:--:|:--:|:--:|:--:|:--:|:--:|---|
| Clôture & archivage `/missions/:id/cloture` | · | C | **A** (capture/enrichit/archive) | · | **A** (capture) | · | **A** (publie) | Ch · V · S · E · **AR** (par capacité) |
| Journal d'audit `/audit` | · | R | R | · | R | · | R | Ch · V · S · E |

**Tranche des capacités sur `/cloture`** : **capture** décisions/outcomes = P03 **ou** P05 ;
**enrichir** le mission report = P03 ; **publier / dépublier** (org-wide) = **P07 uniquement** ;
**archiver** = P03 ou P07. Chaque bouton est **conditionné à la capacité** (masqué sinon).

### Parcours 6 — Réutiliser la connaissance *(Tous, pivot P03)*

| Écran traversé | P01 | P02 | P03 | P04 | P05 | P06 | P07 | États requis |
|---|:--:|:--:|:--:|:--:|:--:|:--:|:--:|---|
| Recherche `/recherche` | R | R | **A** | R | R | R | R | Ch · V · S · E · **cloisonné** (résultats filtrés serveur) |
| Knowledge Centre `/knowledge-centre` | R | R | **A** (réutilise) | R | R | R | R | Ch · V · S · E · **AR** (hors périmètre non rendu) |

**Tranche** : la **recherche** est ouverte à tous (résultats **filtrés par droits côté serveur**) ;
la **réutilisation** dans la mission courante (« Reprendre comme base ») est **réservée P03**.

### Parcours transverse — Administration & accès *(P07)*

| Écran traversé | P01 | P02 | P03 | P04 | P05 | P06 | P07 | États requis |
|---|:--:|:--:|:--:|:--:|:--:|:--:|:--:|---|
| Administration des accès `/administration` | · | · | · | · | · | · | **A** | Ch · V · S · E · **AR** (403 neutre non-P07) |

---

## 3. INVENTAIRE DES ÉCRANS *(y compris les 4 placeholders à concevoir)*

Chaque écran : **nom · rôle(s) · objectif (1 phrase) · composants clés · données affichées · états ·
règles métier/confidentialité visibles**. Les 4 écrans marqués **⚑ À CONCEVOIR** sont les placeholders
non implémentés.

### E01 — Accueil / Tableau de bord par rôle *(`/`)*
- **Rôles** : tous (contenu **role-aware**, cf. §1.3).
- **Objectif** : offrir à chaque rôle son point d'entrée et son CTA principal, sans écran vide.
- **Composants** : `RoleHomeHeader` (salutation + rôle), `OnboardingCard` (1re visite), `TaskList` (mes tâches/demandes priorisées), `PrimaryCTA`, raccourcis de section.
- **Données** : tâches/demandes de l'utilisateur (statut, échéance, mission liée), compteur de retards.
- **États** : Chargement (skeleton) · **Vide** = carte onboarding + CTA (jamais cul-de-sac) · Succès · Erreur (retry).
- **Règles** : contenu strictement cloisonné par rôle ; aucune tâche hors périmètre ; P01 est redirigé vers la vue mobile.

### E02 — Calendrier des missions *(`/calendrier`)*
- **Rôles** : P03, P05, P02, (P01 en lecture).
- **Objectif** : visualiser et cadrer les engagements/missions dans le temps, avec cloisonnement des titres confidentiels.
- **Composants** : `CalendarView` (mois/semaine/liste), filtres type + confidentialité, `ConfidentialityBadge`, CTA « Créer une mission ».
- **Données** : engagements (date, type, statut cycle de vie, niveau de confidentialité).
- **États** : mois/semaine/liste · **Vide** (« Aucune mission » → Créer) · Chargement · Erreur.
- **Règles** : **titres confidentiels masqués** aux non-habilités (pas de fuite d'existence) ; calendrier interne SG distinct du public.

### E03 — Invitations & décisions (liste) *(`/invitations`)*
- **Rôles** : P05 (acteur), P02/P03 (consultent).
- **Objectif** : centraliser les invitations reçues et leur statut de décision d'engagement.
- **Composants** : `InvitationsList` (table + `StatusBadge` EngagementDecision), CTA « Enregistrer une invitation » (P05).
- **Données** : invitation (objet, date, source, statut À décider / Engagée / Refusée).
- **États** : Chargement · **Vide** (« Aucune invitation » → Enregistrer, si P05) · Succès · Erreur.
- **Règles** : bouton « Enregistrer » visible **seulement pour P05** ; décision visible mais non éditable ici.

### E04 — Enregistrer une invitation *(`/invitations/nouvelle`)*
- **Rôles** : **P05 uniquement**.
- **Objectif** : saisir une invitation reçue comme point d'entrée unique et tracé.
- **Composants** : `RegisterInvitation` (formulaire : objet, date, source, note), boutons Enregistrer/Annuler.
- **Données** : champs saisis ; à l'enregistrement → ouverture de la décision d'engagement.
- **États** : saisie · Succès (redirige vers `/invitations/:id`) · Erreur (validation) · **Accès refusé** (non-P05).
- **Règles** : validation des champs obligatoires ; **AR** rendu si rôle ≠ P05 (avec sortie).

### E05 — Décision d'engagement & réunions *(`/invitations/:id`)* — **⚑ À CONCEVOIR**
- **Rôles** : **P02 décide** ; **P03/P05 gèrent les réunions**.
- **Objectif** : trancher engagé/refusé (tracé qui/quand) et planifier les réunions de l'engagement.
- **Composants** : `EngagementHeader` + `StatusBadge`, **panneau Décision** (Approuver / Refuser + motif, **visible P02 seulement**), **liste Réunions** (`MeetingsList` add/edit, **P03/P05**), `AuditTrail` (décision tracée), CTA « Créer la mission » **actif seulement si `Approved`** (R-ENG-04).
- **Données** : engagement (objet, date, source, confidentialité), décision (auteur, date), réunions (titre, date, lieu).
- **États** : Chargement · Vide (aucune réunion → Ajouter) · Succès · Erreur · **Accès refusé** (panneau décision masqué hors P02 ; gestion réunions masquée hors P03/P05).
- **Règles** : **décision réservée P02** ; **pas de création de mission sans engagement `Approved`** (bouton masqué/inactif sinon) ; trace immuable de la décision (BC-10).

### E06 — Créer une mission *(`/missions/nouvelle`, `/missions/nouvelle/:engagementId`)*
- **Rôles** : **P03** (P05 co-pilote).
- **Objectif** : provisionner un workspace de mission complet en < 30 s à partir d'un engagement approuvé.
- **Composants** : `CreateMissionWorkspace` (récap données héritées de l'engagement, type de mission, dates, confidentialité), bouton Créer.
- **Données** : données pré-remplies de l'engagement approuvé ; type, meetings, niveau de confidentialité.
- **États** : Chargement · **Vide/guidage** (engagementId absent → « Choisir une invitation approuvée ») · Succès (< 30 s → workspace) · **Erreur explicite + reprise** (jamais d'échec silencieux, RUX1) · **Accès refusé** (engagement non `Approved`).
- **Règles** : R-MIS-01 (pas de mission sans engagement `Approved`) ; confidentialité choisie dès la création (impacte le cloisonnement).

### E07 — Espace mission (workspace) *(`/missions/:id`)*
- **Rôles** : P03 (acteur), P05/P02/P06 (selon onglet).
- **Objectif** : piloter le cycle de vie d'une mission de bout en bout depuis un espace unique.
- **Composants** : `MissionHeader` (statut global + confidentialité), `TabbedWorkspace` — Aperçu | **Réunions** | **Demandes** | **Documents** | **Logistique** (P06, cloisonné) | **Décisions** | **Historique** ; `SourceOfTruthBadge` sur documents.
- **Données** : mission, réunions, demandes liées, documents (version faisant foi), items logistiques (cloisonnés), décisions, audit.
- **États** : Chargement · Vide par onglet (guidant) · Succès · Erreur · **Accès refusé** (onglet Logistique masqué hors domaine habilité).
- **Règles** : R-FIN-01 (une seule version faisant foi) ; **onglet Logistique filtré par domaine** (R-ACC-04) ; libellés FR + entité EN.

### E08 — Créer une demande d'inputs *(`/missions/:id/demandes/nouvelle`, `/demandes/nouvelle`)* — **⚑ À CONCEVOIR**
- **Rôles** : **P03** (DataDoc ; P05 possible mais CTA porté par P03 — cf. D4).
- **Objectif** : cadrer une demande d'input ciblée et guidée vers une ou plusieurs Directions.
- **Composants** : `CreateInputRequest` (formulaire guidé : **topic**, **audience**, **deadline**, **deliverable/format**), **sélecteur de Directions** (multi, ≥ 1 obligatoire), aperçu de la demande, bouton Envoyer.
- **Données** : champs de la demande ; liste des Directions ciblables ; mission de rattachement.
- **États** : saisie · Succès (→ Suivi des demandes) · **Erreur** (champs obligatoires + ≥ 1 Direction, R-INP-01) · **Accès refusé** (non-DataDoc).
- **Règles** : **≥ 1 Direction** requise ; un **Draft par Direction** généré (R-INP-02) ; **AR** rendu hors rôle DataDoc ; notification plateforme émise (DEC-0015).

### E09 — Request Centre *(`/request-centre`)*
- **Rôles** : **P04** (contributeur Department).
- **Objectif** : présenter au contributeur les demandes qui lui sont adressées, prêtes à traiter sans formation.
- **Composants** : `RequestCard`/`RequestTable` (topic, audience, deadline, statut), CTA « Ouvrir » → Draft Zone.
- **Données** : demandes adressées à la Direction du contributeur (topic, deadline, statut Draft).
- **États** : Chargement · **Vide rassurant** (« Rien à faire pour l'instant ») · Succès · Erreur · **Accès refusé**.
- **Règles** : ne montre **que** les demandes de la Direction du contributeur (cloisonnement) ; zéro-formation (RUX2).

### E10 — Espace de contribution (Draft Zone) *(`/request-centre/:id`)*
- **Rôles** : **P04**.
- **Objectif** : rédiger ou déposer une contribution puis la soumettre avec accusé de réception immédiat.
- **Composants** : `ContributionEditor` (rédaction inline ou dépôt fichier via template), brief rappelé, bouton **Soumettre**, `StatusBadge` DraftStatus.
- **Données** : draft (contenu, statut À faire/en cours/soumis), template, brief (topic/audience/deadline).
- **États** : brouillon · soumis (**accusé de réception `role="status"`**) · format invalide · Chargement · Erreur · **Accès refusé** (non-contributeur).
- **Règles** : contribution possible seulement depuis Draft ; « votre input a servi » visible (adoption) ; accusé immédiat.

### E11 — Suivi des demandes *(`/suivi-demandes`)*
- **Rôles** : **P03** (crée) **/ P05** (relance) — **actions différenciées** (D4).
- **Objectif** : donner à l'orchestration une vue temps réel de l'état de toutes les demandes et déclencher relances/actions.
- **Composants** : `RequestTable` (statut par Direction : reçu / en attente / **en retard**), **CTA « Créer une demande » (P03)**, **action « Relancer » par ligne (P05)**, filtres.
- **Données** : demandes (par Direction, statut, deadline, retard dérivé), historique de relance.
- **États** : Chargement · Vide · Succès · Erreur · **Accès refusé** (non-DataDoc).
- **Règles** : **actions conditionnées au rôle** (Créer=P03, Relancer=P05) masquées sinon ; « en retard » dérivé et lisible sans jargon.

### E12 — Consolidation & assemblage *(`/missions/:id/documents/assembler`)*
- **Rôles** : **P03**.
- **Objectif** : sélectionner les contributions reçues et assembler le document final faisant foi.
- **Composants** : `AssemblyPanel` (contributions `Submitted` sélectionnables + ordre des sections + aperçu), `SourceOfTruthBadge`, bouton « Soumettre au sign-off ».
- **Données** : contributions soumises, ordre, document assemblé, version faisant foi.
- **États** : **Vide** (aucun input → renvoi vers Suivi) · sélection · assemblage · Succès (→ sign-off) · Erreur · **Accès refusé**.
- **Règles** : seules les Contributions **`Submitted`** sont assemblables (R-CON-03) ; version soumise = **figée** (R-FIN-04).

### E13 — Sign-off & approbation *(`/missions/:id/documents/:docId/signoff`)*
- **Rôles** : **P02** (approuve), **P03** (a soumis).
- **Objectif** : exécuter le workflow d'approbation multi-étapes et tracer chaque décision (qui/quand/version).
- **Composants** : `SignOffPanel` (aperçu doc figé + décision **Approuver / Renvoyer**), indicateur **« Étape k/n »**, `AuditTrail` immuable.
- **Données** : sign-off (étapes, décisions, version exacte), motif de renvoi.
- **États** : Requested/InReview/Approved/ChangesRequested/Rejected · Chargement · Erreur · **Accès refusé** (non-approbateur de l'étape courante).
- **Règles** : **pas de livraison SG sans `Approved`** sur la version exacte (R-SGN-01) ; multi-étapes configurable (DEC-0016) ; trace immuable (R-SGN-02) ; renvoi = motif clair.

### E14 — Clôture & archivage *(`/missions/:id/cloture`)* — **⚑ À CONCEVOIR**
- **Rôles** : **P03/P05** (capture), **P03** (enrichit), **P07** (publie), **P03/P07** (archive).
- **Objectif** : capturer décisions/outcomes après la mission, publier le mission report et archiver, chaque action conditionnée à la capacité.
- **Composants** : `DecisionCapture` (Commitment/Decision/FollowUpAction), aperçu **Mission Report** (`StatusBadge` Non publié/Publié), boutons **Enrichir** (P03), **Publier/Dépublier** (P07, confirmation), **Archiver** (P03/P07), `AuditTrail`.
- **Données** : outcomes/décisions structurés, mission report (brouillon → publié), état d'archivage.
- **États** : Chargement · Vide (aucune décision → saisir) · Succès · Erreur · **Accès refusé** (par capacité : boutons masqués).
- **Règles** : **publication org-wide réservée P07**, **confirmée et réversible** (R-REP-02/03) ; archivage seulement si Executed + report existant (R-ARC-01) ; publication tracée (BC-10).

### E15 — Consultation SG (mobile) *(`/m/missions`)*
- **Rôles** : **P01** (consommateur final, lecture seule).
- **Objectif** : accéder en mobilité, en 1-2 taps, au package final à jour de la mission du jour.
- **Composants** : `SgMobileConsultation` (liste missions à venir avec package prêt, lecteur document responsive), `SourceOfTruthBadge`.
- **Données** : missions à venir, document final **faisant foi uniquement**.
- **États** : Chargement · Vide · Succès · Erreur · **Offline/dégradé** (RUX5).
- **Règles** : **aucune action d'édition** exposée ; jamais de brouillon comme final (« en attente d'approbation » sinon) ; cibles ≥ 44 px, texte 200 %, `prefers-reduced-motion`.

### E16 — Recherche *(`/recherche`)* — *(dédoublonné)*
- **Rôles** : tous (résultats filtrés serveur).
- **Objectif** : retrouver rapidement un élément précis à travers missions et Knowledge Centre, sans IA.
- **Composants** : `SearchField` (aussi global TopBar), filtres (type, Direction, date), `SearchResultsList` + aperçu in-app, pont « Ouvrir dans le Knowledge Centre ».
- **Données** : entrées d'index (personnes, projets, documents), respectant les droits.
- **États** : Chargement · **Vide** (« Aucun résultat » + suggestions de filtres, pas de cul-de-sac) · résultats · Erreur/indisponible · **cloisonné** (résultats filtrés).
- **Règles** : recherche **légère non-IA** (R-SRC-01) ; **résultats cloisonnés côté serveur** (R-SRC-02) ; aucune sortie de données (aperçu in-app).

### E17 — Knowledge Centre *(`/knowledge-centre`)* — *(dédoublonné)*
- **Rôles** : tous (parcours) ; **réutilisation réservée P03**.
- **Objectif** : parcourir la mémoire organisationnelle par catégorie et réemployer un élément dans la mission courante.
- **Composants** : navigation **par catégories** (Mission Reports, Références, Templates, Guidelines), cartes d'éléments + aperçu, bouton **« Réutiliser »** (P03), bouton « Rechercher » (→ `/recherche`).
- **Données** : reports publiés, références, templates, guidelines (cloisonnés).
- **États** : Chargement · Vide (catégorie sans contenu) · Succès · Erreur · **Accès refusé** (contenus hors périmètre non rendus).
- **Règles** : **« Réutiliser » réservé P03** ; cloisonnement (R-ACC-04) ; distinct de la recherche (§1.2).

### E18 — Centre de notifications *(`/notifications`)*
- **Rôles** : tous.
- **Objectif** : présenter les alertes priorisées et groupées par mission, sans surcharge.
- **Composants** : `NotificationCenter` (liste groupée par mission, non lues/lues), lien vers l'objet concerné.
- **Données** : notifications plateforme (demande, soumission, échéance, décision).
- **États** : Chargement · **Vide** · non lues / lues · Erreur.
- **Règles** : **plateforme uniquement au MVP** (DEC-0015, pas d'e-mail) ; anti-surcharge (RUX6) ; minimum de données sensibles (R-NOT-01).

### E19 — Journal d'audit *(`/audit`)*
- **Rôles** : P02/P03/P05/P07 (lecture).
- **Objectif** : consulter l'historique append-only qui/quand/version des événements significatifs.
- **Composants** : `AuditTrail` (liste immuable, filtres), lecture seule.
- **Données** : événements d'audit (changement de statut, approbation, publication).
- **États** : Chargement · Vide · Succès · Erreur.
- **Règles** : **lecture seule, append-only** ; nominatif à exposer avec parcimonie (renvoi @appsec).

### E20 — Administration des accès *(`/administration`)* — **⚑ À CONCEVOIR**
- **Rôles** : **P07 uniquement**.
- **Objectif** : attribuer/contrôler les accès et publier les mission reports sans partage manuel.
- **Composants** : `AdministrationWorkspace` — onglets **Accès & rôles** (attribution profils/périmètres), **Configuration** (types de mission, Directions, templates), **Publications** (mission reports à publier/dépublier), **Sign-off** (config multi-étapes par défaut), `AuditTrail`.
- **Données** : profils d'accès, rôles P01–P07/Admin, config structurante, reports.
- **États** : Chargement · Vide · Succès · Erreur · **Accès refusé** (rendu si non-P07 ; le serveur renvoie 403 neutre).
- **Règles** : **écran réservé P07** (R-ACC-06) — item de nav non rendu ailleurs, rendu conditionné ; toute action d'accès **tracée** (BC-10) ; publication réversible.

---

## 5. PROMPTS STITCH PAR ÉCRAN

Chaque prompt est **autonome** (rôle, but, layout, composants, états, tokens) et prêt à coller dans
Google Stitch. Rédigés **en anglais** (meilleur rendu Stitch), avec les libellés FR affichés entre
guillemets. **Bloc de style commun** à rappeler en tête de chaque prompt si Stitch perd le contexte :

> **Shared style (eDataDoc):** Microsoft Fluent 2 look. Font `Segoe UI`. Brand blue `#0F4C81` (hover `#0B3A63`, subtle bg `#E8EFF6`). Gold `#C8A15A` decorative only (never a status). Neutrals: text `#1B1B1B`, secondary `#5C5C5C`, border `#D1D1D1`, surface `#FFFFFF`, app bg `#F5F6F8`. Status: success `#0E7A0D`, warning `#8A6D00`, danger `#B10E1C`, info `#0F6CBD` — always with label + icon, never color alone. Confidentiality: violet `#8A3FFC` (Confidential), red `#B10E1C` (Highly confidential). Spacing 4/8/16/24/32, radius 4/8/12. Desktop AppShell: left sidebar 280px with **grouped nav sections**, content max-width 1440px centered, a permanent "MODE SIMULÉ" warning banner. AA contrast, visible focus ring, keyboard operable. French UI labels, English entity names as tooltips (`Department` renders as "Direction").

### Prompt E01 — Role-based Home / Dashboard `/`
```
Design a role-aware home dashboard for "eDataDoc", a Secretary-General back-office collaboration platform (Fluent 2, shared style above). The page adapts to the signed-in simulated role.
Layout: AppShell with grouped left sidebar (sections MON ESPACE, CYCLE MISSION, COLLABORATION, CONNAISSANCE, GOUVERNANCE), top bar (logo, global search, notifications, profile switcher), and a main content column max-width 1440.
Main content: a greeting header "Bonjour — [rôle]", a prominent primary CTA button (brand blue) whose label depends on role (e.g. P03 "Créer une mission", P05 "Enregistrer une invitation", P02 "Décider un engagement"), and a prioritized task list "Mes tâches / demandes" with columns: item, mission liée, échéance, statut badge (info/warning/danger with icon+label).
States to show as variants: (1) Loading = skeleton rows; (2) Empty = a friendly OnboardingCard with a one-line value proposition and the primary CTA (never a dead end); (3) Success = populated task list; (4) Error = inline message with retry.
Rules: show only items within the user's scope; a late item uses the danger token with a "En retard" label and icon.
```

### Prompt E02 — Missions Calendar `/calendrier`
```
Design a missions calendar for eDataDoc (Fluent 2, shared style). Roles: orchestrator (P03), support (P05), management (P02).
Layout: AppShell (grouped sidebar). Main = calendar with a segmented control for Month / Week / List, filters for mission type and confidentiality, and a top-right primary CTA "Créer une mission".
Calendar events show: title, type, a lifecycle StatusBadge, and a confidentiality dot (violet=Confidentiel, red=Fortement confidentiel).
Confidentiality rule (critical): confidential events the current role may not see are NOT rendered at all (no greyed placeholder, no title leak).
States: Month/Week/List views; Empty ("Aucune mission" with a Créer une mission action); Loading skeleton grid; Error with retry.
```

### Prompt E03 — Invitations & Decisions list `/invitations`
```
Design an invitations list screen for eDataDoc (Fluent 2, shared style). Primary role: support coordinator (P05); P02/P03 view only.
Layout: AppShell. Main = a table of invitations with columns: objet, date, source, and an engagement StatusBadge ("À décider"=info, "Engagée"=success, "Refusée"=neutral). Top-right primary CTA "Enregistrer une invitation" — visible ONLY for the support role.
States: Loading skeleton; Empty ("Aucune invitation" with the Enregistrer CTA if support role, otherwise a neutral empty message); Success table; Error retry.
Row click opens the engagement decision screen.
```

### Prompt E04 — Register Invitation `/invitations/nouvelle`
```
Design a single-screen form "Enregistrer une invitation" for eDataDoc (Fluent 2, shared style). Role: support coordinator (P05) ONLY.
Layout: AppShell, centered form card (max 640px): fields "Objet", "Date", "Source", "Note" (optional). Buttons: primary "Enregistrer", subtle "Annuler".
States: Empty form; Success (confirmation then navigate to the decision screen); Error (inline field validation for required fields); Access-denied variant for non-P05 = a "Permission refusée" card with an exit action (never a dead end).
```

### Prompt E05 — Engagement Decision & Meetings `/invitations/:id` (À CONCEVOIR)
```
Design an "engagement decision & meetings" workspace for eDataDoc (Fluent 2, shared style). Two audiences on one screen: a decider (P02) and DataDoc staff (P03/P05).
Layout: AppShell. Header = engagement title, date, source, confidentiality badge, and a StatusBadge ("À décider"/"Engagée"/"Refusée").
Two panels:
1) Decision panel (visible to P02 only): "Approuver" (primary green-intent) / "Refuser" (danger) with a required reason field; shows who/when once decided.
2) Meetings panel (P03/P05): a list of meetings (titre, date, lieu) with add/edit; empty state "Aucune réunion" + "Ajouter une réunion".
Below: an append-only AuditTrail (qui / quand). A primary CTA "Créer la mission" is ENABLED only when the engagement status is "Engagée" (Approved); otherwise it is hidden/disabled with a hint.
States: Loading; Empty meetings; Success; Error; Access-denied (decision panel hidden for non-P02; meetings actions hidden for non-DataDoc).
```

### Prompt E06 — Create Mission `/missions/nouvelle`
```
Design a fast "Créer une mission" screen for eDataDoc (Fluent 2, shared style). Role: orchestrator (P03), co-piloted by support (P05). Goal: provision a mission workspace in under 30 seconds from an approved engagement.
Layout: AppShell, single-screen form card. Show a read-only recap of data inherited from the approved engagement (objet, date, source), then editable fields: type de mission, dates, niveau de confidentialité. Primary button "Créer la mission".
States: Loading; Guidance/empty when no engagement is provided ("Choisir une invitation approuvée" with a link to invitations); Success (fast transition to the workspace); Error = explicit message with a retry (creation must never fail silently); Access-denied when the engagement is not Approved.
Rule: no mission can be created without an approved engagement.
```

### Prompt E07 — Mission Workspace `/missions/:id`
```
Design a mission workspace for eDataDoc (Fluent 2, shared style). Primary role P03; P05/P02/P06 by tab.
Layout: AppShell. MissionHeader = mission title, type, dates, a global lifecycle StatusBadge, and a confidentiality badge. Below, a horizontal tabbed workspace: "Aperçu", "Réunions", "Demandes", "Documents", "Logistique", "Décisions", "Historique".
Documents tab shows a "Version faisant foi" (Source of Truth) badge — exactly one authoritative version per type.
Logistique tab is partitioned by domain (RH/Finance/Protocol): content outside the current role's domain is NOT rendered (no leak), and the tab itself is hidden for roles without any logistics scope.
States per tab: Loading; Empty (guiding action); Success; Error; Access-denied for the Logistique tab.
```

### Prompt E08 — Create Input Request `/missions/:id/demandes/nouvelle` (À CONCEVOIR)
```
Design a guided "Créer une demande d'inputs" form for eDataDoc (Fluent 2, shared style). Role: DataDoc orchestrator (P03). Goal: frame a targeted input request to one or more Directions.
Layout: AppShell, single-screen guided form: "Topic", "Audience", "Deadline" (date), "Deliverable / format", and a multi-select of target "Directions" (at least one required — "Department" entity shown as "Direction"). A live preview card summarizes the request. Primary button "Envoyer la demande".
States: Empty form; Success (navigate to "Suivi des demandes" with a confirmation); Error (validation: required fields AND at least one Direction); Access-denied for non-DataDoc roles = "Permission refusée" card with exit.
Rule: one Draft is generated per selected Direction; a platform notification is emitted (no email at MVP).
```

### Prompt E09 — Request Centre (contributor) `/request-centre`
```
Design a "Request Centre" for eDataDoc (Fluent 2, shared style). Role: Department contributor (P04). Zero-training UX for an occasional user.
Layout: AppShell. Main = a list of request cards addressed to the contributor's Direction, each showing topic, audience, deadline, and a draft StatusBadge, with an "Ouvrir" button leading to the contribution space.
States: Loading skeleton cards; Empty = reassuring "Rien à faire pour l'instant"; Success list; Error retry; Access-denied for non-contributors.
Rule: show only requests for the contributor's own Direction (strict partitioning).
```

### Prompt E10 — Draft Zone (contribution) `/request-centre/:id`
```
Design a "Espace de contribution (Draft Zone)" for eDataDoc (Fluent 2, shared style). Role: Department contributor (P04). Goal: write or upload a contribution and submit it with an immediate receipt.
Layout: AppShell. Left/top = a brief recap (topic, audience, deadline, format). Main = a ContributionEditor supporting inline writing OR file upload against a template. A draft StatusBadge ("À faire / en cours" → "Soumis"). Primary button "Soumettre".
States: Draft (editing); Submitted = a live-region success receipt ("Contribution reçue", role=status); Invalid format error; Loading; Error; Access-denied for non-contributors.
Emphasize reassurance that "votre input a servi".
```

### Prompt E11 — Requests Tracking Dashboard `/suivi-demandes`
```
Design a "Suivi des demandes" dashboard for eDataDoc (Fluent 2, shared style). Two differentiated roles on the same table: orchestrator P03 (creates) and support P05 (chases).
Layout: AppShell. Main = a table of requests with per-Direction status (reçu=success, en attente=info, "En retard"=danger with icon+label), deadline, and mission. Filters on top.
Role-conditioned actions (hide, don't grey): a top-right primary CTA "Créer une demande" is shown to P03; a per-row "Relancer" action is shown to P05 for late rows.
States: Loading; Empty; Success; Error; Access-denied for non-DataDoc roles.
Make the P03-vs-P05 action split explicit in the layout.
```

### Prompt E12 — Consolidation & Assembly `/missions/:id/documents/assembler`
```
Design a "Consolidation & assemblage" screen for eDataDoc (Fluent 2, shared style). Role: orchestrator (P03). Goal: pick submitted contributions and assemble the authoritative final document.
Layout: AppShell. Left = a list of received contributions that are "Soumis" (Submitted), each selectable with a checkbox. Right = an assembly panel with the ordered sections and a live preview, showing a "Version faisant foi" badge. Primary button "Soumettre au sign-off".
States: Empty ("Aucun input reçu" with a link back to Suivi des demandes); Selection; Assembling; Success (navigate to sign-off); Error; Access-denied.
Rule: only Submitted contributions are assemblable; once submitted for sign-off the version is frozen.
```

### Prompt E13 — Sign-off & Approval `/missions/:id/documents/:docId/signoff`
```
Design a "Sign-off & approbation" screen for eDataDoc (Fluent 2, shared style). Roles: approver (P02) and submitter (P03). Goal: run a configurable multi-step approval and trace every decision.
Layout: AppShell. Main = a frozen document preview on the left, a decision panel on the right with primary "Approuver" and "Renvoyer pour correction" (requires a reason). A "Étape k/n" step indicator at the top. Below, an immutable AuditTrail (qui / quand / version).
StatusBadge values: "Approbation demandée", "En revue", "Approuvé", "À corriger", "Rejeté".
States: each status; Loading; Error; Access-denied for anyone who is not the current step's approver.
Rule: no delivery to the SG without an "Approuvé" on the exact version; a return must show a clear reason.
```

### Prompt E14 — Closure & Archiving `/missions/:id/cloture` (À CONCEVOIR)
```
Design a "Clôture & archivage" screen for eDataDoc (Fluent 2, shared style). Capability-gated across roles: capture (P03/P05), enrich (P03), publish (P07), archive (P03/P07).
Layout: AppShell. Section 1 "Décisions & outcomes" = a DecisionCapture form (type: Commitment / Decision / Follow-up action) with a list of captured records. Section 2 "Mission Report" = a report preview with a StatusBadge ("Non publié"/"Publié (org-wide)") and buttons: "Enrichir" (P03), "Publier"/"Dépublier" (P07, with a confirmation dialog and a note that it is reversible), "Archiver" (P03/P07). Below, an AuditTrail.
Each button is shown ONLY if the current role has the capability (hidden otherwise).
States: Loading; Empty (no decision yet → capture); Success; Error; Access-denied per capability.
Rule: org-wide publication is P07-only, confirmed and reversible; archiving only when the mission is Executed and a report exists.
```

### Prompt E15 — SG Mobile Consultation `/m/missions`
```
Design a MOBILE, read-only consultation screen for the Secretary General (P01) in eDataDoc (Fluent 2, shared style). Goal: reach today's final, up-to-date briefing package in 1–2 taps.
Layout: mobile-first (single column, no desktop sidebar), large touch targets ≥44px, text scalable to 200%. A list of upcoming missions with a "package prêt" indicator; tapping opens a responsive document reader showing only the "Version faisant foi".
States: Loading; Empty; Success; Error; Offline/degraded (a clear banner, cached last-known content where possible). Respect prefers-reduced-motion.
Rule: no editing actions anywhere; never show a draft as final — if unsigned, show "En attente d'approbation".
```

### Prompt E16 — Search `/recherche`
```
Design a lightweight, non-AI global search screen for eDataDoc (Fluent 2, shared style). Open to all roles; results are server-filtered by permissions.
Layout: AppShell. Top = a prominent SearchField (also present in the top bar) with filters (type, Direction, date). Main = a results list (people, projects, documents) with an in-app preview pane (no external data egress). A result of type report/reference offers "Ouvrir dans le Knowledge Centre".
States: Loading; Empty ("Aucun résultat" with suggested filters — never a dead end); Results; Unavailable/Error; Partitioned (results silently filtered by rights, no leak).
Keep it clearly distinct from the Knowledge Centre (this is find-one-thing, not browse).
```

### Prompt E17 — Knowledge Centre `/knowledge-centre`
```
Design a "Knowledge Centre" browse screen for eDataDoc (Fluent 2, shared style). Open to all for browsing; the "Réutiliser" action is reserved for the orchestrator (P03).
Layout: AppShell. Main = category navigation ("Mission Reports", "Références", "Templates", "Guidelines") with element cards and a preview. Each card (for P03) has a "Réutiliser" button to bring it into the current mission. A secondary "Rechercher" button hands off to the Search screen with the current category pre-filtered.
States: Loading; Empty (a category with no content); Success; Error; Access-denied (out-of-scope content is not rendered).
Keep it clearly distinct from Search (this is browse-the-memory, not query).
```

### Prompt E18 — Notification Center `/notifications`
```
Design a notification center for eDataDoc (Fluent 2, shared style). Open to all roles.
Layout: AppShell. Main = notifications grouped by mission, with unread/read distinction, each linking to the concerned object (request, submission, deadline, approval decision). Anti-overload: group and prioritize, avoid a long flat firehose.
States: Loading; Empty; Unread/Read; Error.
Rule: platform notifications only at MVP (no email); minimal sensitive data in each notification.
```

### Prompt E19 — Audit Trail `/audit`
```
Design a read-only audit journal for eDataDoc (Fluent 2, shared style). Roles: management/orchestrator/support/admin (read).
Layout: AppShell. Main = an immutable, append-only list of significant events (status changes, approvals with who/when/version, publications), with filters. No edit actions.
States: Loading; Empty; Success; Error.
Rule: strictly read-only; expose personal names sparingly.
```

### Prompt E20 — Administration `/administration` (À CONCEVOIR)
```
Design an "Administration des accès" workspace for eDataDoc (Fluent 2, shared style). Role: platform administrator (P07) ONLY.
Layout: AppShell. Tabbed workspace: "Accès & rôles" (assign access profiles / scopes to roles P01–P07/Admin), "Configuration" (mission types, Directions, templates), "Publications" (mission reports to publish/unpublish, reversible, with confirmation), "Sign-off" (default multi-step configuration). Below, an AuditTrail of access changes.
States: Loading; Empty; Success; Error; Access-denied = if a non-P07 reaches this screen, render a neutral "Permission refusée" card with an exit (the server also returns a neutral 403).
Rule: this whole screen and its nav item are reserved to P07; every access change is traced.
```

---

## Traçabilité

- **Amont** : `personas.md`, `user-journeys.md` (6 parcours + transverse), `design-system.md` (tokens Fluent 2 + identité eDataDoc), `handoff-dev.md` (cartographie écrans↔BC), `bounded-contexts.md` (BC-01…BC-10), `ubiquitous-language.md` (mapping FR/EN, ADR-023) ; code `src/web/src/app/*` (constat des défauts D1–D5).
- **Aval** : @developpeur (refonte `AppShell` nav groupée + accueil role-aware + 4 écrans placeholders + dédoublonnage recherche/KC + différenciation P03/P05), @po (US de refonte UI si nécessaire), @qa (états par écran §3, matrice §2), @ui-designer (génération Stitch §5).
- Matrice : `livrables/_governance/traceability-matrix.md`.

## check_sortie

```yaml
check_sortie:
  agent: "@ui-designer"
  journal_a_jour: "NA"
  changelog_impacte: "O"
  traceabilite_impactee: "NA"
  fichiers_modifies:
    - livrables/02-ui/design-brief-export.md
```
