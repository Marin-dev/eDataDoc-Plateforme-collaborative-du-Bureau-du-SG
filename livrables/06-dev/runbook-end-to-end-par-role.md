# Runbook end-to-end par rôle — Mission Preparation → Execution → Post-Mission Follow-up

**Agent**: @developpeur
**Date**: 2026-07-06
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `src/web/src/app/AppShell.tsx` (navigation par hash, sélecteur de profil, items réservés P07)
- `src/web/src/app/routes.tsx` (22 patterns de route réels + résolution)
- `src/web/src/app/router.ts` (routage par hash `/#/…`)
- `src/web/src/app/ProfileContext.tsx` (7 personas P01..P07, prédicats de rôle)
- `src/web/src/app/screens.tsx` (câblage écran → composant → navigation)
- Composants d'écran réels sous `src/web/modules/**` (libellés de boutons exacts, préconditions rôle/état) : `planning/InvitationsList.tsx`, `planning/RegisterInvitation.tsx`, `planning/EngagementWorkspace.tsx`, `mission/CreateMissionWorkspace.tsx`, `mission/MissionWorkspace.tsx`, `requests/CreateInputRequest.tsx`, `requests/RequestCentre.tsx`, `requests/DraftZone.tsx`, `requests/RequestTrackingDashboard.tsx`, `documents/ConsolidationAssembly.tsx`, `documents/UploadFinalDocument.tsx`, `signoff/SignOffPanel.tsx`, `knowledge/MissionClosureWorkspace.tsx`, `knowledge/KnowledgeCentreBrowser.tsx`, `search/SearchKnowledgeCentre.tsx`, `audit/AuditTrail.tsx`
- Specs d'écran `/livrables/02-ui/ecrans/*.md`
- `livrables/06-dev/guides/parcours-bout-en-bout-par-role.md` (runbook frère T-040, mêmes preuves)
- `livrables/00-contexte/infrastructure-locale.md` (ports/commandes — source de vérité runtime)

**Status**: Draft (documentation opérationnelle G6)
**Révision 2026-07-06 (T-045)** : dead-ends **#1** (point d'entrée de clôture) et **#3** (calendrier
navigable) **levés** — correctifs front livrés (`MissionWorkspace.tsx`, `MissionsCalendar.tsx`,
`screens.tsx`) et prouvés par `src/web/e2e/smoke.e2e.ts`. §2/§3/§4 mis à jour ; R-G6-RUNBOOK-01/02
passés `resolved` ; résiduel de données de démo tracé (R-G6-RUNBOOK-04, T-046).

**Révision 2026-07-06 (T-046)** : résiduel de données de démo **levé** — `MIS-DEMO-01` est désormais
**provisionnée dans le workspace BC-02 et pilotée jusqu'à `Executed`** par l'amorce NonProduction
(`Program.cs`, backend/seed only, fail-closed en Production). Conséquence : `GET /api/v1/missions/MIS-DEMO-01`
→ **200 (Executed)**, et le CTA **« Clôturer / Archiver »** apparaît **directement sur `MIS-DEMO-01`** —
la démo se déroule désormais **sur UNE seule mission** (espace mission `MIS-DEMO-01` → CTA → `/cloture`),
sans mission `MIS-000X` jetable. **R-G6-RUNBOOK-04** passé `resolved` ; §3/§4 mis à jour ; preuve L3
`smoke.e2e.ts` **8/8** (le smoke de clôture cible désormais `MIS-DEMO-01`).

---

## Objet et règle de fidélité

Ce runbook permet à un testeur de **dérouler chaque process d'un engagement de bout en bout sans se
perdre**, en suivant, rôle par rôle et phase par phase, les écrans, les URL et les **boutons exacts**
réellement livrés dans le front (`src/web/`).

Règle appliquée : **rien n'est inventé**. Chaque URL existe dans `routes.tsx` ; chaque libellé de
bouton est le **texte exact** rendu par le composant (apostrophes typographiques `'` incluses). Là où
un parcours **n'est pas réalisable** dans l'UI actuelle (point d'entrée manquant, action réservée par
rôle/état), c'est signalé en **§4 (Blocages connus / dead-ends)** — jamais masqué par un chemin fictif.

> **Routage par hash** — toutes les URL sont préfixées `#`. Ce document les note sous la forme
> `/#/…` (ex. `http://localhost:5173/#/invitations`). L'accueil est `/#/`.

> **Note d'exactitude** : le commentaire d'en-tête de `routes.tsx` mentionne encore « 4 écrans
> placeholder » (invitation, créer-demande, clôture, administration). C'est **périmé** : les 22 routes
> câblent aujourd'hui un composant **réel**. Le seul écran « placeholder » restant est le fallback
> **« Page introuvable »** (route inexistante), qu'aucun parcours ci-dessous ne traverse.

---

## Prérequis runtime (démarrer la plateforme)

Source de vérité : `livrables/00-contexte/infrastructure-locale.md`.

| Composant | Commande | URL |
|---|---|---|
| Back (host .NET) | `dotnet run --project src/Host/EDataDoc.Api --urls http://localhost:5000` **avec `EDATADOC_ENVIRONMENT=NonProduction`** | `http://localhost:5000` (sonde `/health`) |
| Front (Vite) | `npm run dev` (dans `src/web/`) | `http://localhost:5173` (proxy `/api → :5000`) |

