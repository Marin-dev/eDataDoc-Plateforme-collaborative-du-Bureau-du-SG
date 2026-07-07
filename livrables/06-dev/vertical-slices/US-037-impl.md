# Implémentation US-037 : Notifier (plateforme) demandes, soumissions et échéances [INTÉGRATION inter-BC : BC-03]

**Agent**: @developpeur (lane BC-09 — Notifications)
**Date**: 2026-07-02
**Project**: eDataDoc
**Status**: Draft — tests **exécutés (42/42 vert)** ; prêt pour @qa (G6) et @appsec-reviewer
**Inputs used**:
- `livrables/05-backlog/user-stories/US-037-notifier-demandes-echeances.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-09 ; BC-03 ; catalogue : `InputRequestIssued`, `ContributionSubmitted`, `RequestDeadlineApproaching`)
- `livrables/02-ui/design-system.md` (`NotificationCenter`) ; `livrables/02-ui/ecrans/suivi-demandes-tableau-bord.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-25)
- Contrat transverse BC-08 réel : `src/Access/Edatadoc.Access/**`

## Contexte

US-037 étend le centre de notifications BC-09 (US-005) aux **événements de BC-03** (Demandes d'inputs &
Contributions) : *demande reçue*, *soumission*, *échéance approchante* (`RequestDeadlineApproaching`),
*décision*. C'est une **INTÉGRATION inter-BC** : BC-03 est propriétaire de ces événements ; BC-09 fournit
le **contrat d'entrée** (`EmitNotificationCommand`) que les gestionnaires d'événements de BC-03 appellent.

**Aucun code de BC-03 n'est modifié par cette lane.** Le mécanisme est mutualisé avec US-005 : mêmes
agrégat, store, règle de distribution et API. US-037 se réduit donc à couvrir les **types d'événements
BC-03** dans le catalogue fermé et à prouver la **non-fuite inter-Department** et l'**exactly-once** sur
les événements potentiellement rejoués (redelivery outbox).

## Scope livré (incrément propre à US-037)

- **Types d'événements BC-03 couverts** dans `NotificationType` (catalogue fermé) : `InputRequestReceived`,
  `ContributionSubmitted`, `RequestDeadlineApproaching` (+ décisions BC-05 partagées avec US-005).
- **Contrat d'entrée `EmitNotificationCommand`** documenté comme point d'appel pour BC-03 (demande reçue
  côté contributeur, soumission côté DataDoc/Coordinator, échéance approchante).
- **Non-fuite inter-Department RÉELLE** : une demande adressée à Department B ne génère aucune
  notification visible (ni compteur) pour un contributeur de Department A — filtrage par PermissionScope réel.
