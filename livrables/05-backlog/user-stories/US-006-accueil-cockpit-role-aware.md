# US-006 : Accueil-cockpit rôle-aware (bloc rôle + responsabilités + raccourcis filtrés)

**Epic**: EPIC-00 — Socle, Acces simule & Transverses
**Feature**: F00.1 — Socle applicatif & connexion simulee
**Persona**: P01..P07 (contenu role-aware ; pivot de démonstration P03, secondaire P02/P05)
**Bounded Context**: BC-08 (Access & Confidentiality — rôle actif, portée) ; BC-03/BC-09 (projection tâches, lecture)
**Aggregate(s) touchés**: Lecture seule (Persona/PermissionScope BC-08 ; projection Demandes/Tâches BC-03)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

> **Origine** : Revue des parcours utilisateurs (2026-07). **US NOUVELLE** qui **COMPLÈTE US-002**
> (tableau de bord « Mes tâches / demandes »). US-002 livre la file de tâches ; US-006 ajoute les
> deux blocs manquants relevés en revue : (a) « qui vous êtes / vos responsabilités » par rôle et
> (b) les raccourcis vers **uniquement** les rubriques accessibles au rôle. L'alimentation réelle de
> la file « mes tâches » (seam vide) est portée par **US-007**. Écran de référence : `accueil-role.md`
> (et non `suivi-demandes-tableau-bord.md`, corrigé dans US-002).

## User Story
En tant qu'utilisateur d'un rôle P01..P07,
je veux, dès l'ouverture, un accueil-cockpit qui me dise qui je suis et de quoi je suis responsable, et qui ne me propose que les rubriques auxquelles j'ai droit,
afin de comprendre immédiatement mon rôle et d'agir sans tomber sur une porte fermée.

## Contexte
Constat de revue : l'accueil actuel n'affiche qu'un CTA + 2-3 raccourcis génériques, identiques
pour tous les rôles ; il n'existe pas de bloc « rôle / responsabilités », et des raccourcis pointent
vers des rubriques non accessibles au rôle (cul-de-sac — cf. US-008 pour la nav globale). L'accueil
devient un **cockpit role-aware** : (1) un bloc « Vous êtes [rôle] » listant les responsabilités
explicites du rôle (dérivées de `personas.md`), (2) le CTA principal du rôle (déjà spécifié dans
`accueil-role.md`), (3) des raccourcis vers **uniquement** les rubriques ouvertes au rôle, et (4) la
file « Mes tâches / demandes » (US-002, alimentée par US-007). Le mapping rôle → responsabilités →
CTA → raccourcis est **résolu côté serveur** (à partir du profil actif) et non déduit côté client.

## Invariants / règles métier
- R-ACC-06 (moindre privilège) : les raccourcis et le CTA proposés sont un **sous-ensemble strict**
  des rubriques ouvertes au rôle ; aucune entrée vers une rubrique refusée n'est rendue (masquée, pas grisée).
- R-ACC-03 : le bloc responsabilités et les raccourcis reflètent la portée (PermissionScope) du profil actif.
- Le mapping rôle → (responsabilités, CTA, raccourcis) est déterministe et servi/validé côté serveur.
- Cohérence avec US-008 : tout raccourci de l'accueil respecte le même filtrage par rôle que la navigation globale.

## Exigences non fonctionnelles
- Latence de rendu p95 < 1,5 s (le cockpit ne bloque pas sur la file de tâches — chargement indépendant).
- État **Chargement** : skeleton du bloc rôle, du CTA et des raccourcis (pas de frame blanche).
- État **Vide** : si aucune tâche, le cockpit reste utile (bloc rôle + responsabilités + CTA + raccourcis affichés) — jamais un écran vide.
- État **Erreur** : si la résolution du rôle échoue, message + « Réessayer » ; la file de tâches a son propre état d'erreur (US-002).
- Accessibilité Fluent 2 : ordre de tabulation logique, `:focus-visible`, libellés FR + canonique EN en tooltip/aria-label ; les responsabilités ne reposent pas sur la seule couleur.