- **`EDATADOC_ENVIRONMENT=NonProduction` est obligatoire** : c'est la barrière A-SIM. Sans elle, la
  connexion simulée par profil **et les données de démonstration** (engagements, missions, demandes,
  contributions) ne sont **pas** amorcées → les écrans se rendent mais restent vides et certains
  appels `/api/v1/*` renvoient 404. C'est **la** cause fréquente de « je n'arrive pas à dérouler ».

---

## 1. Table des rôles couverts

Il n'y a **pas d'authentification réelle au MVP** (US-001) : on choisit un **profil simulé**. Une
bannière permanente **« ⚠ Mode simulé »** reste affichée en haut (US-093). Le profil oriente
uniquement l'**affichage** (masquage d'actions par rôle) ; **toutes les autorisations restent décidées
côté serveur** (cookie `x-sim-profile` renvoyé au back).

| Rôle métier (énoncé de la tâche) | Persona | Libellé UI (sélecteur) | Rôle canonique | Ce qu'il fait dans le cycle |
|---|---|---|---|---|
| **PO / Coordinateur de mission (pivot)** | **P03** | Advisor / DSG | Orchestrator (DataDoc pivot) | Crée la mission, crée/pilote les demandes d'inputs, assemble le document final, pilote le cycle de vie, enrichit / archive le rapport, réutilise la connaissance |
| **Coordinateur de mission (support)** | **P05** | Support Staff / Coordinateur | Office Coordinator | Enregistre l'invitation, gère les réunions, relance / renvoie / annule les demandes, capture les décisions |
| **Requester / Department (contributeur)** | **P04** | Contributeur Department | Department Contributor | Reçoit les demandes de sa Direction, rédige / soumet sa contribution ou déclare « aucune contribution prévue » |
| **Sign-off / Approbateur** | **P02** | Management SG | SG Management (sign-off) | **Décide** l'engagement (Approuver / Refuser), **approuve** le sign-off du document final |
| **Équipe mission (logistique cloisonnée)** | **P06** | Staff Mission / Protocol / RH / Finance | Specialised Logistics | Accès cloisonné par domaine (voyage, protocole, RH, Finance) aux contenus C3 de son domaine |
| **SG / consultation mobile** | **P01** | Secrétaire Général | Secretary General (mobile) | Consultation **mobile, lecture seule** des dossiers de mission prêts |
| **Admin des accès** | **P07** | Administrateur eDataDoc | Platform Administrator | Administration des accès, **publie** le rapport org-wide, lit le **journal d'audit** |

### ÉTAPE 0 de tout parcours — changer de rôle

1. En **haut à droite** de la barre supérieure (après la cloche de notifications), le **sélecteur de
   profil** (`ProfileSwitcher`) affiche le profil courant (ex. « Advisor / DSG »).
2. L'ouvrir et choisir le persona voulu (P01…P07).
3. Effet immédiat : l'interface se recharge sur le nouveau rôle (localStorage `edatadoc.simProfile` +
   cookie `x-sim-profile`). Les items de navigation réservés apparaissent/disparaissent — **Journal
   d'audit** et **Administration des accès** ne sont visibles que pour **P07** (masqués, pas grisés).

> **Redirection P01** : en passant en **P01 (Secrétaire Général)**, l'accueil `/#/` redirige
> automatiquement vers **`/#/m/missions`** (consultation mobile). C'est voulu (US-060).

### Vue d'ensemble — 3 phases, écrans, rôles acteurs

| Phase | Objectif | Écrans (URL) | Rôles acteurs |
|---|---|---|---|
| **1. Mission Preparation** | De l'invitation reçue à la collecte des inputs | `/#/invitations`, `/#/invitations/nouvelle`, `/#/invitations/:id`, `/#/missions/nouvelle/:engagementId`, `/#/missions/:id`, `/#/missions/:id/demandes/nouvelle`, `/#/request-centre`, `/#/request-centre/:id`, `/#/suivi-demandes` | P05, P02, P03, P04 |
| **2. Mission Execution** | Consolider, faire approuver, livrer, exécuter | `/#/missions/:id`, `/#/missions/:id/documents/assembler`, `/#/missions/:id/documents/:docId/signoff`, `/#/m/missions` | P03, P02, P01 |
| **3. Post-Mission Follow-up** | Capturer les décisions, publier, archiver, capitaliser | `/#/missions/:id/cloture`, `/#/knowledge-centre`, `/#/recherche`, `/#/audit` | P03/P05, P07, tous |
| Transverses | Repères permanents | `/#/`, `/#/notifications`, `/#/calendrier` | tous |

---

## 2. Parcours par phase et par rôle

Colonnes : **Étape** · **Écran (FR)** · **URL** · **Action / bouton exact** · **Résultat attendu /
état suivant** · **Pré-requis (rôle + état de la mission)**.

### PHASE 1 — Mission Preparation

#### Rôle P05 — Coordinateur / Support : enregistrer l'invitation

