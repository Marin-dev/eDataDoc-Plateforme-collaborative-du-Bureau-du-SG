# 01 — Vue d'ensemble & architecture de l'application

## 1. À quoi sert l'application

L'application est le **bureau électronique du Secrétaire Général (SG) / du leadership** d'AMN_Partners.
Elle industrialise le **cycle de vie des missions et événements** du SG (visites, réunions, événements)
et la **production collaborative des documents de briefing** (notes de briefing, discours, talking points,
documents de contexte, biographies, etc.) entre le bureau du SG et les différentes directions.

C'est une plateforme **intranet collaborative** (type SharePoint) couplée à :
- **Microsoft Teams** (espace dédié « Missions SG » pour le déploiement final) ;
- une **application iPad** (consultation / publication des documents pour le SG en déplacement) ;
- **Power BI** (statistiques et reporting).

## 2. Navigation principale (portail)

Le portail expose les entrées suivantes :

- **SG Wall** — page d'accueil / mur du bureau du SG (profil du SG, discours récents, calendrier du SG, publications).
- **Knowledge Centre** — centre de connaissances (documents de référence : rapports de mission, courriers, guides, brochures, coopérations bilatérales, ressources politiques et programmes…).
- **Request Centre** — centre des demandes (tableau de bord des demandes d'inputs).
- **Initiatives** — initiatives.
- **Planning Tool** — outil de planification.
- **Recherche globale** : « Find People, Projects, Documents… ».

## 3. Architecture fonctionnelle (deux espaces + intégrations)

L'application s'organise autour de **deux espaces de collaboration** reliés par un flux de demandes/contributions,
puis d'un **déploiement** vers Teams / iPad et d'un **reporting** Power BI.

### Espace A — Bureau électronique du SG *(côté P02)*
*(les chiffres ①–⑩ renvoient au macro-flux en 10 étapes — voir `03_...`)*

- **Calendars ①** — calendriers : visites du SG à l'étranger, réunions internes du SG, réunions de haut niveau, agendas des adjoints. *(Visible : P02 ; le calendrier public des missions externes est aussi visible du staff.)*
- **Event « XXXXX » Workspace ②** — espace de travail créé **par événement**, contenant :
  - **Documents library ⑦⑧** — bibliothèque documentaire de l'événement.
  - **Request Management ③** — gestion des demandes d'inputs.
  - **Draft Zone ⑥** — zone de dépôt où les directions déposent leurs contributions (accessible à toutes les directions).

### Espace B — Site de collaboration « Direction XXX » *(côté P04)*

- **Project Centre** — centre de projet de la direction.
- **Knowledge Centre** — centre de connaissances de la direction.
- **Request Centre ④ (tableau de bord du bureau du directeur)** — les directions y retrouvent la liste des sujets/demandes à traiter (en complément de l'e-mail de notification).

### Intégrations / cibles de déploiement

- **Microsoft Teams ⑩** — les documents finaux sont zippés puis déployés dans un **espace Teams dédié « Missions SG »** ; le SG peut les consulter/affiner à tout moment, partout, y compris sur **iPad**.
- **Power BI ⑩** — production des **statistiques** d'usage et des KPIs.

## 4. Les 3 points d'entrée (parcours) de la carte

Le User Journey Map documente trois parcours d'accès à l'application :

1. **Créer une nouvelle mission** — création d'un événement/mission et provisioning de l'espace de travail.
2. **Créer une nouvelle réunion dans une mission existante** — ajout d'une réunion à une mission déjà créée.
3. **Rechercher** — recherche/navigation dans le portail et le Knowledge Centre pour retrouver des documents.

Le détail de chaque parcours et de chaque processus figure dans `03_...` et `04_...`.
