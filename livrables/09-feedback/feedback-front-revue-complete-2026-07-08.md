# Feedback : Revue complète du front eDataDoc

**Agent**: @end-user (reviewer front, nommé par l'humain)
**Date**: 2026-07-08
**Projet**: eDataDoc — plateforme de collaboration
**Méthode**: revue STATIQUE du code React (`src/web`), 3 passes non chevauchantes (cœur DataDoc P03/P05 · décision & consommation P02/P01/P04 · transverse & shell + P07), consolidées et **re-vérifiées** dans le code par le reviewer (chaque bloquant est confirmé fichier+ligne, pas inféré).
**Statut**: Draft — retour d'usage, ne modifie pas le périmètre (routage vers @po/@ux/@developpeur/@architecte-metier/@qa).
**Portée**: Temps 1 (parcours front). Temps 2 (couverture des inputs d'intake non retenus / oubliés) = à suivre, séparé.

---

## Synthèse

Le front est d'une **maturité élevée** : couverture d'états (Chargement/Vide/Erreur/Permission) quasi systématique, moindre privilège UI discipliné (actions **masquées** et non grisées selon rôle+état, R5), bilingue régulier (FR affiché + EN canonique en `title`/`aria`, R4), anti-perte de saisie, accueils réellement différenciés par rôle. Il y a **très peu de vrais culs-de-sac**.

Les retours portent donc surtout sur : **1 vrai cul-de-sac de navigation** (fil d'Ariane « accueil » cassé), des **feedbacks après action manquants** (création de demande, décision de sign-off), la **clarté/conséquence des actions irréversibles**, et une **dette de cohérence transverse** (breadcrumb, recherche, composants non mutualisés).

| Sévérité | Nombre |
|---|---|
| Bloquant (vérifié) | 1 |
| Important | 9 |
| Mineur / vocabulaire / a11y | ~13 |

---

## Bloquants

### BQ1 — Fil d'Ariane « accueil » cassé → page « introuvable » (vrai cul-de-sac). *[vérifié]*
La route racine est `/` ; **aucune route `/accueil` n'existe** (`src/app/routes.tsx:38`, `resolveRoute` renvoie « Page introuvable » `:112-121`). Or plusieurs écrans pointent leur premier niveau de fil d'Ariane vers `#/accueil` :
- `modules/notifications/NotificationCenter.tsx:94` (« Mon espace »)
- `modules/admin/AdministrationWorkspace.tsx:135` (« Gouvernance »)
- `modules/planning/InvitationsList.tsx:140` + `:174` (`window.location.hash='#/accueil'`)
- `modules/planning/MissionsCalendar.tsx:135` (« Accueil »)

**Effet** : depuis Notifications, Administration, Invitations ou Calendrier, cliquer « revenir à l'accueil » atterrit sur une **page d'erreur** — exactement le cul-de-sac que le projet prétend éliminer (R2). Reproductible, contredit une promesse produit.
**Correctif** : remplacer `#/accueil` par `#/` partout (fix trivial) **et** introduire un composant `Breadcrumb` partagé (cf. IM-Transverse). → **@developpeur** (immédiat) + **@ux** (patron).

---

## Améliorations importantes

### IM1 — La recherche globale de la topbar perd le terme saisi. *[vérifié]*
`AppShell.tsx:112-116` : `onSearch` fait `navigate('/recherche')` **sans transmettre `q`** (l'input a pourtant `name="q"`). `SearchKnowledgeCentre` démarre `term=''`. → l'utilisateur tape sa recherche en haut, valide, arrive sur un écran **vide** et doit tout retaper. Friction sur l'action la plus transverse. → @developpeur + @ux.

### IM2 — L'accusé « Demande envoyée à N Directions » n'est jamais montré. *[vérifié]*
`CreateInputRequest.tsx` : sur succès, `setState('success')` **puis** `onCreated?.()` — or `screens.tsx:229` câble `onCreated={() => navigate('/suivi-demandes')}` : la navigation part immédiatement, l'écran de succès (« envoyée à {N} Direction(s) », un draft par Direction + notification) est **du code mort**. La destination `/suivi-demandes` n'affiche aucun accusé de création. → geste engageant sans réassurance (RUX1/RUX2). → @ux + @developpeur ; test de non-régression → @qa.

### IM3 — Décision de sign-off (P02) : irréversible, sans conséquence explicite, sans confirmation, sans accusé.
`SignOffPanel.tsx` `DecisionBlock` (l.368-391) : `Approuver / Demander des changements / Rejeter` s'exécutent immédiatement. (a) aucune phrase ne dit ce qu'« Approuver » déclenche (fige la version faisant foi / avance l'étape) ; (b) pas d'étape de confirmation sur une action lourde — **incohérent** avec P04 dont « Déclarer aucune contribution » a un Confirmer/Annuler (`DraftZone.tsx:578-588`) ; (c) pas de bandeau « Décision enregistrée » (P04 a un accusé net, pas P02). → @ux + @developpeur.

### IM4 — Vue mobile SG (hors AppShell) : a11y cassée + sortie non évidente. *[vérifié]*
`App.tsx:44` rend `<main id="main">` qui contient `SgMobileConsultation` rendant **son propre `<main id="mmain">`** (`:220`) → **deux `<main>` imbriqués** (violation R3, un seul landmark principal) ; **aucun skip link** hors shell ; la marque « eDataDoc » du topbar mobile n'est **pas cliquable** (`SgMobileConsultation.tsx:79-81`). Pour P01 l'atterrissage est voulu, mais un profil non-P01 arrivé ici (lien nav pied de liste) ne peut sortir qu'en ré-ouvrant le sélecteur de profil. → @developpeur (double `main` + skip link) + @ux (affordance « Quitter »).

### IM5 — Une contribution « lien source seul » est refusée à la soumission. *[vérifié]*
`DraftZone.tsx:176-179` : rejet si `content` vide **et** `attachments` vide — le `sourceFileLink` (US-046) n'est **pas** compté comme input valide. Un contributeur dont l'input EST un lien SharePoint ne peut pas soumettre sans aussi taper du texte / joindre un fichier — contre-sens avec l'intention du champ. → @po + @architecte-metier (un lien seul est-il une contribution recevable ?).

### IM6 — Actions « Knowledge Centre » offertes à tous sur la Recherche, mais rebond silencieux vers l'accueil pour la majorité. *[vérifié]*
`/recherche` = ALL, `/knowledge-centre` = `{P03,P05}` (`routeAccess.ts`). L'écran Recherche propose à tous « Parcourir le Knowledge Centre » (`SearchKnowledgeCentre.tsx:279`) et « Ouvrir dans le Knowledge Centre » (`:493`) → pour P02/P04/P06/P07 la garde redirige vers `/` sans explication (contredit R5). → masquer ces affordances quand la route n'est pas ouverte. → @developpeur + @ux.

### IM7 — L'onglet « Décisions » de l'espace mission est un placeholder mort.
`MissionWorkspace.tsx:376-387` rend **toujours** « Aucune décision capturée » ; les décisions réelles vivent dans `MissionClosureWorkspace` et ne remontent jamais. Après clôture, revenir à la mission et lire « aucune décision » = perte perçue. → afficher les décisions ou lien vers la clôture. → @developpeur + @ux.

### IM8 — Le stepper de cycle de vie mission se désynchronise des artefacts réels.
`MissionWorkspace.tsx:74-82,420-422` : « Marquer le package assemblé », « Lancer le sign-off » flippent le statut **indépendamment** de la vraie consolidation/soumission. Un P03 peut marquer « assemblé » sans document, ou « AwaitingSignOff » sans version soumise → états incohérents perçus, deux chemins vers le même but. → @po + @architecte-metier.

### IM9 — Densité de l'écran « Consolidation & assemblage » (charge cognitive du pivot).
`ConsolidationAssembly.tsx` empile révision + sélecteurs + inputs reçus + ordre des sections + aperçu + lien fichier + assembler + aperçu structuré + soumettre + upload, sur une seule page, sans progression matérialisée. → progressive disclosure / étapes (le `Stepper` fondation existe). → @ux.

---

## Mineurs / vocabulaire / a11y

- **A11y (US-094, code récent)** — `ContributionReviewPanel.tsx:220` `aria-controls={preview-${it.draftId}}` pointe vers un panneau d'`id={preview-${contributionId}}` (`:336`) : `draftId ≠ contributionId` → référence ARIA cassée. *[vérifié]* → @developpeur.
- **Label ↔ destination** — Consolidation, état `forbidden` : bouton « Retour à l'espace mission » mais `onGoToRequests()` → `/suivi-demandes` (`ConsolidationAssembly.tsx:295-301`, `screens.tsx:148`). → @developpeur.
- **IDs bruts affichés** — « Mission M-… », « Document DOC-… », « version X » (MesApprobations, SignOffPanel, SgMobile, RequestCentre titres de section). L'utilisateur attend un **nom lisible**. → read-model, @po.
- **Cloche sans compteur de non-lues** — `AppShell.tsx:171-181` : aucun indicateur ; le non-lu n'est calculé que dans l'écran. → @ux/@developpeur.
- **Breadcrumb non mutualisé** — chaque écran code son `.crumb`, racines divergentes (« Accueil »/« Mon espace »/« Gouvernance »/« Connaissance ») et cibles incohérentes (`#/accueil` cassé vs `#/`). Un composant `Breadcrumb` unique résout BQ1 + la dette. → @ux.
- **Tables non mutualisées** — accueil, audit, administration utilisent des `<table>` bruts alors qu'un `DataTable` fondation existe (mission/requests). Divergence R1/R7. → @developpeur.
- **Pagination d'audit décorative** — `AuditTrail.tsx:233-246` : « 1–N sur N », boutons ‹/› toujours `disabled` — trompeur sur un registre annoncé volumineux. → @developpeur/@po.
- **Marquage de confidentialité divergent** — l'accueil recrée sa pastille inline (`HomeDashboard.tsx:348-362`) vs `StatusBadge tone="conf"` + 🔒 ailleurs. Composant confidentialité partagé manquant. → @ux/@developpeur.
- **Onboarding générique pour 5 rôles/7** — seuls P03/P05 ont une checklist sur-mesure (`homeContent.ts`). → @po.
- **Vocabulaire** — « Request Centre »/« Knowledge Centre » en EN dans une nav sinon FR ; « Assembler / Generate Document » et « Soumettre / Submit for sign-off » mettent l'EN **dans** le libellé du bouton (vs patron EN-en-tooltip) ; « Renvoyer pour révision » vs « Renvoyer en révision » (2 libellés, même action) ; topbar mobile « Mes missions » vs h1 « Mes prochaines missions ». → @architecte-metier + @ux.

---

## Points positifs (à préserver)

- **Zéro cul-de-sac quasi partout** hors BQ1 : chaque état Vide/Erreur/Permission porte une action de sortie.
- **R5 discipliné** : pilotage rendu aux seuls DataDoc, masqué sinon ; refus neutres sans fuite d'existence.
- **Feedback après action là où il compte** : relance/renvoi/annulation du suivi affichent un `role="status"` explicite (« tracée dans le journal d'audit »).
- **Anti-perte de saisie** (CreateInputRequest, CreateMissionWorkspace).
- **US-094 (aperçu contribution) bien conçu** : lazy-load, états complets, texte intégral + métadonnées PJ + lien source adapté, repli sûr.
- **Consultation mobile P01 robuste** : offline distinct de l'erreur, reprise qui **revalide l'autorisation serveur** avant réaffichage, cibles ≥44px, bannière confidentielle permanente.
- **Sign-off P02** : relecture structurée avant décision, historique append-only, « Réessayer » resoumet le verdict tenté (pas de fallback silencieux vers Approve).
- **Accueils rôle-aware réellement différenciés** ; **bannière « Mode simulé »** claire et non confondable avec une auth réelle.

---

## Termes naturels de l'utilisateur (synthèse)

| Ce qui est affiché | Ce que l'utilisateur dirait | Écart |
|---|---|---|
| « Request Centre » / « Knowledge Centre » (nav) | « mes demandes » / « la base documentaire » | Important — EN dans une nav FR |
| « Assembler / Generate Document » (bouton) | « Assembler le document » | Mineur mais réel — EN dans le libellé |
| « Marquer le package assemblé » / « Lancer le sign-off » | « c'est prêt à faire signer » | Important — ne distingue pas « changer d'étape » de « produire le livrable » (IM8) |
| Onglet « Décisions » (toujours vide) | « où sont mes décisions saisies ? » | Important — le mot promet un contenu inexistant (IM7) |
| « Document M-… / version X » | « le briefing de la mission Y » | Mineur récurrent — id brut vs nom |
| « faisant foi », « sign-off », « Engagée » | vocabulaire réel du bureau du SG | Aucun — bon collage métier |

---

## Recommandations routées

- **@developpeur** — BQ1 (`#/accueil`→`#/`), IM1 (terme de recherche), IM4 (double `<main>` + skip link), IM6 (masquer affordances KC), IM7 (onglet Décisions), a11y `aria-controls` US-094, label/destination Consolidation, DataTable/pagination audit.
- **@ux** — composant `Breadcrumb` partagé, conséquence+confirmation+accusé de décision sign-off (IM3), affordance « Quitter » vue mobile, densité Consolidation (IM9), indicateur cloche, patron bilingue.
- **@po** — accusé de création de demande (IM2, avec @ux), lien-source-seul recevable ? (IM5), stepper vs artefacts (IM8), libellés lisibles (read-model), onboarding des 5 rôles génériques.
- **@architecte-metier** — vocabulaire de nav EN/FR ; sémantique du cycle de vie mission (IM8).
- **@qa** — test L3 : l'accusé de création de demande est effectivement rendu (couvre IM2).

---

## Irritants signalés par l'humain (à compléter — liste en cours)

### UR1 — Les demandes d'inputs d'une mission ne sont pas consultables depuis le workspace. *[vérifié]*
Dans l'espace mission, l'onglet **« Demandes »** (`MissionWorkspace.tsx:330-353`) n'affiche qu'un **compteur** (« {N} demande(s) d'inputs sur cette mission. Le détail et le pilotage se font depuis le *Suivi des demandes* ») — **ni la liste, ni les actions**. Pour voir/piloter les demandes de la mission, il faut **quitter** le workspace vers `/suivi-demandes` (écran global, non filtré au contexte mission). Idem, le widget `MissionRequestsSummary` de l'Aperçu ne remonte qu'un résumé.
- Inféré : rupture de contexte inutile — l'utilisateur pense « je suis SUR la mission, montre-moi SES demandes ici ». Le workspace devrait afficher la liste des demandes de la mission (état/échéance/Direction) avec ouverture directe, plutôt qu'un renvoi vers un écran global.
- → @ux + @po (à intégrer au plan de correctifs).

### UR2 — Calendrier : pas de filtres distincts (événement / invitation / réunion / mission) ni vue « mission-chapeau ». *[vérifié]*
Le filtre « Type » (`MissionsCalendar.tsx:179-189`) ne propose que **3 natures d'engagement** : Visite / Réunion / Événement haut niveau (`planningLabels` `engagementTypeOptions`). Il n'existe **aucun filtre invitation ↔ mission** (c'est l'état de décision/cycle de vie, pas le type), et les **réunions ne sont pas des entrées de calendrier distinctes** : elles n'apparaissent que comme un **compteur** `meetingCount` en vue Semaine (`:391`). Aucune **vue mission-chapeau** regroupant une mission et ses réunions enfants (drill-down).
- Souhait humain : filtrer par catégorie **événement / invitation / réunion / mission**, et une vue « mission = chapeau de N réunions ».
- → @ux + @po + @architecte-metier (modèle domaine : une mission regroupe des réunions — à confirmer/expliciter).

### UR3 — Détails des réunions absents du workspace mission (même anti-pattern qu'UR1). *[vérifié]*
L'onglet « Réunions » (`MissionWorkspace.tsx:309-327`) n'affiche qu'un **compteur** (« {N} réunion(s) rattachée(s) ») et renvoie « gérées depuis l'invitation liée » — **ni liste, ni détail, ni action** depuis le workspace. Identique à UR1 (Demandes). → @ux + @po.

### UR4 — L'espace d'accueil n'est pas clair pour la plupart des profils.
Recoupe le constat transverse (onboarding) : seuls **P03/P05** ont un accueil vraiment sur-mesure ; les **5 autres** partagent une checklist générique (`homeContent.ts`). Le « pas clair » sera qualifié concrètement au walkthrough (par profil : que doit faire l'utilisateur en arrivant ?). → @ux + @po.

### UR5 — L'interface n'est pas très moderne (design visuel global).
Critique de design : rendu perçu comme institutionnel/plat. Le design-system par tokens existe (R1), mais la modernité (hiérarchie, densité, typo, profondeur, micro-interactions) est à rehausser. À qualifier écran par écran au walkthrough. → @ux (revue design / modernisation du design-system).

> _« Les autres, trouve-les » : à compléter au **walkthrough live 7 profils** (étape 2)._

## Walkthrough live — 7 profils (P01→P07, captures réelles)

Exécuté contre le back réel (`:5000`) + front frais (`:5199`), profil simulé basculé par cookie/localStorage,
29 captures (`edatadoc-walkthrough/`). Constats **vus à l'écran** (complètent la revue statique) :

### W1 — Accueil « coquille vide » pour les profils sans tâche en cours (P04, P06, P07). *[vu]* — précise UR4
P02 et P03 (qui ont des tâches en démo) affichent un **vrai tableau « Mes tâches / demandes »**. Mais **P04, P06, P07**
affichent, à la place, une **checklist d'onboarding générique** — « Choisir votre profil » (déjà fait !), « Ouvrir votre
point d'entrée », « Suivre vos tâches — apparaîtront ici dès qu'il y en a » — qui occupe toute la zone principale sans
rien d'actionnable. Pour **P04 (contributeur)**, on s'attend à voir ses **demandes assignées**, pas une coquille. L'écart
riche↔vide entre profils est frappant et donne une impression d'inachevé. → @ux + @po.

### W2 — La checklist d'onboarding a un rendu « wireframe » (ronds creux gris). *[vu]* — cœur d'UR5
C'est le **point faible visuel principal** : elle ressemble à une maquette non finalisée et tire vers le bas la perception
de modernité de toute l'app. → @ux.

### W3 — Incohérence de cycle de vie visible (confirme IM8). *[vu]*
Espace mission MIS-DEMO-01 : le stepper est à **« Exécutée » (étape 7/9)** alors que « Package assemblé : **Non** » et
« **0** Réunions ». L'état affiché n'est pas cohérent avec les artefacts. → @po + @architecte-metier.

### W4 — UR1 précisé : le workspace RÉSUME les demandes mais ne les pilote pas. *[vu]*
L'onglet **Aperçu** montre bien un widget « Suivi des demandes » (compteurs Reçues/En attente/En retard + prochaines
échéances, **lecture seule**). Mais l'onglet **Demandes** n'a qu'un compteur, et le pilotage réel est sur `/suivi-demandes`
— un écran **global** qui possède pourtant un filtre « Mission ». Le workspace devrait **embarquer la liste filtrée sur
la mission** (Ouvrir/Relancer/Annuler in situ). Même logique pour les **réunions** (UR3). → @ux + @po.

### W5 — Chevauchement visuel sur `/suivi-demandes`. *[vu]*
Sur la ligne au statut « Soumis », le bouton **« Ouvrir » recouvre le badge de statut**. Défaut de layout. → @developpeur.

### W6 — Donnée de démo laide dans l'aperçu de contribution. *[vu]*
L'aperçu affiche `<script>alert('xss-preview')</script>` **en clair** : c'est un **positif sécurité** (neutralisation au
sink prouvée — le script n'est pas exécuté), mais le **seed de démonstration** devrait porter un exemple lisible plutôt
qu'un payload XSS visible. → @developpeur/@qa.

### W7 — Clutter bilingue dans titres/boutons/onglets (renforce UR5). *[vu]*
L'anglais apparaît **dans** le libellé (« Suivi des demandes · Input request tracking », bouton « Assembler / Generate
Document », onglets « Aperçu Overview / Réunions Meetings ») au lieu d'un tooltip — alourdit visuellement. → @ux + @architecte-metier.

### W8 — Vue mobile SG en desktop = colonne perdue dans le vide. *[vu]* — renforce IM4
En simulation desktop, `/m/missions` rend une colonne 520px centrée dans un grand vide, topbar pleine largeur. Confirme le
besoin d'une affordance de sortie claire (IM4) et interroge un rendu desktop adapté. → @ux.

**Positifs confirmés au live** : espace mission (stepper 9 étapes lisible, compteurs, « Repères ») ; suivi des demandes
(4 compteurs + filtres Statut/Direction/Mission/Échéance + actions Ouvrir/Relancer/Annuler) ; administration P07 (tables
complètes, 4 onglets) ; mes-approbations (net) ; **neutralisation XSS prouvée** au sink ; cloisonnement par Direction ;
« Mode simulé » visible partout ; **sélecteur de profil désormais présent sur la vue mobile SG** (correctif de session).

## Suite — Temps 2 (à venir)

Analyse de couverture : les éléments présents dans les **documents d'intake** (`project-intake/` / `project/*/intake-inventory.md` / `09_exigences_fonctionnelles_exprimees.md`) qui **ne se retrouvent ni dans le MVP/les US, ni dans le produit** (oubliés). Livrable séparé, routé @po.
