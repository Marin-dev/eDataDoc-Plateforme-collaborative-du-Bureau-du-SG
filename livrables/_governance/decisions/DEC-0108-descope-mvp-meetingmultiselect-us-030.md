# DEC-0108 : Descope MVP du MeetingMultiSelect optionnel de la création de demande (US-030)

## Status
Accepted

## Context

L'audit de conformité (R-AUDIT-09) relève que l'écran « Créer une demande d'inputs »
(US-030) ne câble pas le champ **optionnel** `meetingRef` : la spec
`creer-demande-input.md:23,38` prévoit un **MeetingMultiSelect** permettant de lier la
demande à 1..n `Meeting` de la mission.

La sous-vague de remédiation P2-A a implémenté les 3 autres manques d'US-030 (défauts
intelligents, DepartmentMultiSelect avec recherche, « Enregistrer comme brouillon » +
persistance serveur). Le MeetingMultiSelect reste le seul non livré.

Le blocage est structurel, pas cosmétique : **il n'existe aucune surface de lecture des
`Meeting` d'une mission**. Les réunions sont un concept de BC-01 (`Engagement.Meetings`),
exposé en écriture (`POST /engagements/{id}/meetings`) mais **jamais en lecture liste** ;
l'espace mission (BC-02) n'expose qu'un `meetingCount`. Câbler le MeetingMultiSelect
imposerait donc de créer un nouvel endpoint de lecture cross-BC (BC-01/BC-02) et sa
projection — un travail transverse disproportionné pour un champ **facultatif** de
confort, hors du cœur du parcours (créer/dispatcher une demande d'inputs).

## Decision

Le **MeetingMultiSelect optionnel d'US-030 est descopé du MVP** et reporté post-MVP.

- Le champ `meetingRef` reste présent dans le contrat (`CreateInputRequestCommand`,
  `CreateInputRequestPayload`) et est correctement transmis s'il est fourni — aucune
  régression de modèle.
- Le formulaire n'affiche pas de sélecteur de réunions au MVP.
- Les 3 autres exigences front d'US-030 (défauts intelligents, DepartmentMultiSelect avec
  recherche, brouillon serveur) SONT livrées dans la sous-vague P2-A.

## Alternatives Considered

1. **Implémenter maintenant** (endpoint de lecture des réunions d'une mission + gateway
   cross-BC + MeetingMultiSelect front). Écarté : disproportionné pour un champ optionnel ;
   introduit une dépendance de lecture BC-01/BC-02 non prévue au découpage, à concevoir
   proprement (cloisonnement, projection) plutôt qu'à improviser dans une vague de correctif.
2. **Fabriquer une liste de réunions factice côté front.** Écarté : donnée non réelle,
   cul-de-sac trompeur, contraire à R2/R5.

## Consequences

- US-030 reste **`Partiel`** sur ce point précis ; R-AUDIT-09 demeure `open` (le descope
  est désormais arbitré, plus enfoui en prose).
- Post-MVP : exposer une lecture liste des `Meeting` d'une mission (BC-01 → BC-02),
  puis câbler le MeetingMultiSelect + `meetingRef`. À router à `@architecte-technique`
  (contrat de lecture cross-BC) puis `@developpeur`.
- La spec `02-ui/ecrans/creer-demande-input.md` doit signaler ce champ comme post-MVP.

## Impacted Agents

- @po (accepte le descope d'un champ optionnel du MVP).
- @architecte-technique (futur contrat de lecture des réunions d'une mission).
- @developpeur (implémentation post-MVP).
- @qa (ne teste pas le MeetingMultiSelect au MVP).
