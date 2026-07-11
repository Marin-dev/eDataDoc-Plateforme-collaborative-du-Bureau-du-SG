# RUNBOOK — Parcours d'un engagement de bout en bout, par rôle

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `src/web/src/app/routes.tsx` (les 22 patterns de route réels)
- `src/web/src/app/ProfileContext.tsx`, `src/web/src/app/AppShell.tsx` (7 personas + sélecteur de profil + navigation)
- `src/web/src/app/screens.tsx` (câblage écran → composant → callbacks de navigation)
- Tous les composants d'écran réels sous `src/web/modules/**` (libellés exacts des boutons, préconditions rôle/état)
- `src/Host/EDataDoc.Api/Program.cs` (données de démonstration NonProduction : engagements, missions, demandes, contributions)
- `src/web/e2e/smoke.e2e.ts`, `src/web/e2e/production-signoff.e2e.ts` (preuves L3 : URL réellement rendues contre le back)
- `livrables/00-contexte/infrastructure-locale.md` (ports, commandes de démarrage — source de vérité runtime)
**Status**: Draft (documentation opérationnelle G6)

---

## Avertissement de fidélité

Ce runbook décrit **uniquement** ce qui est réellement livré dans le front (`src/web/`). Chaque
URL citée existe dans `routes.tsx` ; chaque libellé de bouton est le **texte exact** rendu par le
composant (apostrophes typographiques `'` incluses). Les points où l'utilisateur reste bloqué sont
signalés en **§5 (Points de blocage & pièges)** — ils expliquent pourquoi un parcours ne « se
déroule » pas naturellement même si tous les écrans existent.

> **Note d'exactitude** : le commentaire d'en-tête de `routes.tsx` mentionne encore « 4 écrans
> placeholder » (invitation, créer-demande, clôture, administration). C'est **périmé** : le code
> importe aujourd'hui un composant RÉEL pour les 22 routes. Le seul écran « placeholder » restant
> est le fallback **« Page introuvable »** (route inexistante). Aucun des parcours ci-dessous ne
> traverse un placeholder.

---

## Prérequis runtime (démarrer la plateforme)

Source de vérité : `livrables/00-contexte/infrastructure-locale.md`. En résumé :

| Composant | Commande | URL |
|---|---|---|
| Back (host .NET) | `dotnet run --project src/Host/EDataDoc.Api --urls http://localhost:5000` **avec `EDATADOC_ENVIRONMENT=NonProduction`** | `http://localhost:5000` (sonde `/health`) |
| Front (Vite) | `npm run dev` (dans `src/web/`) | `http://localhost:5173` (proxy `/api → :5000`) |

- **`EDATADOC_ENVIRONMENT=NonProduction` est obligatoire** : c'est la barrière A-SIM. Sans elle, la
  connexion simulée par profil **et toutes les données de démonstration** (engagements, missions,
  demandes) ne sont **pas** amorcées → les écrans se rendent mais sont vides, et les appels
  `/api/v1/*` peuvent renvoyer 404. C'est une cause fréquente de « je n'arrive pas à dérouler ».
- **Routage par hash** : toutes les URL sont préfixées `#`. Exemple :
  `http://localhost:5173/#/invitations`. Dans ce document, on note le chemin `/invitations`
  (à lire `…/#/invitations`).

---

## 1. Les 7 rôles et le changement de rôle

