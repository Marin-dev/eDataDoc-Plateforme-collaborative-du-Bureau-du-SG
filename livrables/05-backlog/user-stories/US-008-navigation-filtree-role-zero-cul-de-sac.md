# US-008 : Navigation et points d'entrée filtrés par rôle (zéro cul-de-sac)

**Epic**: EPIC-00 — Socle, Acces simule & Transverses
**Feature**: F00.2 — Autorisation & cloisonnement serveur
**Persona**: P01..P07 (transverse)
**Bounded Context**: BC-08 (Access & Confidentiality)
**Aggregate(s) touchés**: Lecture (Persona/PermissionScope) — pas d'écriture de domaine
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

> **Origine** : Revue des parcours utilisateurs (2026-07). **US NOUVELLE — corrige un défaut**.
> Constat sur `src/web/src/app/AppShell.tsx` (l.48-53) : la section « Collaboration » expose
> « Request Centre » (`/request-centre`, destiné à P04) et « Suivi des demandes » (`/suivi-demandes`,
> réservé DataDoc P03/P05) à **tous** les profils. Seuls `/audit` et `/administration` sont filtrés
> (`auditOnly`/`adminOnly`). Un P01/P02/P06 qui clique atterrit sur un mur « …ne donne pas accès… le
> serveur reste l'autorité ». Cela **viole R5** de `.claude/rules/ui-frontend-quality.md` (masquer,
> pas afficher-puis-refuser). Cette US pose le **principe général** (ADR-031, Accepted 2026-07-07) et
> le **câble sur chaque point d'entrée**. **COMPLÈTE US-003** (la garde serveur reste l'autorité :
> défense en profondeur ; l'UI ne propose simplement plus de porte qui claque).

## User Story
En tant qu'utilisateur d'un rôle P01..P07,
je veux ne voir dans la navigation, les raccourcis et les CTA que les rubriques auxquelles j'ai réellement droit,
afin de ne jamais cliquer sur une porte qui se referme sur un refus.

## Contexte
Le principe « aucun point d'entrée ne mène à un refus » doit s'appliquer **uniformément** : items de
la SideNav, raccourcis de l'accueil (US-006), CTA, liens inter-écrans. Une **table d'accès rôle → route**
(source de vérité de la visibilité UI) détermine, pour chaque route protégée, les rôles qui la voient.
Un item non ouvert au rôle courant est **non rendu** (pas grisé, pas cliquable-puis-refusé). Le serveur
reste l'autorité (US-003 : garde RBAC, 403 en défense en profondeur) — l'UI cesse d'exposer des entrées
menant à ce 403. Un audit de tous les CTA/raccourcis/liens accompagne cette US pour garantir **zéro
cul-de-sac**. La cohérence entre la visibilité UI et l'autorisation serveur est vérifiée (un item visible
⇒ route autorisée ; un item masqué ⇒ pas de fuite d'existence).

## Invariants / règles métier
- **Principe (ADR-031, Accepted)** : aucun point d'entrée UI (nav, raccourci, CTA, lien) ne conduit un rôle vers un écran/route qu'il n'a pas le droit d'ouvrir.
- R-ACC-06 (moindre privilège) : item non autorisé = **non rendu** (masqué), jamais grisé-puis-refusé, sauf cas « disabled + explication » explicitement requis.
- R5 (ui-frontend-quality) : pas de fuite de l'existence d'un contenu/rubrique réservé.
- Cohérence UI ⇄ serveur : la table de visibilité UI reflète la table d'autorisation serveur (US-003) ; le serveur reste l'autorité (défense en profondeur — un accès direct à une route masquée renvoie toujours 403/redirection sûre).

## Exigences non fonctionnelles
- Le filtrage de nav ne dégrade pas le rendu de l'AppShell (calcul local à partir du profil actif ; p95 rendu nav < 100 ms).
- État **Permission** : un accès direct (URL) à une route non autorisée aboutit à une **redirection/écran sûr** (pas de mur brut, pas de fuite), avec action de sortie.
- Accessibilité : ordre de tabulation cohérent après masquage ; aucun item focusable masqué ; `:focus-visible` conservé.