- **Exactly-once** : un événement BC-03 rejoué (même clé d'idempotence) ne crée pas de doublon.

> Les briques transverses (agrégat `Notification`, `NotificationCenterReader`, `MarkNotificationReadService`,
> `ScopePermissionNotificationReadPolicy`, API, front) sont **communes à US-005** et décrites dans
> `US-005-impl.md`. US-037 n'ajoute pas de composant : il valide le flux pour les événements BC-03.

## Point d'intégration BC-03 (contrat, non réécrit)

| Élément | Propriétaire | Traitement dans cette lane |
|---|---|---|
| Événements `InputRequestIssued` / `ContributionSubmitted` / `RequestDeadlineApproaching` | **BC-03** | Non modifiés. BC-03 appelle `NotificationEmitter.EmitAsync(EmitNotificationCommand)` depuis ses handlers/outbox. |
| Département destinataire & confidentialité de la demande | **BC-03** | Fournis par BC-03 dans la commande (`OwnerDepartment`, `Confidentiality`) — BC-09 s'y fie pour le cloisonnement. |
| Résolution du profil lecteur (session) | **BC-08** | Port `INotificationReaderProfileProvider` (voir US-005-impl). |

**Contrat d'appel attendu de BC-03** (exemple « demande reçue ») :

```csharp
await notificationEmitter.EmitAsync(new EmitNotificationCommand(
    IdempotencyKey: $"input-request-issued:{requestId}",   // déterministe → exactly-once
    TypeCode: "InputRequestReceived",
    MissionId: missionId,
    MissionLabel: missionLabel,                             // métadonnée non sensible
    BoundedContext: "BC-03",
    OwnerDepartment: Department.Of(departmentCode),         // cloisonnement (non-fuite)
    Confidentiality: ConfidentialityLevel.PublicInternal,
    RecipientProfileId: null));                             // audience de portée (Department)
```

## Changements code

Aucun **nouveau** fichier propre à US-037 : les types d'événements BC-03 sont dans
`src/Modules/Notifications/Domain/NotificationType.cs` (livré avec US-005). L'incrément US-037 est
**la couverture de test dédiée** :

| Fichier | Changement |
|---|---|
| `src/Modules/Notifications.Tests/Tests/Us037NotifyRequestsTests.cs` | Scénarios Gherkin US-037 (demande reçue, échéance, non-fuite, C2, vide, idempotence) |

Le reste du module (voir `US-005-impl.md`) porte l'implémentation commune.

## Tests

Correspondance critères d'acceptation US-037 ↔ tests (`Us037NotifyRequestsTests`) :

| Scénario US-037 | Niveau | Test |
|---|---|---|
| Notification nominale — demande reçue (Department A) | L2 | « le contributeur autorisé de Department A reçoit demande reçue » + regroupement mission |
| Notification échéance approchante (`RequestDeadlineApproaching`) | L2 | « une notification d'échéance est émise aux contributeurs autorisés de Department A » |
| Non-fuite inter-Department | L2 | « aucun contributeur de Department A ne reçoit la notification de Department B » + « unread = 0 » |
| Aucun contenu sensible ni incitation à sortir (C2) | L2 | « le libellé ne contient pas le contenu C2 » + « pas de lien externe » |
| État Vide | L2 | « aucune notification → centre vide » |
| Idempotence (exactly-once) au rejeu d'un événement BC-03 | L2 | « Appended » puis « AlreadyNotified » + « une seule notification persistée » |

| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 (.NET) | `dotnet run --project src/Modules/Notifications.Tests -c Release` | **42 PASS / 0 FAIL** (dont US-037, exécuté 2026-07-02) |

## Sécurité

- **Autorisation (filtrage serveur RÉEL)** : la distribution s'appuie sur le PermissionScope réel de
  BC-08 ; jamais de fuite vers une autre Department (test négatif dédié).
- **Validation des entrées** : le libellé est **généré par le système** (type canonique du catalogue
  fermé + référence de mission) — jamais issu d'une entrée utilisateur brute ; aucune interpolation de
  contenu métier dans le libellé.
- **Classification (SEC-REQ-25)** : aucun contenu C2/C3 dans le libellé ; aucune incitation à sortir de
  l'outil (pas de lien externe) — DEC-0015 plateforme uniquement.
- **Traçabilité** : émission idempotente (clé déterministe) ; lecture/accusé traçables (corrélables au
  journal d'audit BC-10 par la clé, sans duplication de contenu — R-NOT-01).
- **Abuse case** : test négatif « demande de Department B invisible pour Department A » (aucun libellé,
  aucun compteur).

## Risques et limites

- **Couplage BC-03 à réaliser au câblage** : BC-03 doit invoquer `EmitNotificationCommand` depuis ses
  événements/outbox avec une **clé d'idempotence déterministe** et le **bon `OwnerDepartment`**. Point
  d'intégration remonté (profil architecte-technique) — à confirmer avec la lane BC-03 à la consolidation.
- **Mapping événement → type** validé côté BC-09 ; la **fidélité sémantique** (quel événement BC-03 →
  quel type) doit être confirmée avec @architecte-metier / la lane BC-03.
- Autres limites (migration EF, front non exécuté, profil provider) : communes à US-005 (voir `US-005-impl.md`).