Il n'y a **pas d'authentification réelle au MVP** (US-001) : on choisit un **profil simulé**. Une
bannière permanente **« ⚠ Mode simulé »** reste affichée en haut (US-093). Le profil choisi ne fait
qu'orienter l'**affichage** (masquage d'actions par rôle) ; **toutes les autorisations restent
décidées côté serveur** (le cookie `x-sim-profile` est renvoyé au back).

| Persona | Libellé UI (sélecteur) | Rôle métier (canonique) | Ce qu'il fait dans le cycle |
|---|---|---|---|
| **P03** | Advisor / DSG | Orchestrator (DataDoc pivot) | **Pivot** : crée la mission, crée/pilote les demandes d'inputs, assemble le document final, enrichit et archive le rapport, réutilise la connaissance |
| **P05** | Support Staff / Coordinateur | Office Coordinator | Enregistre l'invitation, gère les réunions, relance/renvoie/annule les demandes, capture les décisions |
| **P04** | Contributeur Department | Department Contributor | Reçoit les demandes de sa Direction, rédige/soumet sa contribution ou déclare « aucune contribution prévue » |
| **P02** | Management SG | SG Management (sign-off) | **Décide** l'engagement (Approuver / Refuser), **approuve** le sign-off du document final |
| **P06** | Staff Mission / Protocol / RH / Finance | Specialised Logistics | Logistique cloisonnée par domaine (voyage, protocole, RH, Finance), accès aux contenus C3 de son domaine |
| **P01** | Secrétaire Général | Secretary General (mobile) | Consultation **mobile, lecture seule** des dossiers de mission prêts |
| **P07** | Administrateur eDataDoc | Platform Administrator | Administration des accès (profils/rôles, cloisonnement, profondeur sign-off, garde-fou), publie le rapport org-wide, lit le journal d'audit |

### ÉTAPE 0 de tout parcours — changer de rôle

1. En **haut à droite** de la barre supérieure (après la cloche de notifications) se trouve le
   **sélecteur de profil** (`ProfileSwitcher`). Il affiche le profil courant (ex. « Advisor / DSG »).
2. Ouvrir le sélecteur et choisir le persona voulu (P01…P07).
3. Effet immédiat : l'interface se recharge sur le nouveau rôle (localStorage `edatadoc.simProfile`
   + cookie `x-sim-profile`). Les items de navigation réservés apparaissent/disparaissent
   (ex. **Administration des accès** et **Journal d'audit** ne sont visibles **que** pour P07).

> **Redirection P01** : dès que vous passez en **P01 (Secrétaire Général)**, l'accueil `/` vous
> redirige automatiquement vers **`/m/missions`** (consultation mobile). C'est voulu (US-060).

---

## 2. Vue d'ensemble — 3 phases, écrans et rôles acteurs

| Phase | Objectif | Écrans (URL) | Rôles acteurs |
|---|---|---|---|
| **1. Préparation de mission** | De l'invitation reçue à la collecte des inputs | `/invitations`, `/invitations/nouvelle`, `/invitations/:id`, `/missions/nouvelle/:engagementId`, `/missions/:id`, `/missions/:id/demandes/nouvelle` (ou `/demandes/nouvelle`), `/request-centre`, `/request-centre/:id`, `/suivi-demandes` | P05 (enregistre), P02 (décide), P03 (crée mission + demandes), P04 (contribue), P03/P05 (suivi) |
| **2. Exécution** | Consolider, faire approuver, livrer, exécuter | `/missions/:id`, `/missions/:id/documents/assembler`, `/missions/:id/documents/:docId/signoff`, `/m/missions` | P03 (assemble + pilote le cycle), P02 (approuve le sign-off), P01 (consulte) |
| **3. Post-mission follow-up** | Capturer les décisions, publier, archiver, capitaliser | `/missions/:id/cloture`, `/knowledge-centre`, `/recherche`, `/audit` | P03/P05 (capture), P03 (enrichit/archive/réutilise), P07 (publie/audit) |

Transverses (tout au long) : `/` (accueil role-aware), `/notifications`, `/calendrier`.

---

## 3. Parcours par phase — étapes numérotées

Légende des colonnes : **Qui** (persona) · **Écran** · **URL** · **Action** (libellé EXACT) ·
**Précondition** (rôle + état) · **Résultat** (ce qui se passe / URL suivante).

### PHASE 1 — Préparation de mission

#### 1A. Enregistrer l'invitation — **P05 (Support)**

| # | Qui | Écran | URL | Action (libellé exact) | Précondition | Résultat |
|---|---|---|---|---|---|---|
| 1 | P05 | Invitations & décisions | `/invitations` | Bouton **« Enregistrer une invitation »** (en haut) | Profil **P05** (le bouton est **masqué**, pas grisé, pour les autres rôles) | Ouvre `/invitations/nouvelle` |
| 2 | P05 | Enregistrer une invitation | `/invitations/nouvelle` | Renseigner **Objet**, **Pays**, **Lieu**, **Début**, **Fin** (+ Type, Confidentialité), puis **« Enregistrer l'invitation »** | Profil P05 ; le bouton reste **désactivé** tant que Objet/Pays/Lieu/Début/Fin ne sont pas valides (`Fin ≥ Début`) | Écran de succès « Invitation enregistrée » (statut « À décider ») + entrée d'audit |
| 3 | P05 | Succès | `/invitations/nouvelle` | **« Aller à la décision d'engagement »** | Une invitation vient d'être créée | Ouvre `/invitations/:id` (l'engagement créé) |

> Un non-P05 qui ouvre `/invitations/nouvelle` voit un écran « Enregistrement réservé au profil
> Support » avec **« Retour aux invitations »** (pas de cul-de-sac, pas de fuite).

#### 1B. Décider l'engagement — **P02 (Management SG)**

| # | Qui | Écran | URL | Action (libellé exact) | Précondition | Résultat |
|---|---|---|---|---|---|---|
| 4 | P02 | Invitations & décisions | `/invitations` | Cliquer la ligne de l'invitation « À décider » | Profil P02 ; l'engagement est **Pending** | Ouvre `/invitations/:id` |
| 5 | P02 | Décision d'engagement & réunions | `/invitations/:id` | **« Approuver l'engagement »** (ou **« Refuser l'engagement »** — un **motif est obligatoire** pour refuser) | **Profil P02** + engagement **Pending** ; sinon les 2 boutons sont **absents** (bloc « Décision réservée au décideur habilité ») | Badge « Mission engagée » ; le CTA **« Créer la mission »** apparaît |

#### 1C. Créer la mission — **P03 (Advisor / DSG)**

| # | Qui | Écran | URL | Action (libellé exact) | Précondition | Résultat |
|---|---|---|---|---|---|---|
| 6 | P03 | Décision d'engagement | `/invitations/:id` | **« Créer la mission »** | Engagement **Approved** (`isApproved`) | Ouvre `/missions/nouvelle/:engagementId` (récap en lecture) |
| 7 | P03 | Créer une mission | `/missions/nouvelle/:engagementId` | **« Créer la mission »** (barre d'action ; « Annuler » à côté) | Profil P03 ; l'engagement doit être **Approved** (sinon « Retour à la décision d'engagement ») | `POST /api/v1/missions` → ouvre `/missions/:id` (workspace de la mission provisionnée) |

> **Récap en lecture** : l'écran ne redemande **aucune** saisie ; il reprend les infos de
> l'invitation approuvée. Le bouton n'est désactivé que pendant la création (« Création de la
> mission… »).

#### 1D. Créer les demandes d'inputs — **P03 (Advisor / DSG)**

| # | Qui | Écran | URL | Action (libellé exact) | Précondition | Résultat |
|---|---|---|---|---|---|---|
| 8 | P03 | Espace mission | `/missions/:id` | **« Créer une demande »** (en-tête, ou onglet **Demandes**) | **`canPilot` = P03/P05** ; sinon le bouton est **masqué** | Ouvre `/missions/:id/demandes/nouvelle` |
| 9 | P03 | Créer une demande d'inputs | `/missions/:id/demandes/nouvelle` | Renseigner **Titre**, **Livrables**, **Sujet**, ≥1 **Direction destinataire**, **Échéance** (date **future**), puis **« Envoyer la demande »** | Profil **P03/P05** ; le bouton reste **désactivé** tant que les 5 champs requis ne sont pas valides | « Demande envoyée à N Direction(s) » (un draft par Direction) → **« Voir le suivi des demandes »** ouvre `/suivi-demandes` |

> Variante sans mission dans l'URL : `/demandes/nouvelle` (même écran, atteint depuis
> `/suivi-demandes` → **« Créer une demande »**, réservé **P03**).

#### 1E. Contribuer (côté Direction) — **P04 (Contributeur Department)**

| # | Qui | Écran | URL | Action (libellé exact) | Précondition | Résultat |
|---|---|---|---|---|---|---|
| 10 | P04 | Request Centre (Mes demandes) | `/request-centre` | **« Contribuer »** sur la carte de la demande | Profil P04 ; une demande est adressée à sa Direction | Ouvre `/request-centre/:draftId` (Draft Zone) |
| 11 | P04 | Espace de contribution (Draft Zone) | `/request-centre/:id` | Saisir **Votre contribution**, puis **« Soumettre ma contribution »** — **ou** **« Déclarer « aucune contribution prévue » »** → **« Confirmer »** | **`canContribute` = P04** + demande **Pending/Overdue** ; le contenu doit être non vide pour soumettre | « Contribution reçue » (Soumis → Reçu) ; la contribution devient sélectionnable à l'assemblage |

#### 1F. Suivre / relancer les demandes — **P03/P05**

| # | Qui | Écran | URL | Action (libellé exact) | Précondition | Résultat |
|---|---|---|---|---|---|---|
| 12 | P03/P05 | Suivi des demandes | `/suivi-demandes` | **« Relancer »** → **« Envoyer la relance »** | **`canManage` = P03/P05** + statut **Pending/Overdue** | `POST /drafts/:id/remind` ; « Relance envoyée » |
| 13 | P03/P05 | Suivi des demandes | `/suivi-demandes` | **« Renvoyer en révision »** → **« Confirmer »** (Feedback **requis**) | `canManage` + statut **Submitted** | La contribution repart en révision |
| 14 | P03/P05 | Suivi des demandes | `/suivi-demandes` | **« Annuler »** → **« Confirmer »** (Motif optionnel) | `canManage` + Pending/Submitted/Overdue | La demande est annulée |

> Filtres KPI (chips) : **« En attente · Pending »**, **« Reçues · Submitted »**,
> **« En retard · Overdue »**, **« Sans input prévu »** ; **« Réinitialiser les filtres »**.

### PHASE 2 — Exécution

#### 2A. Consolider & assembler le document final — **P03**

| # | Qui | Écran | URL | Action (libellé exact) | Précondition | Résultat |
|---|---|---|---|---|---|---|
| 15 | P03 | Espace mission | `/missions/:id` | Onglet **Documents** → **« Assembler »** (ou état vide → **« Assembler le dossier »**) | **`canPilot` = P03/P05** | Ouvre `/missions/:id/documents/assembler` |
| 16 | P03 | Consolidation & assemblage | `/missions/:id/documents/assembler` | Cocher ≥1 contribution reçue, (option : **Type de document**, **Regroupement**), puis **« Assembler / Generate Document »** | Au moins 1 input reçu ; le bouton est **désactivé** si aucune case cochée | Reçu d'assemblage + badge **« Version faisant foi »** ; le bouton de soumission apparaît |
| 17 | P03 | Consolidation & assemblage | `/missions/:id/documents/assembler` | **« Soumettre au sign-off / Submit for sign-off »** | Un document final vient d'être généré (`receipt`) | `submitForSignOff` → ouvre `/missions/:id/documents/:docId/signoff` |

> Alternative à l'assemblage (même écran, sous-bloc **Importer un document final**) :
> choisir un fichier → **« Importer le document / Upload »** → **« Soumettre au sign-off / Submit
> for sign-off »** (US-042). Pour un fichier **C3**, la **Direction propriétaire** est obligatoire.

#### 2B. Approuver le sign-off — **P02**

| # | Qui | Écran | URL | Action (libellé exact) | Précondition | Résultat |
|---|---|---|---|---|---|---|
| 18 | P02 | Sign-off (approbation) | `/missions/:id/documents/:docId/signoff` | **« Approuver »** — ou **« Renvoyer pour correction »** / **« Rejeter »** (motif **obligatoire** pour ces deux) | **`canDecideCurrentStep`** (approbateur habilité de l'étape courante, P02) ; sinon panneau de suivi en lecture seule (aucun bouton) | Décision enregistrée dans l'historique **append-only** ; version « Approuvé » |

> L'historique « Historique des décisions · Approval audit trail (append-only) » est en lecture
> seule : **aucun** bouton de modification/suppression (invariant).

#### 2C. Piloter le cycle de vie de la mission — **P03**

Dans `/missions/:id`, l'en-tête affiche **un** bouton d'étape suivante selon l'état courant
(réservé **`canPilot` = P03/P05**). Enchaînement des libellés exacts :

`Démarrer la préparation` → `Marquer le package assemblé` → `Lancer le sign-off` → `Livrer au SG`
→ `Marquer exécutée` → `Saisir les décisions` → `Archiver`.

| # | Qui | Écran | URL | Action | Précondition | Résultat |
|---|---|---|---|---|---|---|
| 19 | P03 | Espace mission | `/missions/:id` | Cliquer le bouton d'étape courant (ex. **« Livrer au SG »**) | `canPilot` + un `nextStep` existe pour l'état | `POST /missions/:id/transition` ; l'état avance d'un cran |

#### 2D. Consulter le dossier livré — **P01 (SG, mobile)**

| # | Qui | Écran | URL | Action (libellé exact) | Précondition | Résultat |
|---|---|---|---|---|---|---|
| 20 | P01 | Consultation SG (mobile) | `/m/missions` | Toucher une **carte mission** (aria « ouvrir le document faisant foi ») | Profil P01 ; un package est **Livré au SG** | Aperçu in-app du document (lecture seule) ; retour via « Retour à la liste » |

### PHASE 3 — Post-mission follow-up

> **⚠ Accès à l'écran de clôture** : il n'existe **aucun bouton** dans l'espace mission qui ouvre
> `/missions/:id/cloture`. On y accède **par l'URL directe** (voir §5, piège majeur). Le contenu de
> la clôture est réel et câblé — c'est seulement son point d'entrée qui manque.

#### 3A. Capturer les décisions & archiver — **P03/P05/P07**

| # | Qui | Écran | URL | Action (libellé exact) | Précondition | Résultat |
|---|---|---|---|---|---|---|
| 21 | P03/P05 | Capture des décisions & archivage | `/missions/:id/cloture` | Remplir le formulaire de décision → **« Ajouter une décision »** | **`canCapture` = P03/P05** | La décision apparaît dans la liste |
| 22 | P03 | Clôture & archivage | `/missions/:id/cloture` | **« Enrichir le rapport (P03) »** (ou **« Modifier les métadonnées (P03) »**) → **« Enregistrer le rapport »** | **`canEnrich` = P03** + rapport **non publié** | Le rapport passe à l'état « Enrichi » |
| 23 | **P07** | Clôture & archivage | `/missions/:id/cloture` | **« Publier (org-wide) (P07) »** → **« Confirmer la publication »** | **`canPublish` = P07** + cycle **Enriched** (bouton désactivé sinon) ; réversible via **« Dépublier »** | Rapport publié org-wide (visible Knowledge Centre) |
| 24 | P03/P07 | Clôture & archivage | `/missions/:id/cloture` | **« Archiver la mission »** → **« Confirmer l'archivage »** | **`canArchive` = P03/P07** + un rapport existe | « Mission archivée » |

#### 3B. Capitaliser — **P03 (réutilisation), tous (recherche), P07 (audit)**

| # | Qui | Écran | URL | Action (libellé exact) | Précondition | Résultat |
|---|---|---|---|---|---|---|
| 25 | P03 | Knowledge Centre | `/knowledge-centre` | **« Réutiliser »** sur une entrée → choisir une mission éditable → **« Réutiliser »** | **`canReuse` = P03** ; sinon « La réutilisation … est réservée à l'Advisor / DSG » | Contenu réutilisé → **« Ouvrir la mission »** possible |
| 26 | tous | Recherche | `/recherche` | Saisir un terme → **« Rechercher »** → ouvrir un résultat | Résultats **filtrés côté serveur** par habilitation | Ouvre `/missions/:id` (résultat de type Mission ou lié à une mission) |
| 27 | **P07** | Journal d'audit | `/audit` | Filtrer (**Type d'événement**, **Période**) ; lecture seule | Item de nav **visible uniquement pour P07** ; serveur revalide | Consultation du registre append-only |

---

## 4. Happy path continu de bout en bout (enchaînement des URL)

Objectif : prouver qu'un engagement va **de la création jusqu'à la clôture/archivage** sans
cul-de-sac. On s'appuie sur les **données de démonstration NonProduction** (Program.cs). Les IDs
d'engagement sont **déterministes** dans l'ordre d'amorçage : **ENG-0001**, **ENG-0002**, **ENG-0003**.

**Données de démo utiles :**
- `ENG-0001` — « Sommet économique régional » (**Pending**, à approuver soi-même).
- `ENG-0003` — « Visite officielle — délégation ministérielle » (**déjà Approved** + 1 réunion).
- `MIS-DEMO-01` — mission de démo **complète** : demande + **contribution Finance soumise** (assemblable), Mission Report auto-créé (clôture), traitée **Executed** (archivable). **C'est la seule mission habilitée de bout en bout** pour l'assemblage / le sign-off / la clôture (allow-list NonProduction).

### Chemin recommandé (prouvé L3 par les smokes E2E)

| Étape | Rôle | URL | Geste |
|---|---|---|---|
| 0 | — | `/#/` | Sélecteur de profil → **P05** |
| 1 | P05 | `/#/invitations` | **« Enregistrer une invitation »** |
| 2 | P05 | `/#/invitations/nouvelle` | Remplir + **« Enregistrer l'invitation »** → **« Aller à la décision d'engagement »** |
| 3 | — | (sélecteur) | Passer en **P02** |
| 4 | P02 | `/#/invitations/ENG-0001` | **« Approuver l'engagement »** |
| 5 | — | (sélecteur) | Passer en **P03** |
| 6 | P03 | `/#/invitations/ENG-0001` | **« Créer la mission »** |
| 7 | P03 | `/#/missions/nouvelle/ENG-0001` | **« Créer la mission »** → redirige vers `/#/missions/{MIS-000X}` |
| — | | | **↳ Bascule vers la mission de démo pour la suite documentaire (voir §5, piège #2)** |
| 8 | P04 | `/#/request-centre` | Passer en **P04**, **« Contribuer »** sur la demande de `MIS-DEMO-01`, saisir + **« Soumettre ma contribution »** |
| 9 | P03 | `/#/missions/MIS-DEMO-01` | Passer en **P03**, onglet **Documents** → **« Assembler »** |
| 10 | P03 | `/#/missions/MIS-DEMO-01/documents/assembler` | Cocher la contribution Finance → **« Assembler / Generate Document »** → **« Soumettre au sign-off / Submit for sign-off »** |
| 11 | P02 | `/#/missions/MIS-DEMO-01/documents/{docId}/signoff` | Passer en **P02** → **« Approuver »** |
| 12 | P03 | `/#/missions/MIS-DEMO-01` | Piloter le cycle : boutons d'étape jusqu'à **« Livrer au SG »** puis **« Marquer exécutée »** |
| 13 | P01 | `/#/m/missions` | Passer en **P01** → toucher la carte mission (consultation lecture seule) |
| 14 | P03 | `/#/missions/MIS-DEMO-01/cloture` | Passer en **P03**, **URL directe** → **« Ajouter une décision »** puis **« Enrichir le rapport (P03) »** → **« Enregistrer le rapport »** |
| 15 | P07 | `/#/missions/MIS-DEMO-01/cloture` | Passer en **P07** → **« Publier (org-wide) (P07) »** → **« Confirmer la publication »** |
| 16 | P03/P07 | `/#/missions/MIS-DEMO-01/cloture` | **« Archiver la mission »** → **« Confirmer l'archivage »** ⇒ « Mission archivée » |
| 17 | P03 | `/#/knowledge-centre` | Le rapport publié apparaît ; **« Réutiliser »** capitalise sur une nouvelle mission |

À l'issue de l'étape 16, l'engagement a parcouru **Préparation → Exécution → Post-mission** sans
cul-de-sac (chaque écran offre une sortie). Les seules **discontinuités** sont les **basculements de
profil** (attendus — c'est un workflow multi-acteurs) et le **saut vers `MIS-DEMO-01`** + l'**URL
directe de clôture**, tous deux détaillés en §5.

---

## 5. Points de blocage & pièges (pourquoi « ça ne se déroule pas »)

### Piège #1 — L'environnement n'est pas `NonProduction` ⇒ écrans vides
Sans `EDATADOC_ENVIRONMENT=NonProduction`, ni la connexion simulée ni les données de démo ne sont
amorcées : les écrans se rendent (états « Vide »/« Aucune … ») et certains appels renvoient 404.
**Correctif** : démarrer le host avec cette variable (§Prérequis runtime).

### Piège #2 — Une mission fraîchement créée n'est PAS assemblable/clôturable
L'allow-list NonProduction habilite **uniquement `MIS-DEMO-01`** pour les surfaces documentaires
(BC-04 assemblage/sign-off) et de clôture (BC-06), et `MIS-DEMO-01`/`MIS-KC-DEMO` pour le Knowledge
Centre. Une mission provisionnée via `Créer la mission` reçoit un ID **`MIS-000X`** hors allow-list :
l'espace mission s'ouvre et se pilote, mais **assembler / signer / clôturer** cette mission échouera
(404/403). **Pour dérouler la phase documentaire de bout en bout, piloter `MIS-DEMO-01`** (via
`/#/missions/MIS-DEMO-01`). *(Référence : `Program.cs` `authorizedDocumentMissions`, `authorizedMissions`, `editableReuseMissions`.)*

### Piège #3 — L'écran de clôture n'a aucun point d'entrée dans l'UI (dead-end de découverte)
`/missions/:id/cloture` (capture des décisions, publication, archivage) est **réel et câblé**, mais
**aucun bouton** de l'espace mission n'y mène. On ne peut l'atteindre qu'en **tapant l'URL**
`/#/missions/MIS-DEMO-01/cloture`. C'est le blocage principal du **post-mission follow-up**.
**Action requise (@ux + @developpeur)** : ajouter un CTA « Clôturer / Archiver » dans
`MissionWorkspace` (état `Executed`/`OutcomesCaptured`) vers `/missions/:id/cloture`.

### Piège #4 — Le calendrier n'ouvre pas les missions
`/calendrier` est **en lecture seule** : les lignes **ne sont pas cliquables** vers un espace
mission (seul **« Créer une mission »** agit). Pour ouvrir une mission existante, utiliser :
`/recherche` (ouvrir un résultat), `/notifications` (ouvrir la mission), `/knowledge-centre`
(« Ouvrir la mission »), le flux de création (redirection auto), ou l'**URL directe**
`/#/missions/MIS-DEMO-01`. **Action possible (@ux)** : rendre les lignes du calendrier navigables.

### Piège #5 — Actions masquées par rôle/état (cloisonnement R5) — ce n'est pas un bug
Conformément à la règle R5 (masquer, pas griser), une action **absente** signifie **rôle ou état
inadéquat**, pas une panne :
- **« Enregistrer une invitation »** : visible **P05** seulement.
- **« Approuver / Refuser l'engagement »** : visibles **P02** + engagement **Pending** seulement.
- **« Créer la mission »** : visible seulement quand l'engagement est **Approved**.
- **« Créer une demande » / « Assembler » / boutons d'étape** : visibles **P03/P05** (`canPilot`).
- **« Publier (org-wide) »** : **P07** + rapport **Enriched**.
- **Journal d'audit** & **Administration des accès** dans la nav : **P07** seulement.
- **Sign-off** : boutons de décision seulement pour l'**approbateur habilité de l'étape** (P02) ;
  les autres voient un panneau de suivi en lecture seule.

### Piège #6 — Boutons de soumission désactivés tant que le formulaire est incomplet
Ce sont des gardes de validation, pas des blocages :
- **Enregistrer l'invitation** : requiert Objet, Pays, Lieu, Début, Fin (`Fin ≥ Début`).
- **Envoyer la demande** : requiert Titre, Livrables, Sujet, ≥1 Direction, Échéance **future**.
- **Assembler / Generate Document** : requiert ≥1 contribution **cochée**.
- **Soumettre au sign-off** : requiert un document final **généré/importé** au préalable.
- **Renvoyer pour correction / Rejeter** (sign-off) et **Renvoyer en révision** (suivi) : **motif/feedback obligatoire**.

### Piège #7 — IDs de démonstration à connaître
- Engagements : **`ENG-0001`** (Pending), **`ENG-0002`** (Pending, confidentiel), **`ENG-0003`** (Approved + réunion).
- Missions : **`MIS-DEMO-01`** (complète, assemblable/clôturable), `MIS-DEMO-02`, `MIS-DEMO-03` (demandes seedées), `MIS-KC-DEMO` (rapport publié, Knowledge Centre).
- Sign-off : un `docId` inconnu (ex. `DOC-DEMO-01`) renvoie **404 neutre** (pas de fuite) ; obtenir un vrai `signOffId` en **assemblant** sur `MIS-DEMO-01` (étape 10 du happy path).

---

## Traçabilité (US concernées)

| Phase / écran | US | BC |
|---|---|---|
| Connexion simulée par profil + garde-fou | US-001, US-093 | — / BC-08 |
| Accueil role-aware | US-002 | — |
| Calendrier | US-010, US-013 | BC-01 |
| Enregistrer invitation / décision / réunions | **US-011, US-012**, US-023 | BC-01 |
| Créer mission / espace mission / logistique | **US-020, US-021**, US-022 | BC-02 |
| Créer demande / Request Centre / Draft Zone / Suivi | **US-030**, US-031, US-032, US-033, US-034, US-035, US-036 | BC-03 |
| Consolidation & assemblage / upload / source de vérité | **US-040, US-041**, US-042, US-043 | BC-04 |
| Sign-off & approbation | US-050, **US-051**, US-052, US-053 | BC-05 |
| Consultation SG mobile | US-060, US-061, US-062 | BC-02 |
| Clôture / rapport / publication / archivage | **US-070, US-071, US-072, US-073** | BC-06 |
| Knowledge Centre (parcours / réemploi) | US-081, US-082 | BC-06 |
| Recherche légère | US-080 | BC-07 |
| Notifications | US-005, US-037 | BC-09 |
| Journal d'audit | US-004 | BC-10 |
| Administration des accès | US-090, US-091, US-092, US-093 | BC-08 |

**Preuves L3 existantes** : `src/web/e2e/smoke.e2e.ts` (accueil, calendrier, espace mission
`MIS-DEMO-01`, suivi + relance, créer mission depuis `ENG-0003`, sign-off), `src/web/e2e/
production-signoff.e2e.ts` (assemblage `MIS-DEMO-01`). Ces smokes prouvent que les URL du happy path
se rendent réellement contre le host et effectuent un aller-retour `/api/v1/*`.

---

## Assumptions & risques

- **Assumption** : ordre déterministe des IDs d'engagement (`ENG-0001..3`) confirmé par
  `smoke.e2e.ts` (utilise `ENG-0003` comme engagement approuvé de démo).
- **Risque documenté** : pièges #2, #3, #4 sont des **lacunes de câblage/navigation** du front livré
  (pas de simples imprécisions doc). Le #3 (aucun point d'entrée UI vers la clôture) rend le
  post-mission follow-up **non atteignable sans URL directe** — inscrit au registre des risques et
  routé comme tâches à @ux / @developpeur.
