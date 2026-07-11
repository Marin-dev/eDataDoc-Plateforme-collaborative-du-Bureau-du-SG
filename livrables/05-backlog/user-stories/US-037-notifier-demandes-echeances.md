# US-037 : Notifier (plateforme) demandes, soumissions et échéances

**Epic**: EPIC-03 — Demandes d'inputs & Contributions
**Feature**: F03.3 — Suivi et notifications des demandes
**Persona**: P03 — DSG/Advisor (DataDoc) / P04 — Contributeur Department / P05 — Support/Coordinator (selon événement)
**Bounded Context**: BC-09 — Notifications / BC-03 — Demandes d'inputs & Contributions
**Aggregate(s) touchés**: Notification
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Back-only

## User Story
En tant qu'utilisateur concerné (contributeur, DataDoc ou Coordinator), je veux recevoir des notifications dans la plateforme pour les événements clés (demande reçue, soumission, échéance approchante, décision), afin de ne rien manquer sans dépendre d'e-mails externes.

## Contexte
Les notifications sont exclusivement plateforme (DEC-0015 : pas d'e-mail M365 au MVP). Le NotificationCenter (Centre de notifications) émet des événements : demande reçue (côté contributeur), soumission (côté DataDoc/Coordinator), échéance approchante (RequestDeadlineApproaching), décision. Les notifications sont regroupées par mission (RUX6) pour éviter la surcharge. Aucune donnée sensible n'apparaît dans le libellé. Bilingue : libellés FR, entités canoniques EN en tooltip/aria-label (Notification, Input Request, Department). Objectif : « workflow le plus simple possible ».

## Invariants / règles métier
- R-NOT-01 : une notification porte le minimum de données sensibles (pas de contenu métier détaillé dans le libellé).
- Les notifications sont regroupées par mission (RUX6).
- Une notification est adressée uniquement aux utilisateurs autorisés sur la mission/Department concernée.
- Événements couverts : demande reçue, soumission, RequestDeadlineApproaching, décision.

## Exigences non fonctionnelles
- Accessibilité : la zone de notification utilise `role="status"` / live region pour annonce non intrusive.
- Regroupement par mission pour limiter le bruit (RUX6).
- États : Vide (« Aucune notification »), Erreur (chargement).

## Exigences sécurité
- Autorisation : une notification n'est délivrée qu'aux destinataires autorisés (filtrage serveur RÉEL) ; jamais de fuite vers une autre Department.
- Validation des entrées : contenu de libellé généré par le système, non issu d'entrée utilisateur brute ; toute variable interpolée est échappée.
- Journalisation/audit : émission et lecture des notifications traçables.
- Classification : SEC-REQ-25 — pas de contenu C2/C3 dans le libellé ; la notification ne doit pas inviter à sortir de l'outil (pas de lien externe non maîtrisé, pas d'incitation à contourner la plateforme).
- Abuse case : une notification ne doit pas révéler l'existence d'une demande d'une autre Department à un contributeur non concerné ; test négatif de non-fuite.

## Découpage Back / Front
- **Back** : émission des événements de notification plateforme (demande reçue, soumission, RequestDeadlineApproaching sur échéance approchante, décision) ; job/déclencheur d'échéance ; libellé minimal sans donnée sensible (R-NOT-01, SEC-REQ-25) et variables interpolées échappées ; adressage/filtrage serveur aux seuls destinataires autorisés (pas de fuite inter-Department) ; regroupement par mission (RUX6) ; journalisation émission/lecture. Le rendu visuel (centre de notifications) est porté par US-005 ; cette US ne construit pas d'écran propre.
- **Front** : N/A (Back-only). Le rendu du NotificationCenter (états Vide/Erreur, `role="status"`/live region) est assuré par l'écran de US-005.

## Critères d'acceptation
```gherkin
Scenario: [serveur] Notification nominale - demande reçue
Given une demande est adressée à Department A
When la demande est créée
Then les contributeurs autorisés de Department A reçoivent une notification plateforme "demande reçue"
And le libellé ne contient aucun contenu sensible (C2/C3)
And la notification est regroupée sous la mission concernée

Scenario: [serveur] Notification échéance approchante
Given un Draft de Department A n'est pas soumis
And l'échéance SendBy approche
When l'événement RequestDeadlineApproaching se déclenche
Then une notification plateforme est émise aux contributeurs autorisés de Department A

Scenario: [serveur] Non-fuite inter-Department
Given une demande est adressée uniquement à Department B
When les notifications sont émises
Then aucun contributeur de Department A ne reçoit de notification à ce sujet
And rien ne révèle l'existence de cette demande à Department A

Scenario: [serveur] Aucun contenu sensible ni incitation à sortir de l'outil
Given une notification concerne une demande classée C2
When la notification est affichée
Then le libellé ne contient pas le contenu C2
And le libellé n'invite pas à sortir de la plateforme (pas de lien externe non maîtrisé)

Scenario: [serveur] État Vide - aucune notification
Given je n'ai aucune notification
When j'ouvre le Centre de notifications
Then un état vide s'affiche
```

## Hors périmètre
- Notifications e-mail M365 (post-MVP, DEC-0015).
- Préférences de notification fines par utilisateur (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 2)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/design-system.md (NotificationCenter) ; livrables/02-ui/ecrans/suivi-demandes-tableau-bord.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-09 ; BC-03) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-25)