## Exigences sécurité
- **Autorisation attendue** : la table d'accès rôle → route est la projection de l'autorisation serveur (US-003, SEC-REQ-05) ; le masquage UI ne remplace **jamais** la garde serveur.
- **Validation des entrées** : accès direct à une route non autorisée → refus serveur (403) et redirection cliente sûre, sans divulguer l'existence de la ressource.
- **Journalisation/audit** : les refus serveur restent journalisés (US-003/US-004) ; le masquage UI n'est pas journalisé.
- **Manipulation selon classification** : aucun libellé/route confidentiel n'est rendu à un rôle non habilité.
- **Abuse case** : un rôle non habilité force l'URL d'une rubrique masquée → refus serveur + redirection sûre, aucune fuite d'existence.

## Découpage Back / Front
- **Back** : exposer/confirmer la table d'autorisation rôle → route (source de vérité, US-003) ; garantir 403 sur accès direct non autorisé (défense en profondeur) sans divulgation d'existence ; journaliser le refus.
- **Front** : `src/web/src/app/AppShell.tsx` — remplacer les drapeaux ad hoc (`adminOnly`/`auditOnly`) par un filtrage **par rôle sur chaque item** dérivé de la table d'accès ; masquer (pas griser) les items non ouverts ; **audit et correction** de tous les raccourcis (accueil US-006), CTA et liens inter-écrans pour zéro cul-de-sac ; sur accès direct non autorisé, redirection/écran sûr avec action de sortie ; états conformes R2/R5 ; composants `02-ui/ui-kit/`. Écran(s) : `02-ui/ecrans/accueil-role.md` (raccourcis) + AppShell transverse.

## Critères d'acceptation
```gherkin
Scenario: [front] Un item réservé n'est pas rendu pour un rôle non habilité
Given je suis P01 (Secrétaire Général)
When la navigation se rend
Then "Suivi des demandes" (/suivi-demandes, réservé DataDoc) n'est pas rendu
And "Request Centre" (/request-centre, destiné à P04) n'est pas rendu
And aucun item masqué n'est présent en version grisée

Scenario: [front] Un item ouvert au rôle reste visible
Given je suis P04 (Contributeur Department)
When la navigation se rend
Then "Request Centre" est visible et cliquable

Scenario: [front] Zéro cul-de-sac — les raccourcis/CTA respectent le même filtre
Given je suis P06 (Logistique)
When j'ouvre l'accueil
Then aucun raccourci, CTA ou lien proposé ne mène à une rubrique que P06 ne peut pas ouvrir

Scenario: [serveur] Accès direct à une route masquée — refus sûr
Given je suis P02 et je force l'URL /suivi-demandes (non ouvert à mon rôle)
When la requête atteint le serveur
Then l'accès est refusé (403) et l'UI redirige vers un écran sûr avec action de sortie
And aucune information ne révèle l'existence détaillée de la ressource
And le refus est journalisé

Scenario: [front] Cohérence visibilité UI ⇄ autorisation serveur
Given un rôle donné et la table d'accès rôle → route
When la navigation se rend
Then tout item visible correspond à une route autorisée pour ce rôle
And aucune route autorisée destinée à ce rôle n'est indûment masquée
```

## Hors périmètre
- Refonte du modèle de rôles/permissions serveur (porté par US-003/US-090/US-091).
- Personnalisation par l'utilisateur des items de navigation (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/accueil-role.md (raccourcis) ; AppShell (couche partagée)
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-08) ; ADR-031 (Accepted — principe zéro cul-de-sac)
- Security: livrables/10-security/security-requirements.md (SEC-REQ-05/06) ; `.claude/rules/ui-frontend-quality.md` R5
- US liées: US-003 (garde serveur, complétée en défense en profondeur), US-006 (raccourcis cockpit)
```