## Exigences sécurité
- **Autorisation attendue** : responsabilités, CTA et raccourcis sont calculés à partir du profil actif **côté serveur** ; le front n'envoie ni identité ni portée (cookie `x-sim-profile` en dev, garde serveur US-003).
- **Validation des entrées** : aucune saisie utilisateur ; le code de rôle reçu est validé contre la liste P01..P07 autorisée.
- **Journalisation/audit** : pas de log de contenu sensible ; l'accès à l'accueil n'a pas à journaliser de contenu ligne à ligne.
- **Manipulation selon classification** : aucun titre/élément confidentiel hors portée n'apparaît dans le bloc rôle ni dans les raccourcis.
- **Abuse case** : un profil ne doit obtenir ni raccourci, ni libellé, ni compteur relatif à une rubrique/Department hors de sa portée.

## Découpage Back / Front
- **Back** : exposer, pour le profil actif, le descripteur de cockpit = { libellé de rôle, liste de responsabilités, CTA (label + route autorisée), raccourcis (label + route autorisée) } ; garantir que CTA/raccourcis ne référencent que des routes ouvertes au rôle (R-ACC-06, cohérent avec la table d'accès de US-008/US-003) ; valider le code de rôle contre P01..P07 ; ne renvoyer aucune entrée hors portée.
- **Front** : écran `02-ui/ecrans/accueil-role.md` — bloc « Vous êtes [rôle] » + responsabilités, CTA de rôle, cartes de raccourcis **conditionnées rôle** (masquées si non pertinentes, jamais grisées), file « Mes tâches / demandes » (US-002) ; états **Chargement** (skeleton), **Vide** (cockpit utile sans tâche), **Erreur** (message + « Réessayer »), **Permission** exprimée par contenu filtré (pas de refus d'écran ; P01 redirigé vers `/m/missions`) ; composants du `02-ui/ui-kit/` (cards, badges, boutons).

## Critères d'acceptation
```gherkin
Scenario: [front] Cockpit role-aware — bloc rôle et responsabilités (P03)
Given je viens de sélectionner le profil P03 (US-001)
When l'accueil se charge
Then je vois un bloc "Vous êtes Advisor / DSG" avec la liste de mes responsabilités
And je vois le CTA principal de mon rôle ("Créer une mission")

Scenario: [front] Raccourcis limités aux rubriques accessibles au rôle
Given je suis P04 (Contributeur Department)
When l'accueil se charge
Then les raccourcis proposés ne pointent que vers des rubriques ouvertes à P04 (ex. Request Centre)
And aucun raccourci ne pointe vers une rubrique réservée (ex. Suivi des demandes DataDoc, Administration)

Scenario: [serveur] Le descripteur de cockpit n'expose que des routes autorisées
Given un profil P06 (Logistique) résolu côté serveur
When le descripteur de cockpit est calculé
Then chaque route de CTA/raccourci renvoyée est une route ouverte à P06
And aucune route réservée à un autre rôle/Department n'est incluse

Scenario: [front] État Vide — cockpit reste utile sans tâche
Given je suis P05 et je n'ai aucune tâche en attente
When l'accueil se charge
Then le bloc rôle, les responsabilités, le CTA et les raccourcis restent affichés
And la file "Mes tâches / demandes" affiche son état vide guidant (US-002), sans cul-de-sac

Scenario: [front] État Erreur — résolution du rôle en échec
Given la résolution du descripteur de cockpit échoue
When l'accueil tente de se rendre
Then un message d'erreur est affiché avec un bouton "Réessayer"

Scenario: [serveur] Abuse — aucune fuite de rubrique hors portée
Given je suis P04 rattaché au Department A
When le descripteur de cockpit est calculé côté serveur
Then aucun libellé, compteur ou raccourci relatif à un autre Department ou à une rubrique réservée n'est renvoyé
```

## Hors périmètre
- Personnalisation par l'utilisateur de l'ordre des raccourcis (post-MVP).
- Widgets analytiques (renvoi DEC-0107 : écran Analyses & reporting différé post-MVP).
- Alimentation de la file de tâches (portée par US-007).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/accueil-role.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-08 / BC-03) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (R-ACC-03/06 ; garde serveur SEC-REQ-05 ; cloisonnement SEC-REQ-06)
- US liées: US-002 (complétée), US-007 (alimentation file), US-008 (nav filtrée), US-001/US-003 (identité/garde)
```