| Étape | Écran | URL | Action / bouton exact | Résultat / état suivant | Pré-requis |
|---|---|---|---|---|---|
| 1 | Invitations & décisions | `/#/invitations` | **« Enregistrer une invitation »** (en haut) | Ouvre l'écran d'enregistrement | Profil **P05** (bouton **masqué** pour les autres) |
| 2 | Enregistrer une invitation | `/#/invitations/nouvelle` | Renseigner **Objet**, **Pays**, **Lieu**, **Début**, **Fin** (+ Type, Confidentialité) → **« Enregistrer l'invitation »** | Écran « Invitation enregistrée » (statut **À décider**) + entrée d'audit | P05 ; bouton **désactivé** tant que Objet/Pays/Lieu/Début/Fin invalides (`Fin ≥ Début`) |
| 3 | Succès d'enregistrement | `/#/invitations/nouvelle` | **« Aller à la décision d'engagement »** | Ouvre l'engagement créé `/#/invitations/:id` | Une invitation vient d'être créée |

> Un non-P05 qui ouvre `/#/invitations/nouvelle` voit « Enregistrement réservé au profil Support » +
> **« Retour aux invitations »** (pas de cul-de-sac, pas de fuite d'existence).

#### Rôle P02 — Approbateur : décider l'engagement

| Étape | Écran | URL | Action / bouton exact | Résultat / état suivant | Pré-requis |
|---|---|---|---|---|---|
| 4 | Invitations & décisions | `/#/invitations` | Cliquer la ligne de l'invitation **« À décider »** | Ouvre `/#/invitations/:id` | Profil **P02** ; engagement **Pending** |
| 5 | Décision d'engagement & réunions | `/#/invitations/:id` | **« Approuver l'engagement »** *(ou* **« Refuser l'engagement »** *— motif obligatoire pour refuser)* | Badge « Mission engagée » ; le CTA **« Créer la mission »** apparaît | **P02** + engagement **Pending** ; sinon bloc « Décision réservée au décideur habilité » (aucun bouton) |

#### Rôle P03 — PO / DataDoc : créer la mission puis les demandes d'inputs

| Étape | Écran | URL | Action / bouton exact | Résultat / état suivant | Pré-requis |
|---|---|---|---|---|---|
| 6 | Décision d'engagement | `/#/invitations/:id` | **« Créer la mission »** | Ouvre le récap `/#/missions/nouvelle/:engagementId` (lecture) | Engagement **Approved** (`isApproved`) |
| 7 | Créer une mission | `/#/missions/nouvelle/:engagementId` | **« Créer la mission »** (barre d'action ; « Annuler » à côté) | `POST /api/v1/missions` → ouvre l'espace mission `/#/missions/:id` (**Provisioned**) | Profil **P03** + engagement **Approved** (sinon « Retour à la décision d'engagement ») |
| 8 | Espace mission | `/#/missions/:id` | **« Créer une demande »** (en-tête ou onglet **Demandes**) | Ouvre `/#/missions/:id/demandes/nouvelle` | **`canPilot` = P03/P05** (sinon **masqué**) |
| 9 | Créer une demande d'inputs | `/#/missions/:id/demandes/nouvelle` | Renseigner **Titre**, **Livrables**, **Sujet**, ≥1 **Direction destinataire**, **Échéance** (future) → **« Envoyer la demande »** | « Demande envoyée à N Direction(s) » (1 draft/Direction) → **« Voir le suivi des demandes »** ouvre `/#/suivi-demandes` | **P03/P05** ; bouton **désactivé** tant que les 5 champs requis invalides |

> Variante sans mission dans l'URL : `/#/demandes/nouvelle` (même écran), atteint depuis
> `/#/suivi-demandes` → **« Créer une demande »** (réservé **P03**).

#### Rôle P04 — Requester / Department : contribuer

| Étape | Écran | URL | Action / bouton exact | Résultat / état suivant | Pré-requis |
|---|---|---|---|---|---|
| 10 | Request Centre (Mes demandes) | `/#/request-centre` | **« Contribuer »** sur la carte de la demande | Ouvre la Draft Zone `/#/request-centre/:draftId` | Profil **P04** ; une demande est adressée à sa Direction |
| 11 | Espace de contribution (Draft Zone) | `/#/request-centre/:id` | Saisir **Votre contribution** → **« Soumettre ma contribution »** *(ou* **« Déclarer « aucune contribution prévue » »** → **« Confirmer »**) | « Contribution reçue » (Soumis → Reçu) ; devient sélectionnable à l'assemblage | **`canContribute` = P04** + demande **Pending/Overdue** ; contenu non vide pour soumettre |

#### Rôle P03/P05 — piloter le suivi des demandes

| Étape | Écran | URL | Action / bouton exact | Résultat / état suivant | Pré-requis |
|---|---|---|---|---|---|
| 12 | Suivi des demandes | `/#/suivi-demandes` | **« Relancer »** → **« Envoyer la relance »** | `POST /drafts/:id/remind` ; « Relance envoyée » | **`canManage` = P03/P05** + statut **Pending/Overdue** |
| 13 | Suivi des demandes | `/#/suivi-demandes` | **« Renvoyer en révision »** → **« Confirmer »** (Feedback **requis**) | La contribution repart en révision | `canManage` + statut **Submitted** |
| 14 | Suivi des demandes | `/#/suivi-demandes` | **« Annuler »** → **« Confirmer »** (Motif optionnel) | La demande est annulée | `canManage` + Pending/Submitted/Overdue |

> Filtres KPI (chips) : **« En attente · Pending »**, **« Reçues · Submitted »**, **« En retard ·
> Overdue »**, **« Sans input prévu »** ; **« Réinitialiser les filtres »**.

### PHASE 2 — Mission Execution

#### Rôle P03 — consolider & assembler le document final

| Étape | Écran | URL | Action / bouton exact | Résultat / état suivant | Pré-requis |
|---|---|---|---|---|---|
| 15 | Espace mission | `/#/missions/:id` | Onglet **Documents** → **« Assembler »** (état vide → **« Assembler le dossier »**) | Ouvre `/#/missions/:id/documents/assembler` | **`canPilot` = P03/P05** |
| 16 | Consolidation & assemblage | `/#/missions/:id/documents/assembler` | Cocher ≥1 contribution reçue (option **Type de document**, **Regroupement**) → **« Assembler / Generate Document »** | Reçu d'assemblage + badge **« Version faisant foi »** ; le bouton de soumission apparaît | ≥1 input reçu ; bouton **désactivé** si aucune case cochée |
| 17 | Consolidation & assemblage | `/#/missions/:id/documents/assembler` | **« Soumettre au sign-off / Submit for sign-off »** | `submitForSignOff` → ouvre `/#/missions/:id/documents/:docId/signoff` | Un document final vient d'être généré (`receipt`) |

> Alternative (même écran, sous-bloc **Importer un document final**) : choisir un fichier → **« Importer
> le document / Upload »** → **« Soumettre au sign-off / Submit for sign-off »** (US-042). Pour un
> fichier **C3**, la **Direction propriétaire** est obligatoire.

#### Rôle P02 — approuver le sign-off

| Étape | Écran | URL | Action / bouton exact | Résultat / état suivant | Pré-requis |
|---|---|---|---|---|---|
| 18 | Sign-off & approbation | `/#/missions/:id/documents/:docId/signoff` | **« Approuver »** *(ou* **« Renvoyer pour correction »** / **« Rejeter »** — motif **obligatoire** pour ces deux) | Décision enregistrée dans l'historique **append-only** ; version « Approuvé » | **`canDecideCurrentStep`** (approbateur habilité de l'étape, P02) ; sinon panneau de suivi en lecture seule |

> L'« Historique des décisions · Approval audit trail (append-only) » est en lecture seule : aucun
> bouton de modification/suppression (invariant).

#### Rôle P03 — piloter le cycle de vie de la mission

Dans `/#/missions/:id`, l'en-tête affiche **un** bouton d'étape suivante selon l'état courant (réservé
**`canPilot` = P03/P05`). Enchaînement des libellés exacts (source `MissionWorkspace.tsx`) :

`Démarrer la préparation` → `Marquer le package assemblé` → `Lancer le sign-off` → `Livrer au SG` →
`Marquer exécutée` → `Saisir les décisions` → `Archiver`.

| Étape | Écran | URL | Action / bouton exact | Résultat / état suivant | Pré-requis |
|---|---|---|---|---|---|
| 19 | Espace mission | `/#/missions/:id` | Cliquer le bouton d'étape courant (ex. **« Livrer au SG »**) | `POST /missions/:id/transition` ; l'état avance d'un cran | `canPilot` + un `nextStep` existe pour l'état |
| 19b | Espace mission | `/#/missions/:id` | **« Clôturer / Archiver »** (barre d'action, à côté du bouton d'étape) | Ouvre l'écran de clôture `/#/missions/:id/cloture` | **`canPilot` = P03/P05** **ET** état **Executed / OutcomesCaptured** (sinon **masqué**, pas grisé — R5) |

> ✅ Ces boutons **font avancer l'état** de la mission via l'API. Une fois la mission **Executed**
> (après **« Marquer exécutée »**), le CTA **« Clôturer / Archiver »** apparaît et **ouvre** l'écran de
> clôture `/#/…/cloture` (formulaire de décisions, publication, archivage documentaire). Le point
> d'entrée manquant (ex-dead-end #1) a été **câblé** (T-041 / T-045, R-G6-RUNBOOK-01 **levé**) et est
> **prouvé** par `smoke.e2e.ts` (« Le CTA « Clôturer / Archiver » apparaît … et ouvre /cloture »).

#### Rôle P01 — consulter le dossier livré (mobile, lecture seule)

| Étape | Écran | URL | Action / bouton exact | Résultat / état suivant | Pré-requis |
|---|---|---|---|---|---|
| 20 | Consultation SG (mobile) | `/#/m/missions` | Toucher une **carte mission** (aria « ouvrir le document faisant foi ») | Aperçu in-app du document (lecture seule) ; retour via « Retour à la liste » | Profil **P01** ; un package **Livré au SG** |

### PHASE 3 — Post-Mission Follow-up

> **✅ Accès à l'écran de clôture** : depuis l'espace mission, le CTA **« Clôturer / Archiver »**
> (visible pour un pilote P03/P05 quand la mission est **Executed / OutcomesCaptured**) ouvre
> `/#/missions/:id/cloture`. L'URL directe reste possible. (Ex-dead-end #1 **levé** — T-041/T-045.)

#### Rôle P03/P05 — capturer les décisions

| Étape | Écran | URL | Action / bouton exact | Résultat / état suivant | Pré-requis |
|---|---|---|---|---|---|
| 21 | Capture des décisions & archivage | `/#/missions/:id/cloture` | Remplir le formulaire → **« Ajouter une décision »** | La décision apparaît dans la liste | **`canCapture` = P03/P05** |

#### Rôle P03 — enrichir le rapport

| Étape | Écran | URL | Action / bouton exact | Résultat / état suivant | Pré-requis |
|---|---|---|---|---|---|
| 22 | Clôture & archivage | `/#/missions/:id/cloture` | **« Enrichir le rapport (P03) »** (ou **« Modifier les métadonnées (P03) »**) → **« Enregistrer le rapport »** | Le rapport passe à l'état **Enrichi** | **`canEnrich` = P03** + rapport **non publié** |

#### Rôle P07 — publier & archiver

| Étape | Écran | URL | Action / bouton exact | Résultat / état suivant | Pré-requis |
|---|---|---|---|---|---|
| 23 | Clôture & archivage | `/#/missions/:id/cloture` | **« Publier (org-wide) (P07) »** → **« Confirmer la publication »** | Rapport publié org-wide (visible Knowledge Centre) ; réversible via **« Dépublier »** | **`canPublish` = P07** + cycle **Enriched** (désactivé sinon) |
| 24 | Clôture & archivage | `/#/missions/:id/cloture` | **« Archiver la mission »** → **« Confirmer l'archivage »** | « Mission archivée » | **`canArchive` = P03/P07** + un rapport existe |

#### Rôles P03 / tous / P07 — capitaliser

| Étape | Écran | URL | Action / bouton exact | Résultat / état suivant | Pré-requis |
|---|---|---|---|---|---|
| 25 | Knowledge Centre | `/#/knowledge-centre` | **« Réutiliser »** sur une entrée → choisir une mission éditable → **« Réutiliser »** | Contenu réutilisé → **« Ouvrir la mission »** possible | **`canReuse` = P03** ; sinon « réservé à l'Advisor / DSG » |
| 26 | Recherche | `/#/recherche` | Saisir un terme → **« Rechercher »** → ouvrir un résultat | Ouvre `/#/missions/:id` (résultat Mission ou lié) | Résultats **filtrés côté serveur** par habilitation |
| 27 | Journal d'audit | `/#/audit` | Filtrer (**Type d'événement**, **Période**) ; lecture seule | Consultation du registre append-only | Item de nav **visible uniquement P07** ; serveur revalide |

---

## 3. Happy path continu de bout en bout

Objectif : prouver qu'un engagement va **de la création jusqu'à la clôture/archivage** sans cul-de-sac,
sur les **données de démonstration NonProduction**. IDs déterministes : **ENG-0001** (Pending, à
approuver), **ENG-0003** (déjà Approved + réunion), **MIS-DEMO-01** (mission de démo complète —
**la seule habilitée de bout en bout** pour l'assemblage / le sign-off / la clôture, via l'allow-list
NonProduction).

> **`MIS-DEMO-01` est pré-provisionnée dans le workspace BC-02 et pré-pilotée jusqu'à `Executed`**
> (amorce NonProduction, T-046). Elle est donc **prête pour la clôture dès l'ouverture** :
> `/#/missions/MIS-DEMO-01` rend un espace mission à l'état **Executed** avec le CTA **« Clôturer /
> Archiver »** visible pour un pilote (P03/P05). Les étapes d'assemblage/sign-off (7–9) restent
> jouables (BC-04/BC-05 sont indépendants du statut BC-02) ; le pilotage BC-02 « Livrer / Marquer
> exécutée » est **déjà fait** par l'amorce (la mission est déjà `Executed`).

| # | Rôle | URL | Geste (bouton exact) | Transition inter-rôle |
|---|---|---|---|---|
| 0 | — | `/#/` | Sélecteur de profil → **P05** | — |
| 1 | P05 | `/#/invitations` | **« Enregistrer une invitation »** | — |
| 2 | P05 | `/#/invitations/nouvelle` | Remplir → **« Enregistrer l'invitation »** → **« Aller à la décision d'engagement »** | **→ passer en P02** |
| 3 | P02 | `/#/invitations/ENG-0001` | **« Approuver l'engagement »** | **→ passer en P03** |
| 4 | P03 | `/#/invitations/ENG-0001` | **« Créer la mission »** | — |
| 5 | P03 | `/#/missions/nouvelle/ENG-0001` | **« Créer la mission »** → redirige vers `/#/missions/{MIS-000X}` | **↳ bascule vers `MIS-DEMO-01` pour la suite documentaire (voir §4 #2)** |
| 6 | P04 | `/#/request-centre` | **→ passer en P04**, **« Contribuer »** sur la demande de `MIS-DEMO-01`, saisir → **« Soumettre ma contribution »** | **→ passer en P03** |
| 7 | P03 | `/#/missions/MIS-DEMO-01` | Onglet **Documents** → **« Assembler »** | — |
| 8 | P03 | `/#/missions/MIS-DEMO-01/documents/assembler` | Cocher la contribution Finance → **« Assembler / Generate Document »** → **« Soumettre au sign-off / Submit for sign-off »** | **→ passer en P02** |
| 9 | P02 | `/#/missions/MIS-DEMO-01/documents/{docId}/signoff` | **« Approuver »** | **→ passer en P03** |
| 10 | P03 | `/#/missions/MIS-DEMO-01` | Cycle BC-02 **déjà `Executed`** (pré-piloté par l'amorce T-046) — l'espace mission affiche l'état **Executed** et le CTA **« Clôturer / Archiver »** | **→ passer en P01** |
| 11 | P01 | `/#/m/missions` | Toucher la carte mission (consultation lecture seule) | **→ passer en P03** |
| 12 | P03 | `/#/missions/MIS-DEMO-01` → `/#/missions/MIS-DEMO-01/cloture` | Mission **Executed** → **« Clôturer / Archiver »** → **« Ajouter une décision »**, puis **« Enrichir le rapport (P03) »** → **« Enregistrer le rapport »** | **→ passer en P07** |
| 13 | P07 | `/#/missions/MIS-DEMO-01/cloture` | **« Publier (org-wide) (P07) »** → **« Confirmer la publication »** | — |
| 14 | P03/P07 | `/#/missions/MIS-DEMO-01/cloture` | **« Archiver la mission »** → **« Confirmer l'archivage »** ⇒ « Mission archivée » | — |
| 15 | P03 | `/#/knowledge-centre` | Le rapport publié apparaît ; **« Réutiliser »** capitalise sur une nouvelle mission | — |

À l'issue de l'étape 14, l'engagement a parcouru **Preparation → Execution → Post-Mission Follow-up**
sans cul-de-sac. La seule **discontinuité** restante est : (a) les **basculements de profil** —
attendus, c'est un workflow multi-acteurs. L'accès à la clôture se fait désormais **par le CTA
« Clôturer / Archiver »** (ex-dead-end #1 **levé**), les lignes du calendrier sont **navigables**
vers l'espace mission (ex-dead-end #3 **levé**), et la mission `MIS-DEMO-01` est **provisionnée dans
le workspace BC-02 jusqu'à `Executed`** : la clôture se déroule donc **sur cette même mission** (ex-
dead-end #2 / données de démo **levé**, R-G6-RUNBOOK-04). Il n'y a **plus** de saut vers une mission
`MIS-000X` jetable pour prouver la clôture.

> **Note de fidélité (données de démo NonProduction)** : la mission `MIS-DEMO-01` est désormais à la
> fois **provisionnée dans le workspace BC-02** (`GET /api/v1/missions/MIS-DEMO-01` → **200**, état
> **`Executed`**) **et** habilitée pour l'**assemblage / sign-off / clôture** (BC-04/BC-06). Le CTA
> « Clôturer / Archiver » apparaît donc **directement sur `MIS-DEMO-01`** (pilote P03/P05). L'amorce
> est **backend/seed only**, construite par le domaine testé (`MissionWorkspace.Provision`) et pilotée
> par le service testé (`MissionWorkspaceService.Transition`), **bornée NonProduction** (fail-closed en
> Production — aucun seed hors NonProduction, prod bloquée DEC-0077). Une mission `MIS-000X` créée en
> séance reste hors allow-list documentaire/clôture (comportement de démo attendu — **dead-end #2 /
> R-G6-RUNBOOK-03**, distinct).

**Preuves L3** : `src/web/e2e/smoke.e2e.ts` (accueil, calendrier **cliquable → espace mission**, espace
mission `MIS-DEMO-01` **à l'état Executed**, suivi + relance, créer mission depuis `ENG-0003`, sign-off,
**CTA de clôture sur `MIS-DEMO-01` Executed → `/cloture`**) et `src/web/e2e/production-signoff.e2e.ts`
(assemblage `MIS-DEMO-01`) rendent réellement ces URL contre le host avec aller-retour `/api/v1/*`. Les
correctifs sont verrouillés par les smokes **« Une ligne du calendrier … ouvre l'espace mission »**
(R-G6-RUNBOOK-02) et **« Le CTA « Clôturer / Archiver » apparaît sur MIS-DEMO-01 (Executed) et ouvre
/cloture »** (R-G6-RUNBOOK-01/04) — exécutés **verts** (8/8 dans `smoke.e2e.ts`, host live).

---

## 4. Blocages connus / dead-ends

Points où le parcours **n'est PAS réalisable dans l'UI actuelle** (à distinguer des actions masquées
par cloisonnement, qui sont un comportement voulu — voir §5). Chacun est inscrit au registre des
risques et routé comme tâche.

### Dead-end #1 — L'écran de clôture n'a aucun point d'entrée dans l'UI — ✅ **LEVÉ (2026-07-06)**
- **Écran concerné** : Capture des décisions & archivage — `/#/missions/:id/cloture`
  (`modules/knowledge/MissionClosureWorkspace.tsx`, câblé dans `screens.tsx → ClosureScreen`).
- **Correctif livré (T-041 / T-045)** : `MissionWorkspace.tsx` expose désormais une prop
  `onOpenClosure` et rend un CTA **« Clôturer / Archiver »** dans la barre d'action, **visible
  uniquement** quand la mission est `Executed`/`OutcomesCaptured` **ET** `canPilot` (P03/P05) — masqué
  sinon (R5, pas grisé). `screens.tsx → MissionScreen` le branche sur
  `navigate(`/missions/${id}/cloture`)`. Le contenu de la clôture (US-070..073) était déjà réel et
  câblé : **seul son point d'entrée a été ajouté**.
- **Preuve L3/UI exécutée** : `smoke.e2e.ts` — « Le CTA « Clôturer / Archiver » apparaît sur
  `MIS-DEMO-01` (Executed) et ouvre /cloture » : navigue vers `/#/missions/MIS-DEMO-01` (workspace
  **Executed** pré-amorcé, `GET … → 200`), vérifie l'**apparition** du CTA et la **navigation** vers
  `/#/missions/MIS-DEMO-01/cloture` (écran réellement rendu). **Vert** contre le host local (8/8).
- **Risque / tâches** : **R-G6-RUNBOOK-01** → **`resolved`** ; **T-041** (@developpeur) **done**.

### Dead-end #2b — `MIS-DEMO-01` habilitée clôture BC-06 mais absente du workspace BC-02 — ✅ **LEVÉ (2026-07-06)**
- **Constat initial** : `MIS-DEMO-01` était habilitée pour l'assemblage / sign-off / clôture (BC-04/
  BC-06) mais **absente du workspace BC-02** (`GET /api/v1/missions/MIS-DEMO-01` → 404). Le CTA
  « Clôturer / Archiver » (qui exige un workspace BC-02 à l'état `Executed`) ne pouvait donc être prouvé
  **que** sur une mission `MIS-000X` jetable — la démo ne se déroulait pas sur **une seule** mission.
- **Correctif livré (T-046, backend/seed only)** : `Program.cs` provisionne en NonProduction le
  workspace BC-02 de `MIS-DEMO-01` (via `MissionWorkspace.Provision`, domaine testé) et le **pilote
  jusqu'à `Executed`** (via `MissionWorkspaceService.Transition`, service testé — transitions légales +
  journalisation R-MIS-05), acteur P03. **Bornée NonProduction** (fail-closed en Production : aucun
  seed hors NonProduction, prod bloquée DEC-0077). Idempotent. Aucune écriture métier détournée : même
  patron d'amorce que l'index de recherche BC-07.
- **Preuve L3/UI exécutée** : `smoke.e2e.ts` (cf. dead-end #1) — `GET /api/v1/missions/MIS-DEMO-01`
  → **200 (Executed)**, CTA visible **sur `MIS-DEMO-01`**, navigation vers `/#/missions/MIS-DEMO-01/cloture`.
  **8/8 verts**, host live. Cloisonnement préservé (mission non amorcée → **404 neutre**, vérifié).
- **Risque / tâches** : **R-G6-RUNBOOK-04** → **`resolved`** ; **T-046** (@developpeur) **done**.

### Dead-end #2 — Une mission fraîchement créée n'est pas dérulable de bout en bout *(bloquant fonctionnel démo)*
- **Écrans concernés** : `/#/missions/:id/documents/assembler`, `/#/missions/:id/documents/:docId/signoff`,
  `/#/missions/:id/cloture`.
- **Constat vérifié** : l'allow-list NonProduction (`Program.cs` : `authorizedDocumentMissions`,
  `authorizedMissions`, `editableReuseMissions`) n'habilite que **`MIS-DEMO-01`** pour l'assemblage /
  sign-off / clôture (+ `MIS-KC-DEMO` pour le Knowledge Centre). Une mission créée via **« Créer la
  mission »** reçoit un ID `MIS-000X` hors allow-list : l'espace s'ouvre et se pilote, mais
  **assembler / signer / clôturer** échoue (404/403).
- **Action manquante** : soit élargir l'allow-list de démo, soit documenter le saut vers `MIS-DEMO-01`
  (fait ici). **Non bloquant en production** (barrière propre au mode démo).
- **Risque** : **R-G6-RUNBOOK-03**.

### Dead-end #3 — Le calendrier n'ouvre pas les missions — ✅ **LEVÉ (2026-07-06)**
- **Écran concerné** : Calendrier des missions — `/#/calendrier` (`modules/planning/MissionsCalendar.tsx`).
- **Correctif livré (T-042 / T-045)** : chaque **ligne de mission** (vues **Liste**, **Semaine**,
  **Mois**) applique le patron **« ligne = lien »** de `InvitationsList` : `role="link"`, `tabIndex=0`,
  `aria-label` explicite (« Ouvrir l'espace mission : … »), ouverture **clavier** (Entrée/Espace) et
  **souris**, focus visible (`:focus-visible` global) — conforme **R3**. `screens.tsx → CalendarScreen`
  branche `onOpenMission` sur `navigate(`/missions/${engagementId}`)`. Rétro-compatible : sans
  `onOpenMission`, les lignes restent en lecture seule.
- **Preuve L3/UI exécutée** : `smoke.e2e.ts` — « Une ligne du calendrier … ouvre l'espace mission » :
  clique la première ligne-lien et vérifie la navigation vers `/#/missions/:id` + rendu de l'écran.
  Test unitaire SSR associé (`MissionsCalendar.test.tsx`) : présence de `role="link"` + `aria-label`.
- **Note de portée** : la ligne route par **référence d'engagement** ; si l'engagement n'a **pas** de
  mission provisionnée (cas des données de démo), l'espace mission rend un **état neutre géré**
  (« Mission indisponible », avec sortie « Retour au calendrier ») — **jamais un cul-de-sac** (R2).
  Exposer le `missionId` réel dans l'item de calendrier (lien direct vers la mission provisionnée)
  est une amélioration **back** de suivi (T-046).
- **Risque / tâche** : **R-G6-RUNBOOK-02** → **`resolved`** ; **T-042** (part calendrier) **done**.

> Le **dead-end #2** subsiste (données de démo) ; les dead-ends **#1** et **#3** sont **levés** et
> **prouvés** par `smoke.e2e.ts`. Les entrées du registre (`_governance/risks/`, `_governance/tasks/`)
> sont mises à jour en conséquence (R-G6-RUNBOOK-01/02 `resolved`, T-041/T-042/T-045 `done`,
> R-G6-RUNBOOK-04 + T-046 ouverts pour le résiduel back).

---

## 5. Actions masquées par rôle/état (comportement voulu — R5, **pas** un dead-end)

Conformément à la règle R5 (masquer, pas griser), une action **absente** signifie **rôle ou état
inadéquat**, pas une panne :

- **« Enregistrer une invitation »** : **P05** seulement.
- **« Approuver / Refuser l'engagement »** : **P02** + engagement **Pending**.
- **« Créer la mission »** : seulement quand l'engagement est **Approved**.
- **« Créer une demande » / « Assembler » / boutons d'étape** : **P03/P05** (`canPilot`).
- **« Publier (org-wide) »** : **P07** + rapport **Enriched**.
- **Journal d'audit** & **Administration des accès** (nav) : **P07** seulement.
- **Sign-off** : boutons de décision réservés à l'**approbateur habilité de l'étape** (P02) ; les
  autres voient un panneau de suivi en lecture seule.
- **Boutons de soumission désactivés** tant que le formulaire est incomplet (gardes de validation, pas
  des blocages) : invitation (`Fin ≥ Début`), demande (Échéance future), assemblage (≥1 case cochée),
  sign-off (document généré), motifs obligatoires pour renvoi/rejet.

---

## Traçabilité (US concernées)

| Phase / écran | US | BC |
|---|---|---|
| Connexion simulée par profil + garde-fou | US-001, US-093 | — / BC-08 |
| Accueil role-aware | US-002 | — |
| Calendrier | US-010, US-013 | BC-01 |
| Enregistrer invitation / décision / réunions | **US-011, US-012**, US-023 | BC-01 |
| Créer mission / espace mission / logistique | **US-020, US-021**, US-022 | BC-02 |
| Créer demande / Request Centre / Draft Zone / Suivi | **US-030**, US-031..036 | BC-03 |
| Consolidation & assemblage / upload / source de vérité | **US-040, US-041**, US-042, US-043 | BC-04 |
| Sign-off & approbation | US-050, **US-051**, US-052, US-053 | BC-05 |
| Consultation SG mobile | US-060, US-061, US-062 | BC-02 |
| Clôture / rapport / publication / archivage | **US-070, US-071, US-072, US-073** | BC-06 |
| Knowledge Centre (parcours / réemploi) | US-081, US-082 | BC-06 |
| Recherche légère | US-080 | BC-07 |
| Notifications | US-005, US-037 | BC-09 |
| Journal d'audit | US-004 | BC-10 |
| Administration des accès | US-090..093 | BC-08 |

Livrables liés : `livrables/06-dev/guides/parcours-bout-en-bout-par-role.md` (runbook frère T-040),
specs d'écran `livrables/02-ui/ecrans/*.md`, `livrables/00-contexte/infrastructure-locale.md`.

---

## Hypothèses & risques

- **Hypothèse** : ordre déterministe des IDs d'engagement (`ENG-0001..3`), confirmé par
  `smoke.e2e.ts` (utilise `ENG-0003` comme engagement approuvé de démo).
- **Hypothèse** : l'`EDATADOC_ENVIRONMENT=NonProduction` est actif — sinon écrans vides / 404
  (Prérequis runtime).
- **Risques** : dead-ends **#1 (R-G6-RUNBOOK-01)** et **#3 (R-G6-RUNBOOK-02)** — **levés** (2026-07-06,
  T-045) : CTA de clôture câblé + calendrier navigable, prouvés par `smoke.e2e.ts`. Subsiste **#2
  (R-G6-RUNBOOK-03)** — mission fraîchement créée non dérulable de bout en bout (allow-list de démo) —
  et le résiduel d'intégration des **données de démo** **R-G6-RUNBOOK-04** (`MIS-DEMO-01` habilitée
  clôture BC-06 mais absente du workspace BC-02 → 404). Ces deux points sont des lacunes de **données
  de démo NonProduction**, pas des couches produit absentes (les écrans sont réels et câblés).

---

## check_sortie

```yaml
check_sortie:
  agent: "@developpeur"
  journal_a_jour: "O"
  changelog_impacte: "O"
  traceabilite_impactee: "O"
  fichiers_modifies:
    - src/web/modules/mission/MissionWorkspace.tsx
    - src/web/modules/planning/MissionsCalendar.tsx
    - src/web/modules/planning/MissionsCalendar.test.tsx
    - src/web/src/app/screens.tsx
    - src/web/e2e/smoke.e2e.ts
    - livrables/06-dev/runbook-end-to-end-par-role.md
    - livrables/00-contexte/journaux/journal-developpeur.md
    - livrables/CHANGELOG-actions-agents.md
    - livrables/_governance/agent-io/risks-cabler-le-point-d-entree-de-clot-mr929b1p.json
    - livrables/_governance/agent-io/tasks-cabler-le-point-d-entree-de-clot-mr929b1p.json
    - livrables/_governance/agent-io/pending-input-cabler-le-point-d-entree-de-clot-mr929b1p.json
```
