# Guide utilisateur — Plateforme eDataDoc

**Objet** : parcours complet par profil + démonstration d'un processus de bout en bout (invitation → consultation SG), avec pour chaque étape les **boutons à cliquer** et les **URL** correspondantes.
**Public** : bureau du Secrétaire Général, Directions contributrices, administration plateforme.
**Version** : préversion interne (MVP, **mode simulé** — pas d'authentification réelle).
**Validation** : parcours **testé en direct** sur le host applicatif (voir §4). Chaque étape ci-dessous a été rejouée contre l'API réelle.

---

## 0. Avant de commencer

### 0.1 Démarrer la plateforme

| Composant | Commande | URL |
|---|---|---|
| Back (API host) | `dotnet run --project src/Host/EDataDoc.Api` (variable `EDATADOC_ENVIRONMENT=NonProduction`) | `http://localhost:5000` (sonde `/health`) |
| Front (application) | `npm run dev` dans `src/web/` | **`http://localhost:5173`** |

> Le front est une **application à routeur par ancre (hash)**. Toutes les URL de ce guide s'écrivent donc `http://localhost:5173/#/<route>` — par ex. `http://localhost:5173/#/invitations`. Dans la suite, on note simplement **`/#/invitations`**.

### 0.2 Se connecter : le sélecteur de profil

Il n'y a **pas de mot de passe** au MVP. En haut de l'écran, un **sélecteur de profil** (`ProfileSwitcher`) permet de choisir l'un des 7 personas. Une **bannière « MODE SIMULÉ »** reste affichée en permanence pour rappeler que ce contexte est une démonstration.

- **Changer de profil** = ouvrir le sélecteur en haut → choisir P01…P07. Vous êtes ramené à l'**accueil** (`/#/`), qui s'adapte à votre rôle.
- L'identité et **toutes les décisions d'autorisation restent côté serveur**. La navigation n'affiche que les rubriques ouvertes à votre rôle (les autres sont **masquées**, pas grisées) ; un accès direct à une URL interdite est refusé côté API (403 neutre).

### 0.3 Les 7 profils en un coup d'œil

| Code | Profil affiché | Rôle | Rôle dans le cycle |
|---|---|---|---|
| **P01** | Secrétaire Général | Secretary General (mobile) | Consulte les dossiers finaux (lecture seule) |
| **P02** | Management SG | SG Management (sign-off) | Décide les engagements + approuve la version finale |
| **P03** | Advisor / DSG | Orchestrator (**pivot DataDoc**) | Produit la mission de bout en bout |
| **P04** | Contributeur Department | Department Contributor | Fournit les contributions demandées |
| **P05** | Support / Coordinateur | Office Coordinator | Enregistre les invitations, suit et relance |
| **P06** | Staff Mission / Protocol / RH / Finance | Specialised Logistics | Rattache la logistique (périmètre cloisonné) |
| **P07** | Administrateur eDataDoc | Platform Administrator | Gouverne les accès, le sign-off, l'audit |

### 0.4 Repères transverses (disponibles pour tous)

- **Accueil** `/#/` — cockpit *role-aware* : salutation, responsabilités du rôle, **CTA principal**, raccourcis, et **« Mes tâches »** (contenu filtré côté serveur).
- **Calendrier des missions** `/#/calendrier` — vue chapeau mission → réunions.
- **Recherche** `/#/recherche` — recherche légère in-app (aucune donnée ne sort).
- **Notifications** `/#/notifications` — cloche transverse.

---

## 1. Parcours complet, profil par profil

Pour chaque profil : sa **page d'accueil**, son **CTA principal**, et la **liste exhaustive des actions** avec écran, URL et boutons.

### 1.1 — P01 · Secrétaire Général (consultation mobile, lecture seule)

**Accueil** : à la connexion, P01 est **automatiquement redirigé** vers la consultation mobile `/#/m/missions`.
**CTA principal (accueil)** : « **Ouvrir la consultation mobile** » → `/#/m/missions`.

| Action | Écran / URL | Boutons |
|---|---|---|
| Consulter la liste de ses missions prêtes | `/#/m/missions` | ligne mission cliquable |
| Ouvrir un dossier final (version **faisant foi**) | `/#/m/missions` → clic sur la mission | aperçu en lecture seule ; badge « Source of truth » |
| Revenir à la liste | vue document | **← [titre du document]** |
| Consulter le calendrier | `/#/calendrier` | — |
| Rechercher | `/#/recherche` | — |

> P01 est **exclusivement en lecture**. Aucun bouton d'écriture n'est proposé. En cas de perte de réseau, une bannière « Hors ligne » indique que le dernier contenu chargé est affiché.

### 1.2 — P02 · Management SG (décideur + approbateur sign-off)

**CTA principal** : « **Décider un engagement** » → `/#/invitations`.
**Raccourcis accueil** : Mes approbations · Invitations & décisions · Calendrier.

| Action | Écran / URL | Boutons |
|---|---|---|
| Voir les invitations à décider | `/#/invitations` (filtre « À décider ») | ligne cliquable |
| **Approuver / refuser un engagement** | `/#/invitations/:id` | **Approuver l'engagement** · **Refuser l'engagement** (motif obligatoire pour un refus) |
| Enchaîner sur la mission après approbation | `/#/invitations/:id` | **Créer la mission** · **Ouvrir l'espace mission** (si déjà créée) |
| **Boîte « Mes approbations »** (sign-offs en attente) | `/#/mes-approbations` | ligne → ouvre le panneau |
| **Approuver la version finale (sign-off)** | `/#/missions/:id/documents/:signOffId/signoff` | **Approuver** · **Demander des changements** · **Rejeter** (avec aperçu structuré du contenu) |
| Décider une demande de créneau (Request Calendar, face décideur) | `/#/request-calendar` | décision |
| Consulter calendrier / notifications / recherche | `/#/calendrier` · `/#/notifications` · `/#/recherche` | — |

> P02 **ne crée pas** de mission ni de demande et **n'assemble pas** (ce sont des actions DataDoc). Le sign-off est la seule écriture « documentaire » de P02.

### 1.3 — P03 · Advisor / DSG (le pivot DataDoc, orchestrateur)

C'est le profil **central** : il produit la mission de bout en bout.
**CTA principal** : « **Créer une mission** » → `/#/missions/nouvelle`.
**Raccourcis accueil** : Calendrier · Invitations & décisions · Suivi des demandes.

| Action | Écran / URL | Boutons |
|---|---|---|
| **Créer une mission** depuis un engagement approuvé | `/#/missions/nouvelle` ou `/#/missions/nouvelle/:engagementId` | **Créer la mission** |
| Piloter l'espace mission (onglets Aperçu / Réunions / Demandes / Documents / Logistique / Décisions) | `/#/missions/:id` | voir ci-dessous |
| **Gérer les réunions** de la mission | `/#/missions/:id` onglet **Réunions** | **Ajouter une réunion** · **Modifier** · **Supprimer** |
| **Créer une demande d'inputs** | `/#/missions/:id/demandes/nouvelle` (ou `/#/demandes/nouvelle`) | **Envoyer la demande** · **Enregistrer comme brouillon** |
| Ouvrir le détail d'une soumission | `/#/missions/:id/demandes/:draftId` | **Retour à la mission** |
| **Valider une contribution** avant assemblage (US-039) | file de révision / détail de soumission | validation de la contribution |
| **Consolider & assembler** le document final | `/#/missions/:id/documents/assembler` | sélectionner/ordonner les contributions · **Assembler** · **Soumettre pour le sign-off** |
| **Suivi des demandes** (créer / relancer / renvoyer / annuler) | `/#/suivi-demandes` | **Créer une demande** · relancer/renvoyer/annuler in situ |
| **Clôture & archivage** | `/#/missions/:id/cloture` | Capturer les décisions · Enrichir · Archiver |
| **Knowledge Centre** (parcourir, réutiliser, publier au Wall) | `/#/knowledge-centre` | Réutiliser · Publier une annonce |
| Faire progresser le cycle de vie de la mission | `/#/missions/:id` (Aperçu) | **Démarrer la préparation** · **Marquer le package assemblé** · **Lancer le sign-off** · **Livrer au SG** · **Marquer exécutée** · **Saisir les décisions** · **Archiver** |

### 1.4 — P04 · Contributeur Department

**CTA principal** : « **Voir mes demandes** » → `/#/request-centre`.
**Raccourcis accueil** : Request Centre · Recherche.

| Action | Écran / URL | Boutons |
|---|---|---|
| Voir les demandes adressées à sa Direction | `/#/request-centre` | **Contribuer** (par demande) |
| **Rédiger et soumettre sa contribution** | `/#/request-centre/:draftId` (Draft Zone) | **Soumettre ma contribution** · **Enregistrer le brouillon** · **Déclarer « aucune contribution prévue »** |
| Joindre des fichiers / indiquer un lien source | Draft Zone | zone « Glissez-déposez… » · « Lien / chemin du fichier » |
| Suivre la prise en compte de sa contribution | Draft Zone (encart « Suivi de ma contribution ») | Soumis → Reçu → Intégré |
| Soumettre une demande de créneau (Request Calendar, face demandeur) | `/#/request-calendar` | soumettre |
| Rechercher | `/#/recherche` | — |

> P04 ne voit **que** les demandes de sa Direction (cloisonnement serveur). Une demande renvoyée pour révision réapparaît avec la bannière « ↩ Demande renvoyée pour révision » et le feedback du DataDoc.

### 1.5 — P05 · Support / Coordinateur

**CTA principal** : « **Enregistrer une invitation** » → `/#/invitations/nouvelle`.
**Raccourcis accueil** : Invitations & décisions · Suivi des demandes · Calendrier.

| Action | Écran / URL | Boutons |
|---|---|---|
| **Enregistrer une invitation reçue** | `/#/invitations/nouvelle` | **Enregistrer l'invitation** → puis **Aller à la décision d'engagement** |
| Gérer les réunions d'un engagement | `/#/invitations/:id` | **Ajouter** / **Modifier** une réunion |
| **Suivre et relancer** les demandes (relancer / renvoyer / annuler) | `/#/suivi-demandes` | actions in situ |
| Décider une demande de créneau (Request Calendar, face décideur) | `/#/request-calendar` | décision |
| Gérer les annuaires du Knowledge Centre | `/#/knowledge-centre` | gestion annuaires |
| Consulter le calendrier / les missions | `/#/calendrier` · `/#/missions/:id` | — |

> P05 partage le rôle « DataDoc » de pilotage des demandes (relance/renvoi/annulation) mais le **CTA « Créer une demande »** reste réservé à P03.

### 1.6 — P06 · Staff Mission / Protocol / RH / Finance (logistique cloisonnée)

**CTA principal** : « **Voir le calendrier** » → `/#/calendrier`.
**Raccourcis accueil** : Calendrier.

| Action | Écran / URL | Boutons |
|---|---|---|
| Repérer les missions de son domaine | `/#/calendrier` | ligne mission |
| Ouvrir une mission de son périmètre (cloisonné) | `/#/missions/:id` | onglets en lecture ; onglet **Logistique** |
| Rattacher ses éléments de logistique | `/#/missions/:id` onglet **Logistique** | rattacher |
| Soumettre une demande de créneau | `/#/request-calendar` | soumettre |
| Rechercher / notifications | `/#/recherche` · `/#/notifications` | — |

> P06 est **cloisonné par domaine** (Protocol / RH / Finance) : hors de son périmètre, rien n'est visible (pas d'« oracle d'existence »).

### 1.7 — P07 · Administrateur eDataDoc

**CTA principal** : « **Gérer les accès** » → `/#/administration`.
**Raccourcis accueil** : Administration des accès · Journal d'audit · Calendrier.

| Action | Écran / URL | Boutons |
|---|---|---|
| Gérer les **profils** et habilitations (US-090) | `/#/administration` | upsert profil |
| Configurer le **cloisonnement / ACL confidentialité** (US-091) | `/#/administration` | habiliter |
| Configurer la **profondeur de sign-off** (US-092) | `/#/administration` | configurer (ex. DSG→SGM, profondeur 2) |
| Vérifier le **garde-fou mode simulé** (US-093) | `/#/administration` | statut environnement |
| **Publier / dépublier** un mission report | `/#/missions/:id/cloture` | Publier / Dépublier |
| Consulter le **journal d'audit** | `/#/audit` | — |

---

## 2. Démonstration bout en bout — le scénario complet

Un seul fil : d'une **invitation reçue** jusqu'à la **consultation par le SG**. À chaque **changement de profil**, on **repart de l'accueil** (sélecteur en haut → profil), puis on suit les boutons.

> **Contexte de démonstration** : la préversion est livrée avec une mission de démo pré-provisionnée **`MIS-DEMO-01`** et trois invitations d'exemple (`ENG-0001`, `ENG-0002`, `ENG-0003`). Le **pipeline documentaire** (assemblage → sign-off) est **verrouillé sur `MIS-DEMO-01`** (liste blanche *fail-closed*, sécurité — voir §4). On pratique donc les étapes 1–4 (planification) sur une **invitation neuve**, et les étapes 5–10 (production documentaire) sur **`MIS-DEMO-01`**.

### Vue d'ensemble

```
P05  Enregistrer l'invitation ─────────────► engagement créé
P02  Approuver l'engagement ───────────────► « Engagé »
P03  Créer la mission ─────────────────────► espace mission provisionné
P03  Attribuer les réunions ───────────────► réunions rattachées
P03  Demander les documents (input request)► brouillons envoyés aux Directions
P04  Émettre le document (contribuer) ──────► contribution soumise
P03  Accepter le document (valider) ────────► contribution assemblable
P03  Assembler / consolider ───────────────► version finale figée
P03  Soumettre au sign-off ────────────────► en attente d'approbation
P02  Approuver le sign-off ────────────────► version faisant foi
P01  Visualiser (SG) ──────────────────────► lecture du dossier final
```

---

### Étape 1 — Créer l'invitation · **Profil P05 (Support)**

1. Sélecteur de profil en haut → **P05**. Vous arrivez sur l'**accueil** `/#/`.
2. Cliquez sur le CTA **« Enregistrer une invitation »** → `/#/invitations/nouvelle`.
3. Remplissez le formulaire : **Objet**, **Type de mission**, **Pays**, **Lieu**, **Début**, **Fin**, **Niveau de confidentialité**.
4. Cliquez **« Enregistrer l'invitation »**.
5. Sur l'écran de confirmation, cliquez **« Aller à la décision d'engagement »** → `/#/invitations/:id` (un identifiant d'engagement neuf est créé).

**Résultat** : l'invitation est enregistrée, statut de décision **« En attente »**.

---

### Étape 2 — Accepter l'engagement · **Profil P02 (Management SG)**

1. Sélecteur en haut → **P02** → retour à l'**accueil** `/#/`.
2. CTA **« Décider un engagement »** → `/#/invitations`.
3. Ouvrez l'invitation créée à l'étape 1 (ligne cliquable) → `/#/invitations/:id`.
4. Cliquez **« Approuver l'engagement »** (un motif est saisissable ; il est **obligatoire** pour un refus).

**Résultat** : décision **« Approuvé »**. Le bouton **« Créer la mission »** apparaît.

---

### Étape 3 — Transformer en mission · **Profil P03 (DSG / DataDoc)**

> Deux chemins possibles. Le plus direct : rester sur l'invitation approuvée. Sinon, repartez de l'accueil.

1. Sélecteur en haut → **P03** → accueil `/#/`.
2. Deux options :
   - depuis l'invitation approuvée `/#/invitations/:id`, cliquez **« Créer la mission »** → `/#/missions/nouvelle/:engagementId` ;
   - ou depuis l'accueil, CTA **« Créer une mission »** → `/#/missions/nouvelle`.
3. Vérifiez le récapitulatif (données héritées de l'invitation) puis cliquez **« Créer la mission »**.

**Résultat** : espace mission **provisionné** (`/#/missions/:id`), statut **« Provisioned »**, un mission report est créé.

---

### Étape 4 — Attribuer les réunions · **Profil P03**

1. Toujours en **P03**, ouvrez l'espace mission `/#/missions/:id`.
2. Onglet **« Réunions »**.
3. Cliquez **« Ajouter une réunion »**, saisissez **Intitulé / Début / Fin**, puis **« Ajouter »**.
4. Répétez pour chaque réunion ; **« Modifier »** / **« Supprimer »** pour ajuster.

**Résultat** : les réunions sont rattachées à la mission (visibles au calendrier et dans l'onglet Réunions).

> **Note (mise à jour)** : le pipeline documentaire fonctionne désormais sur **toute mission créée par l'app** (déverrouillage 2026-07-09, cf. §4). Vous pouvez donc poursuivre les étapes 5→10 **sur la mission que vous venez de créer à l'étape 3**. La mission de démo pré-provisionnée `MIS-DEMO-01` reste disponible comme jeu d'essai complet.

---

### Étape 5 — Demander les documents · **Profil P03**

1. En **P03**, ouvrez `/#/missions/MIS-DEMO-01`, onglet **« Demandes »** (ou CTA **« Créer une demande »**) → `/#/missions/MIS-DEMO-01/demandes/nouvelle`.
2. Renseignez : **Titre**, **Livrables**, **Sujet**, **Échéance**, **Niveau de confidentialité**, et cochez la/les **Directions destinataires** (ex. *Finance*).
3. Cliquez **« Envoyer la demande »**.

**Résultat** : la demande est envoyée ; un **brouillon (Draft)** est créé pour chaque Direction ciblée, et une notification plateforme est émise.

---

### Étape 6 — Émettre le document · **Profil P04 (Contributeur, Finance)**

1. Sélecteur en haut → **P04** → accueil `/#/`.
2. CTA **« Voir mes demandes »** → `/#/request-centre`.
3. Repérez la demande de l'étape 5, cliquez **« Contribuer »** → `/#/request-centre/:draftId` (Draft Zone).
4. Rédigez votre contribution (texte, sujets proposés, pièces jointes ou lien source).
5. Cliquez **« Soumettre ma contribution »** (ou « Déclarer *aucune contribution prévue* » si rien à fournir).

**Résultat** : contribution **soumise** ; l'encart de suivi passe **Soumis → Reçu**. Un accusé (référence de reçu) s'affiche.

---

### Étape 7 — Accepter le document · **Profil P03**

1. Sélecteur en haut → **P03** → accueil `/#/`.
2. Ouvrez `/#/missions/MIS-DEMO-01`, onglet **« Demandes »**, puis **« Ouvrir »** la soumission → `/#/missions/MIS-DEMO-01/demandes/:draftId`.
3. Relisez l'aperçu de la contribution, puis **validez-la** (porte de révision US-039 : une contribution non validée n'est **pas** assemblable).

**Résultat** : la contribution devient **« Validée »** et apparaît dans la liste des contributions **sélectionnables** pour l'assemblage.

---

### Étape 8 — Assembler / consolider · **Profil P03**

1. En **P03**, dans `/#/missions/MIS-DEMO-01`, onglet **« Documents »**, cliquez **« Assembler »** → `/#/missions/MIS-DEMO-01/documents/assembler`.
2. Choisissez le **type de document** (ex. *Briefing Note*) et le **regroupement** (ex. *Par Direction*).
3. **Sélectionnez et ordonnez** les contributions validées.
4. Cliquez **« Assembler »**.

**Résultat** : une **version finale figée** est produite (document + version), classée au niveau le plus restrictif des contributions (ex. *Confidentiel*), marquée version **faisant foi** de ce document.

---

### Étape 9 — Soumettre au sign-off · **Profil P03**, puis **P02**

1. Toujours en **P03**, sur l'écran d'assemblage, cliquez **« Soumettre pour le sign-off »** → `/#/missions/MIS-DEMO-01/documents/:signOffId/signoff`.
   **Résultat** : la version passe **« En attente d'approbation »** (badge *PendingApproval*) ; un sign-off réel est créé.
2. Sélecteur en haut → **P02** → accueil `/#/`.
3. Raccourci **« Mes approbations »** → `/#/mes-approbations` : la demande apparaît dans la boîte.
4. Ouvrez-la → le panneau de sign-off affiche l'**aperçu structuré** du contenu consolidé.
5. Cliquez **« Approuver »** (ou « Demander des changements » / « Rejeter », motif requis).

**Résultat** : le sign-off passe **« Approuvé »**, la décision est **tracée** (approbateur, horodatage, commentaire).

---

### Étape 10 — Visualiser pour le SG · **Profil P01 (Secrétaire Général)**

1. Sélecteur en haut → **P01**. Vous êtes **redirigé** vers la consultation mobile `/#/m/missions`.
2. Sélectionnez la mission → ouvrez le **dossier final** (version **faisant foi**), en lecture seule.

**Résultat** : le SG consulte le document approuvé, avec le badge « Source of truth », sans jamais quitter l'outil.

---

## 3. Récapitulatif « quel profil, quelle porte d'entrée »

| Étape | Profil | Depuis l'accueil, cliquez… | URL d'arrivée |
|---|---|---|---|
| 1 Créer l'invitation | P05 | Enregistrer une invitation | `/#/invitations/nouvelle` |
| 2 Accepter l'engagement | P02 | Décider un engagement → l'invitation | `/#/invitations/:id` |
| 3 Créer la mission | P03 | Créer une mission | `/#/missions/nouvelle` |
| 4 Attribuer les réunions | P03 | (mission) onglet Réunions | `/#/missions/:id` |
| 5 Demander les docs | P03 | (mission) Créer une demande | `/#/missions/:id/demandes/nouvelle` |
| 6 Émettre le doc | P04 | Voir mes demandes → Contribuer | `/#/request-centre/:draftId` |
| 7 Accepter le doc | P03 | (mission) Demandes → Ouvrir | `/#/missions/:id/demandes/:draftId` |
| 8 Assembler | P03 | (mission) Documents → Assembler | `/#/missions/:id/documents/assembler` |
| 9 Soumettre / approuver | P03 → P02 | Soumettre pour le sign-off → Mes approbations | `/#/mes-approbations` |
| 10 Visualiser (SG) | P01 | (redirigé) consultation mobile | `/#/m/missions` |

---

## 4. Validation — parcours testé en direct

Le parcours ci-dessus a été **exécuté en direct contre l'API réelle** (host `http://localhost:5000`, `NonProduction`), en résolvant l'identité par le cookie de profil simulé. Résultats observés :

### 4.1 Chaîne planification (invitation neuve → mission)

| # | Profil | Action | Appel | Résultat |
|---|---|---|---|---|
| 1 | P05 | Enregistrer l'invitation | `POST /api/v1/engagements` | **200** → `ENG-0004` |
| 2 | P02 | Approuver l'engagement | `POST /api/v1/engagements/ENG-0004/decision` | **200** → `Approved` |
| 3 | P03 | Créer la mission | `POST /api/v1/missions` | **200** → `MIS-0002` (`Provisioned`, report `REP-0002`) |
| 4 | P03 | Ajouter une réunion | `POST /api/v1/missions/MIS-0002/meetings` | **200** → `MMTG-0002` |

### 4.2 Chaîne documentaire (sur `MIS-DEMO-01`)

| # | Profil | Action | Appel | Résultat |
|---|---|---|---|---|
| 5 | P03 | Créer la demande d'inputs | `POST /api/v1/input-requests` | **200** → `REQ-0007` (brouillon `DRF-0010`) |
| 6 | P04 | Soumettre la contribution | `POST /api/v1/drafts/DRF-0010/contribution` | **200** → `CON-0003` |
| 7 | P03 | Valider la contribution | `POST /api/v1/drafts/DRF-0010/validate` | **200** → `ok` |
| 8 | P03 | Assembler | `POST /api/v1/final-documents/assemble` | **200** → `FDOC-0002`/`FVER-0002`, *faisant foi*, classé **Confidential** |
| 9 | P03 | Soumettre au sign-off | `POST /api/v1/final-documents/FDOC-0002/versions/FVER-0002/submit-sign-off` | **200** → `PendingApproval` |
| 10 | P02 | Boîte d'approbations | `GET /api/v1/signoffs/pending` | **200** → 1 en attente |
| 11 | P02 | Approuver | `POST /api/v1/signoffs/{id}/decisions` | **200** → `Approved` (décision tracée) |
| 12 | P01 | Consultation SG | `GET /api/v1/sg/missions` | **200** → dossier final consultable |

**Verdict** : **le workflow est complet et réellement câblé de bout en bout.** Chaque étape est atteignable depuis l'accueil du bon profil, renvoie l'état attendu, et les transitions d'état s'enchaînent correctement (engagement → mission → demande → contribution → validation → assemblage → sign-off → consultation).

### 4.3 Sécurité / cloisonnement — vérifiés

- **Fail-closed prouvé** : l'assemblage sur une mission **hors liste blanche** (la mission neuve `MIS-0002`) est **refusé (403 neutre)** — le pipeline documentaire n'accepte que les missions de démo autorisées. Sécurité correcte.
- **Élévation de confidentialité** : assembler une contribution *Confidentielle* produit un document *Confidentiel* (héritage du niveau le plus restrictif) — correct.
- **Cloisonnement des demandes** : `GET /request-centre` en P03 est refusé (403) — cette surface est réservée au contributeur P04. Correct (masquage + garde serveur).

### 4.4 Corrections apportées le 2026-07-09 (déverrouillage + câblage sign-off)

Les deux limites relevées à la première passe ont été **corrigées et re-vérifiées en direct**. Toutes les corrections sont **côté host (composition uniquement)**, sans logique métier ajoutée ; **la Production reste fail-closed** (DEC-0077) et la suite de tests reste **verte (0 échec, host 44/44)**.

1. **Nouvelles missions déverrouillées.** L'habilitation « sur la mission » (BC-04 assemblage/sign-off et BC-02 espace mission/clôture) autorise désormais, **en NonProduction**, toute mission **réellement provisionnée** par l'app — plus seulement `MIS-DEMO-01`. Une mission **inexistante/étrangère reste refusée (403/404 neutre)** : le cloisonnement est **préservé**. Preuve live : assemblage sur une mission fraîche `MIS-0001` → **200** (était 403) ; assemblage sur `MIS-DOES-NOT-EXIST-99` → **403**.
2. **L'approbation projette bien la signature documentaire (BC-05 → BC-04).** Le point d'entrée d'approbation (`POST /signoffs/{id}/decisions`) enchaîne maintenant, à l'approbation **finale** (`Approved`), le marquage « version signée » côté BC-04 (contrepartie `RecordSignOffApproval`). Résultat vérifié : après approbation, `current-versions` renvoie **`isSigned:true`, badge `SourceOfTruth`** (au lieu de `PendingApproval`).
3. **Livraison au SG câblée sur le chemin vif (BC-04 → BC-02).** L'assemblage matérialise désormais le **Mission Package** du workspace (auparavant fait uniquement par le seeder de démo), ce qui débloque le cycle de vie `PackageAssembled → … → Delivered → Executed`. **Bout-en-bout prouvé sur une mission neuve** : une mission `MIS-0001` créée dans l'app va jusqu'à **`Executed`** et apparaît dans la **consultation SG** (`/#/m/missions`) avec son document, ouvrable par P01.

> Détail des changements : `livrables/CHANGELOG-actions-agents.md` (entrée 2026-07-09). Fichiers touchés : `Program.cs` (sonde « mission provisionnée »), `CrossContextAdapters.cs` (habilitations BC-02/BC-04), `SignOffApiEndpoints.cs` (projection BC-05→BC-04), `DocumentsApiEndpoints.cs` (Mission Package à l'assemblage).

### 4.5 Ergonomie globale

L'accueil *role-aware* amène chaque profil directement à sa porte d'entrée (un CTA par rôle) ; les rubriques non autorisées sont **masquées** plutôt que grisées ; les écrans exposent des états Chargement/Vide/Erreur avec une sortie. Le parcours suit un fil unique et lisible — désormais réalisable **de bout en bout sur une seule mission** créée dans l'outil.

---

## 5. Aide-mémoire des URL (hash-router, base `http://localhost:5173`)

| Rubrique | URL |
|---|---|
| Accueil | `/#/` |
| Calendrier | `/#/calendrier` |
| Invitations & décisions | `/#/invitations` |
| Enregistrer une invitation | `/#/invitations/nouvelle` |
| Décision d'engagement & réunions | `/#/invitations/:id` |
| Créer une mission | `/#/missions/nouvelle` (ou `…/:engagementId`) |
| Espace mission | `/#/missions/:id` |
| Créer une demande d'inputs | `/#/missions/:id/demandes/nouvelle` |
| Détail d'une soumission | `/#/missions/:id/demandes/:draftId` |
| Consolidation & assemblage | `/#/missions/:id/documents/assembler` |
| Sign-off & approbation | `/#/missions/:id/documents/:signOffId/signoff` |
| Clôture & archivage | `/#/missions/:id/cloture` |
| Request Centre (contributeur) | `/#/request-centre` · Draft Zone `/#/request-centre/:draftId` |
| Request Calendar (Directions) | `/#/request-calendar` |
| Suivi des demandes | `/#/suivi-demandes` |
| Mes approbations (P02) | `/#/mes-approbations` |
| Consultation SG (mobile) | `/#/m/missions` |
| Knowledge Centre | `/#/knowledge-centre` |
| Recherche | `/#/recherche` |
| Notifications | `/#/notifications` |
| Journal d'audit (P07) | `/#/audit` |
| Administration des accès (P07) | `/#/administration` |
