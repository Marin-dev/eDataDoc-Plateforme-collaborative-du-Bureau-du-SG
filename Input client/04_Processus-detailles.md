# 04 — Processus détaillés

Chaque fiche suit le même canevas : **Objectif · Déclencheur · Acteurs (personas) · Modules/Systèmes · Étapes · Entrées → Sorties · Règles de visibilité · Points de douleur**.
Le contenu est intégralement issu du User Journey Map (post-its et captures), anonymisé.

---

# A. Processus métier — Cycle de vie d'une mission / événement

## PM-01 — Identification & cadrage de l'événement ①

- **Objectif :** identifier un événement et le cadrer (sujets, conseiller référent, participants, échéances pour les directions).
- **Déclencheur :** lettre d'invitation reçue ; suggestion issue d'une publication phare d'AMN_Partners ; ou événement identifié directement par le bureau du SG. *(Une réunion bilatérale avec des délégations peut aussi en être à l'origine — optionnel.)*
- **Acteurs :** **P03** (Briefing Advisors, désignés pour piloter l'événement), **P02**.
- **Modules :** Calendars (calendrier public des missions externes / calendrier interne du SG).
- **Étapes :**
  1. Désignation des conseillers référents (P03) pour piloter l'événement.
  2. Réunion préparatoire : identification des **sujets nécessaires**, du conseiller principal, des participants et des **échéances** pour les directions.
- **Entrées → Sorties :** invitation / signal d'événement → événement cadré, liste de sujets.
- **Objet « Event » (calendrier) :**
  - *Calendrier public des missions* (missions externes) — visible du staff.
  - *Calendrier interne du SG* (réunions internes) — visible d'un **groupe restreint** uniquement.
  - **Qui voit :** P02 (bureau du SG).

## PM-02 — Provisioning de l'événement & du workspace ②

- **Objectif :** créer l'objet événement et son espace de travail dédié.
- **Déclencheur :** événement cadré (PM-01).
- **Acteurs :** **P02** (avec **P07** pour le provisioning technique).
- **Modules :** Event « XXXXX » Workspace (Documents library, Request Management, Draft Zone).
- **Étapes :**
  1. Provisioning de l'**Event item** et de l'**Event Workspace**.
  2. Le bureau du SG démarre les **éléments logistiques** et crée les **points de réunion** (meeting items).
- **Détail de l'événement (Event Detail) :** dates de début/fin, pays, conseillers de briefing (points de contact), participants, **métadonnées**, lien vers le workspace. — **Qui voit :** staff (**P05**).
- **Workspace :** bibliothèque documentaire ; **classification** des documents (*Voyage & informations pratiques* / *Revue de presse & messages clés* + documents dédiés par réunion) ; **filtre** par catégorie de document. — **Qui voit :** **P02** uniquement.

## PM-03 — Émission des demandes d'inputs aux directions ③

- **Objectif :** solliciter les directions pour produire les contributions nécessaires.
- **Déclencheur :** sujets identifiés (PM-01/02).
- **Acteurs :** **P03** (compilent la liste des sujets et émettent les demandes) → **P04** (destinataires).
- **Modules :** Request Management → Request Centre (direction).
- **Étapes :**
  1. Sélection depuis une **liste pré-définie** : sujets, audience, livrables.
  2. Une direction peut comporter plusieurs **départements** ; un même discours peut nécessiter la **collaboration de plusieurs départements**.
  3. À l'enregistrement, **une tâche est créée pour chaque direction** ciblée.
  4. **Notification** : e-mail + entrée dans le **Request Centre** (tableau de bord) de la direction.
- **Entrées → Sorties :** liste de sujets → demandes tracées (une tâche/direction).
- **Types de demandes :** notes de briefing, préparation de discours, talking points, documents de contexte, etc.

## PM-04 — Traitement des demandes par les directions ④

- **Objectif :** prendre en charge les demandes reçues et proposer les sujets.
- **Déclencheur :** réception d'une demande (e-mail + dashboard).
- **Acteurs :** **P04**.
- **Modules :** Request Centre (tableau de bord du bureau du directeur).
- **Étapes :**
  1. Les directions retrouvent, **dans leur tableau de bord** (en plus de l'e-mail), la liste des sujets à traiter.
  2. Elles **proposent jusqu'à 5 sujets** (pour les notes de briefing / talking points).
- **Entrées → Sorties :** demandes → sujets proposés / prise en charge.

## PM-05 — Rédaction des contributions dans la Draft Zone ⑤

- **Objectif :** produire les contributions dans le gabarit fourni.
- **Acteurs :** **P04**.
- **Modules :** Draft Zone (accessible à **toutes** les directions).
- **Étapes :** les directions **complètent le gabarit** avec leurs contributions dans la Draft Zone.

## PM-06 — Soumission des contributions ⑥

- **Objectif :** transmettre officiellement les contributions au bureau du SG.
- **Acteurs :** **P04** → **P03/P02**.
- **Modules :** Draft Zone.
- **Étapes :**
  1. Les directions **soumettent** leurs documents au SG dans la Draft Zone.
  2. Le **Briefing Advisor / équipe Request Management (P03)** est **notifié** d'une soumission ; les documents des directions sont **ajoutés à une liste**.

## PM-07 — Revue, consolidation & génération des documents ⑦

- **Objectif :** revoir, arbitrer et consolider les contributions en documents exploitables.
- **Acteurs :** **P03** (revue/arbitrage), **P02** (consolidation).
- **Modules :** Documents library, Request Management (*All inputs* / *All documents*), *Generate Document*.
- **Étapes :**
  1. **P03** revoit les contributions soumises par les directions et **décide de les retenir ou non** selon leur pertinence pour la préparation de la réunion.
  2. **P02** collecte et **combine** les contributions, met à jour les documents, collecte les **biographies**, etc.
  3. **Génération de document** (*Generate Document*) : assemblage **par type** (notes de briefing, talking points, sujets clés, discours) — ex. cocher « notes de briefing » produit un document compilant toutes les notes de briefing **par direction** ; possibilité de **grouper par sujet clé / par réunion / par direction** ; CTA « **Generate Document** ».
  4. Chaque document consolidé atterrit dans la **bibliothèque documentaire** (« All documents ») avec un **statut « Final »** (processus de revue côté P02).
- **Règle de visibilité :** vues *All inputs* / *All documents* visibles de **P02** uniquement.
- **Points de douleur :**
  - La vue *All inputs* ne montre **que les contributions soumises** — ni les contributions **non soumises**, ni les **échéances** → *painpoint*.
  - Volume : **jusqu'à ~200 documents** par événement.
  - **Beaucoup de décisions humaines** à cette étape.

## PM-08 — Publication / déploiement Teams & iPad ⑧

- **Objectif :** mettre les documents finaux à disposition du SG, y compris en mobilité.
- **Acteurs :** **P02** (déploiement) → **P01** (consultation).
- **Modules :** Microsoft Teams (« Missions SG »), application iPad.
- **Étapes :**
  1. Les documents finaux sont **zippés et exportés** vers un **espace Teams dédié « Missions SG »**.
  2. **Publication vers l'iPad** du SG (actions : *Publish For iPad*, *Share With*, *Change WS Url*). *(L'iPad est une application distincte, mais la publication se fait depuis la plateforme.)*
  3. Le **SG (P01)** peut **consulter et affiner** les documents **à tout moment, partout**.

## PM-09 — Rapport de mission & KPIs ⑨

- **Objectif :** clôturer l'événement et capitaliser.
- **Déclencheur :** événement terminé.
- **Acteurs :** **P02**.
- **Étapes :** production d'un **rapport de mission** ; ajout du **rapport et des KPIs** aux documents de l'événement.

## PM-10 — Statistiques & reporting ⑩

- **Objectif :** mesurer l'activité et l'usage.
- **Acteurs :** **P02**.
- **Modules :** Power BI.
- **Étapes :** production de **statistiques** (≈ **2 fois par an – à confirmer**) à partir des **métadonnées** collectées par le système.

---

# B. Parcours d'accès utilisateurs

## PU-01 — Créer une nouvelle mission
- **Objectif :** créer un événement/mission et provisionner son espace de travail.
- **Acteurs :** **P02** / **P03** (+ **P07** pour le provisioning).
- **Enchaîne :** PM-01 → PM-02 (puis PM-03).
- **Notification associée :** e-mail type « *Welcome to brief workspace « Événement XXX »* » envoyé aux directions concernées.

## PU-02 — Créer une nouvelle réunion dans une mission existante
- **Objectif :** ajouter une réunion à une mission déjà créée (sans recréer l'espace).
- **Acteurs :** **P02**.
- **Modules :** Event Workspace (Planning Tool, meeting items, documents dédiés par réunion).

## PU-03 — Rechercher
- **Objectif :** retrouver des personnes, projets et documents.
- **Acteurs :** tous profils (P01–P07 selon droits).
- **Modules :** recherche globale du portail (« Find People, Projects, Documents… ») + **Knowledge Centre**.
- **Contenu du Knowledge Centre :** rapports de mission, courriers, guides, brochures, coopérations bilatérales, ressources politiques & programmes… + panneau **Key Corporate Documents** (tableau de coopération, rapports pays, revue des documents des conseillers…).

---

# C. Processus support / transverses

## PS-01 — Gestion des calendriers
- Tenue des calendriers du SG : **visites à l'étranger, réunions internes, réunions de haut niveau, agendas des adjoints**.
- **Visibilité :** calendrier public des missions externes → staff ; calendrier interne → groupe restreint ; administration → **P02**.

## PS-02 — Gestion des demandes (*Request Management*)
Quatre vues de pilotage :
- **All Meetings** — liste de toutes les réunions par jour.
- **All Requests** — toutes les demandes avec les directions contactées, le **type de document** demandé et les **métadonnées** (contexte, via clic sur le titre).
- **All inputs** *(visible P02)* — liste des contributions **soumises** par les directions (⚠ ni non-soumises ni échéances → painpoint) ; possibilité d'**assembler plusieurs contributions** en un document unique (rangé dans « All documents »).
- **All documents** *(visible P02)* — documents consolidés avec **statut « Final »** (revue côté P02).
- **Astuce d'usage** : sélectionner la ligne → onglet *Items* → *View item*.

## PS-03 — Génération de documents consolidés (*Generate Document*)
- Assemblage **par type de document** (notes de briefing, talking points, sujets clés, discours) et/ou **regroupement par sujet clé, par réunion ou par direction** ; CTA « **Generate Document** ». *(À confirmer : usage réel de l'option « regroupement ».)*

## PS-04 — Bibliothèque documentaire finale (*Final document library*)
- Contient : talking points, discours, agenda, documents de contexte, biographies, notes de briefing, **réservations hôtel**, sujets clés, **outil de planning**, revue de presse…
- **Beaucoup de décisions humaines** à ce stade.
- **Utilisateur cible (à confirmer) :** l'équipe en charge de la planification de la mission (**P06**).

## PS-05 — Notifications
- **E-mail** + entrée dans le **tableau de bord** (Request Centre) à chaque **demande** et chaque **soumission**.

## PS-06 — Gestion des accès & visibilité (*Who sees*)
- Règles par objet : calendrier public (staff) / interne (groupe restreint) ; *Event Detail* (staff / **P05**) ; Workspace, *All inputs*, *All documents* (**P02** uniquement).

## PS-07 — Publication iPad
- Application **iPad distincte** ; publication depuis la plateforme (*Publish For iPad*, *Share With*, *Change WS Url*).

## PS-08 — Réservations logistiques *(hors périmètre applicatif)*
- Réservations **hôtels / vols** réalisées dans un **système externe** distinct (les documents/justificatifs peuvent être rattachés à la bibliothèque finale).

---

## Synthèse des points de douleur identifiés

| # | Point de douleur | Processus |
|---|------------------|-----------|
| 1 | La vue des contributions ne montre ni les contributions **non soumises**, ni les **échéances**. | PM-07 / PS-02 |
| 2 | **Volume élevé** : jusqu'à ~200 documents par événement. | PM-07 |
| 3 | **Forte charge de décision humaine** à la consolidation. | PM-07 / PS-04 |
| 4 | **iPad** = application séparée (double environnement). | PM-08 / PS-07 |
| 5 | **Réservations** (hôtels/vols) dans un **système externe** non intégré. | PS-08 |
| 6 | Fréquence des **statistiques** encore **à confirmer**. | PM-10 |
