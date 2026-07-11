# Écran : Enregistrer une invitation (Register an Invitation)

**Agent**: @ui-designer
**Source UX**: wireframe ecran 1 (`livrables/02-ux/wireframes.md`) — amont de la décision d'engagement
**Source domaine**: BC-01 Planning & Calendar — Aggregate `Engagement` (création à la saisie de l'invitation) ; entrée immuable au journal (BC-10) ; confidentialité BC-08 (héritée / à décider en aval)
**Persona**: P05 (Support) **uniquement**
**User Story / Flow**: Parcours 1 « Invitation -> mission prête » — enregistrer une invitation reçue (**ecran 1** -> 2 décision -> 3 création)
**Route**: `/invitations/nouvelle`
**Prototype**: `livrables/02-ui/prototypes/enregistrer-invitation.html` (source Stitch : `enregistrer_une_invitation/code.html`, réconciliée sur la couche partagée tokens.css + ui-kit.css)
**Status**: Ready for review

## Intention

Permettre à **P05 (Support)** d'enregistrer rapidement une invitation reçue par le bureau du SG
(objet, date, source, note) via un **formulaire centré court** (`.formcard`, max 640 px). L'action
crée l'`Engagement` en état `Pending` (décision à venir) et **une entrée immuable au journal d'audit**
(BC-10). La saisie est réservée à P05 (R-ACC-02) ; un profil non habilité voit un état d'accès refusé
sans cul-de-sac. Aucun échec silencieux : la validation des champs requis est explicite et le focus
se place sur le premier champ invalide.

## Layout

`AppShell` desktop-first. Contenu centré ; carte de formulaire unique (`.formcard`, max 640).

- **TopBar** + **SideNav** (item actif : Invitations & décisions).
- **Breadcrumb** : Invitations & décisions › Enregistrer une invitation.
- **`.formcard`** :
  - `header` : pastille + titre « Enregistrer une invitation » + sous-titre.
  - `formbody` : Objet* (pleine largeur), ligne Date* / Source* (2 colonnes), Note (textarea + compteur 0/500), bandeau info audit.
  - `formfoot` : « Annuler » (ghost) / « Enregistrer » (primaire).

## Composants ui-kit référencés (par classe)
- Shell : `.shell`, `.topbar`, `.simbanner`, `.nav`, `.content`, `.skip`, `.crumb`.
- Formulaire : `.formcard` (max 640), `.formbody`, `.field` / `.input` / `.textarea`, `.fieldrow` (Date + Source), `.field.invalid` + `.err` (champ requis), `.formfoot`, `.btn.primary` / `.btn.ghost`.
- Info : bandeau audit spécifique écran (`.auditinfo`, tonalité `--info`).
- États : reprise `.formcard` pour Succès (icône + `role="status"`) et `.denied` pour Accès refusé.

## Liaison données
- **Entité / agrégat** : `Engagement` (Aggregate Root, BC-01), créé à `Pending` ; entrée d'audit (BC-10).
- **Client API** : `engagementApi.registerInvitation({subject, eventDate, source, note})` (`src/web/src/app/apis.ts` → `src/web/src/modules/planning/engagementApi.ts`). Retourne l'`engagementId` créé → enchaînement possible vers `/invitations/:id` (décision).
- **Champs saisis** : `subject` (Objet, requis), `eventDate` (Date, requis), `source` (Source/Expéditeur, requis), `note` (≤ 500 car., optionnel).
- **Effet** : émission d'un événement de création + entrée immuable au journal d'audit (append-only, R-AUD-01).

## Actions
- `Enregistrer` → validation client des 3 champs requis → `engagementApi.registerInvitation(...)` → état Succès (accès à la décision d'engagement).
- `Annuler` → sortie (confirmation si saisie en cours), retour à la liste des invitations.

## Alignement domaine
- **Termes métier utilisés** : Invitation / Engagement, Source de l'invitation, Date de l'événement. Libellés FR affichés + EN canonique en `title` (`Event date`, `Invitation source`).
- **Règles métier visibles ou protégées** :
  - Saisie **réservée à P05** (R-ACC-02) : les autres profils reçoivent l'état Accès refusé (pas de fuite d'existence de contenu confidentiel — le formulaire n'est simplement pas rendu).
  - Création d'un `Engagement` en `Pending` : la **décision** relève de P02 (ecran 2), non de cet écran.
  - **Traçabilité** : l'enregistrement crée une entrée immuable au journal (R-AUD-01) — annoncée dans le bandeau info.
- **Domain Events ou statuts exposés** : création de l'`Engagement` (statut initial `Pending` → « À décider ») + entrée d'audit. Consommé par BC-01 (calendrier) et BC-10 (audit).
- **Bounded Context concerné** : BC-01 (création), BC-10 (audit), BC-08 (confidentialité en aval).

## États de l'écran
- **Chargement** : formulaire léger ; skeleton non requis (formulaire statique) — l'état par défaut est la saisie vierge.
- **Vide** : formulaire vierge prêt à la saisie (état nominal de départ).
- **Succès** : `role="status"` — « Invitation enregistrée », rappel de l'entrée d'audit, CTA « Aller à la décision d'engagement » + « Enregistrer une autre invitation » (zéro cul-de-sac).
- **Erreur** : validation des champs requis → `.field.invalid` + `.err` par champ, focus sur le premier invalide ; **jamais d'échec silencieux**. (Échec réseau serveur → message de reprise, saisie conservée.)
- **Permission refusée** : profil non-P05 → `.denied` + « Retour aux invitations ». Aucun contenu d'invitation existant n'est révélé.
- **Offline / dégradé** : bouton « Enregistrer » désactivé + reprise à la reconnexion ; saisie conservée localement.

## Responsive
- Desktop-first : `.formcard` centrée max 640.
- **< 640 px** : `.fieldrow` (Date/Source) passe en une colonne (empilement) ; boutons pleine largeur, cibles ≥ 44 px (`pointer:coarse`).

## Accessibilité
- Contraste AA ; erreurs doublées d'icône + libellé (jamais couleur seule) et reliées au champ (`aria-describedby`).
- Clavier : ordre logique Objet → Date → Source → Note → Annuler → Enregistrer ; `:focus-visible` ≥ 2 px ; focus programmé sur le premier champ invalide.
- Lecteurs d'écran : bandeau d'audit `role="note"` ; succès `role="status"` ; termes EN en `title`/`aria`.
- `lang="fr"` ; `prefers-reduced-motion` respecté (via ui-kit).

## Données sensibles affichées
- Objet / source / note d'une invitation peuvent être sensibles ; à ce stade la confidentialité n'est pas encore décidée (héritée en aval). L'écran n'expose aucune invitation existante d'autrui.
- Renvoi @appsec-reviewer : vérifier que le droit de saisie (P05) est contrôlé **côté serveur** (pas seulement masquage front), et que l'entrée d'audit ne journalise pas plus que le nécessaire.

## Handoff développeur
- Route : `/invitations/nouvelle`. Après succès : proposer `/invitations/:id` (décision) avec l'`engagementId` retourné.
- Réutiliser strictement la couche partagée : `tokens.css` + `ui-kit.css` (`.formcard`, `.field`, `.field.invalid`, `.err`, `.btn.primary`, `.denied`). Aucun hex/espacement en dur.
- Validation client des 3 requis + focus premier invalide ; garde de rôle P05 **serveur** obligatoire.
- Émettre la création `Engagement` (Pending) + entrée d'audit immuable (R-AUD-01, BC-10).

## Questions ouvertes
- Faut-il permettre l'ajout d'une pièce jointe (aperçu intra-plateforme M365) dès l'enregistrement, ou seulement à l'étape décision ? Owner : @ux / @po.
- Le champ « Source » est-il libre ou choisi dans un référentiel d'émetteurs connus ? Owner : @architecte-metier.
