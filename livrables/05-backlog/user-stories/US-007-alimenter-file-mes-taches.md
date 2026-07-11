# US-007 : Alimenter réellement la file « Mes tâches / demandes »

**Epic**: EPIC-00 — Socle, Acces simule & Transverses
**Feature**: F00.3 — Audit & notifications transverses
**Persona**: P02, P03, P04, P05, P06, P07 (tous les rôles porteurs de tâches)
**Bounded Context**: BC-09 (Notifications/Tasks — projection) ; agrège BC-03 (demandes/contributions), BC-05 (sign-offs en attente), BC-01 (invitations à décider)
**Aggregate(s) touchés**: Lecture/projection (TaskSource) — pas d'écriture de domaine
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

> **Origine** : Revue des parcours utilisateurs (2026-07). **US NOUVELLE** qui **COMPLÈTE US-002**
> (la file « Mes tâches / demandes ») et **US-005** (centre de notifications). Constat : la source de
> tâches du tableau de bord (`SeamNotificationTaskSource`) renvoie **toujours vide**, si bien que la
> file est vide pour tous les rôles — les fonctionnalités existantes (demandes, sign-off, invitations)
> restent invisibles depuis l'accueil. Cette US remplace le seam vide par une **vraie projection de
> tâches** multi-source, cloisonnée par rôle. Elle alimente US-002/US-006 et le fil « Mes approbations »
> de **US-055**. Référence : DEC-0054 (contrat de projection des tâches/notifications).

## User Story
En tant qu'utilisateur porteur de tâches (P02..P07),
je veux que la file « Mes tâches / demandes » affiche réellement ce que je dois traiter, agrégé depuis les demandes, les sign-offs en attente et les invitations,
afin de retrouver mon travail à faire depuis l'accueil, sans connaître d'URL directe.

## Contexte
La file « Mes tâches / demandes » (US-002) et l'accueil-cockpit (US-006) s'appuient sur une source de
tâches. Aujourd'hui ce port (`SeamNotificationTaskSource`) est un stub qui renvoie une liste vide :
aucun rôle ne voit ses tâches. Cette US définit la **projection de tâches** réelle : pour le profil
actif, agréger, côté serveur et selon le PermissionScope, (1) les demandes d'inputs à traiter/en retard
(BC-03), (2) pour un approbateur, les sign-offs en attente de sa décision (BC-05, alimente US-055),
(3) pour un décideur, les invitations en attente de décision d'engagement (BC-01). Chaque tâche porte
un intitulé, un objet lié, une échéance et un statut, et route vers l'objet concerné. Le tri place les
tâches en retard d'abord, puis par échéance croissante. Conforme à DEC-0054 (contrat de projection).

## Invariants / règles métier
- R-ACC-06 / R-ACC-03 : la projection **ne contient que** les tâches du périmètre du profil actif ; aucune tâche, compteur ni libellé hors portée (y compris hors Department).
- « En retard » est dérivé d'une **échéance serveur**, jamais d'une horloge client.
- Une tâche route vers l'objet dont l'utilisateur a le droit (demande → `/suivi-demandes`/`/request-centre`, sign-off → SignOffPanel, invitation → décision d'engagement) ; aucune route vers un refus (cohérent US-008).
- La composition des sources dépend du rôle (ex. sign-offs uniquement pour un approbateur habilité).

## Exigences non fonctionnelles
- Latence de lecture p95 < 1,5 s pour la projection agrégée (NFR) ; agrégation paginée si volumétrie élevée.
- États **Chargement** (skeleton de lignes), **Vide** (guidant, jamais un cul-de-sac — US-002), **Erreur** (« Réessayer »).
- Accessibilité : statut jamais signalé par la couleur seule ; libellés FR + canonique EN.

## Exigences sécurité
- **Autorisation attendue** : projection calculée **côté serveur** selon le PermissionScope ; aucun filtrage seulement client (SEC-REQ-05/06).
- **Validation des entrées** : filtres/tri soumis validés contre une liste autorisée.
- **Journalisation/audit** : pas de log de contenu sensible ligne à ligne ; les accès aux objets liés restent soumis à leur propre garde (US-003).
- **Manipulation selon classification** : aucun contenu C2/C3 hors portée dans les libellés/objets de tâche.
- **Abuse case** : un profil du Department A ne doit obtenir aucune tâche, compteur ni objet du Department B ; un rôle non-approbateur ne doit obtenir aucune tâche de sign-off.

## Découpage Back / Front
- **Back** : implémenter la vraie source de tâches (remplacer le stub `SeamNotificationTaskSource`) ; agréger, selon le rôle et le PermissionScope, les tâches BC-03 (demandes à traiter/en retard), BC-05 (sign-offs en attente de la décision du profil — expose aussi US-055) et BC-01 (invitations à décider) ; dériver « en retard » de l'échéance serveur ; trier (retard d'abord, puis échéance) ; exclure tout élément hors portée ; contrat aligné DEC-0054 ; valider filtres/tri.
- **Front** : la file « Mes tâches / demandes » de `02-ui/ecrans/accueil-role.md` (et `suivi-demandes-tableau-bord.md`) consomme la projection réelle ; états **Chargement**/**Vide**/**Erreur** (US-002) ; clic ligne → route de l'objet ; badges de statut (jamais couleur seule) ; composants du `02-ui/ui-kit/`. *(Portée principalement Back ; le Front est le câblage de la file existante sur la source réelle.)*

## Critères d'acceptation
```gherkin
Scenario: [serveur] Projection multi-source pour un DataDoc (P03)
Given je suis P03 avec des demandes d'inputs à traiter et une en retard dans mon périmètre
When la projection de tâches est calculée
Then elle contient mes demandes à traiter et l'élément en retard classé en premier
And chaque tâche route vers l'objet auquel j'ai droit

Scenario: [serveur] Sign-offs en attente inclus pour un approbateur (P02)
Given je suis P02 habilité et une version est en attente de ma décision de sign-off
When la projection de tâches est calculée
Then une tâche "sign-off en attente" apparaît et route vers le SignOffPanel de la version

Scenario: [serveur] Aucune tâche de sign-off pour un rôle non-approbateur
Given je suis P04 (non approbateur)
When la projection de tâches est calculée
Then aucune tâche de sign-off n'apparaît

Scenario: [front] File alimentée affichée à l'accueil
Given ma projection de tâches contient au moins un élément
When l'accueil se charge
Then la file "Mes tâches / demandes" affiche mes tâches (fin de la file toujours vide)

Scenario: [serveur] "En retard" dérivé de l'échéance serveur
Given une demande dont l'échéance serveur est dépassée
When la projection est calculée
Then cette demande est marquée "en retard" indépendamment de l'horloge du client

Scenario: [serveur] Abuse — pas de fuite inter-Department
Given je suis P05 dont le périmètre est limité au Department A
When la projection est calculée
Then aucune tâche, compteur ou objet du Department B n'y figure
```

## Hors périmètre
- Notifications push temps réel (US-005 = centre de notifications plateforme).
- Personnalisation des règles de priorisation (post-MVP).
- Nouveaux types de tâches au-delà de demandes / sign-offs / invitations (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/accueil-role.md ; livrables/02-ui/ecrans/suivi-demandes-tableau-bord.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-09/BC-03/BC-05/BC-01) ; DEC-0054 (contrat de projection) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-05/06 ; R-ACC-03/06)
- US liées: US-002 (complétée), US-005, US-006 (cockpit), US-055 (inbox sign-off P02)
```
