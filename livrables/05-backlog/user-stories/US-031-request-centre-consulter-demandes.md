# US-031 : Consulter mes demandes reçues dans le Request Centre

**Epic**: EPIC-03 — Demandes d'inputs & Contributions
**Feature**: F03.2 — Réception et contribution côté Department
**Persona**: P04 — Contributeur Department (DEPT)
**Bounded Context**: BC-03 — Demandes d'inputs & Contributions / BC-08 — Accès & Cloisonnement
**Aggregate(s) touchés**: InputRequest (miroir), Request Centre (read model)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant que contributeur Department, je veux voir dans mon Request Centre uniquement les demandes reçues par ma Direction, afin de savoir quoi produire et pour quand, sans avoir à trier des e-mails.

## Contexte
Le contributeur Department est un utilisateur occasionnel à tolérance zéro complexité. Le Request Centre (Centre des demandes) est un read model qui présente, pour la Department de l'utilisateur, la liste de ses demandes reçues : statut (DraftStatus), échéance (SendBy) et lien vers la Draft Zone (Zone de travail) pour contribuer. Le contributeur ne voit strictement que les demandes adressées à sa propre Department. Bilingue : libellés FR, entités canoniques EN en tooltip/aria-label (Request Centre, Input Request, Draft Zone, Draft Status, Department). Objectif : « workflow le plus simple possible ».

## Invariants / règles métier
- R-ACC-03 : une Department ne peut consulter que les InputRequest/Drafts qui lui sont adressés.
- R-INP-06 : aucune demande d'une autre Department n'est visible, ni listable, ni recherchable par un contributeur.
- Le statut et l'échéance affichés dérivent de l'état réel du DraftDocument (source de vérité BC-03).

## Exigences non fonctionnelles
- Latence de lecture : p95 < 1,5 s pour l'affichage de la liste.
- États obligatoires : Vide (message guidant « Aucune demande reçue pour le moment », avec explication du prochain point d'entrée), Erreur (avec possibilité de réessayer), Permission refusée (message neutre, sans fuite d'existence de demandes d'autres Departments).
- Lisibilité sans formation ; tri par échéance par défaut.

## Exigences sécurité
- Autorisation : filtrage serveur RÉEL par Department de l'utilisateur ; jamais de filtrage uniquement côté client.
- Cloisonnement : SEC-REQ-06 — l'appartenance de l'utilisateur à sa Department détermine la portée des données retournées.
- Validation des entrées : paramètres de recherche/filtre validés côté serveur ; un identifiant de demande hors périmètre ne renvoie rien.
- Journalisation/audit : accès à une demande tracé (qui, quand, quelle InputRequest).
- Classification : les demandes affichées portent leur niveau (C1..C3) ; aucun contenu C2/C3 d'une autre Department ne peut apparaître.
- Abuse case AB-01 : un contributeur de Department A tente de consulter une demande adressée à Department B (via recherche par mot-clé/identifiant) ; la demande n'apparaît nulle part et l'accès est refusé, sans indiquer que la demande existe.

## Découpage Back / Front
- **Back** : read model Request Centre filtré serveur par Department de l'AccessProfile (R-ACC-03, R-INP-06, SEC-REQ-06) ; statut/échéance dérivés de l'état réel du DraftDocument ; validation des paramètres de filtre/recherche ; un identifiant hors périmètre ne renvoie rien (AB-01) ; journalisation d'accès ; respect de la classification (aucun C2/C3 d'une autre Department).
- **Front** : écran `02-ui/ecrans/request-centre-department.md` (liste des demandes reçues, lien vers Draft Zone) ; états **Chargement** (skeleton liste), **Vide** (« Aucune demande reçue », sans fuite d'existence), **Erreur** (avec action « Réessayer »), **Permission refusée** (message neutre, sans révéler d'existence) ; composants du `02-ui/ui-kit/` (table/liste, badges de statut, lien).

## Critères d'acceptation
```gherkin
Scenario: [serveur] Consultation nominale de mes demandes reçues
Given je suis authentifié comme contributeur de Department A
And des demandes ont été adressées à Department A et à Department B
When j'ouvre mon Request Centre
Then je vois uniquement les demandes adressées à Department A
And chaque ligne affiche le statut (Draft Status), l'échéance (SendBy) et un lien vers la Draft Zone
And aucune demande de Department B n'apparaît

Scenario: [front] État Vide - aucune demande reçue
Given je suis contributeur de Department A
And aucune demande n'est adressée à Department A
When j'ouvre mon Request Centre
Then un état vide guidant s'affiche indiquant qu'aucune demande n'est reçue
And aucune information sur d'autres Departments n'est exposée

Scenario: [serveur] Abuse AB-01 - tentative de voir une demande d'une autre Department par recherche
Given je suis contributeur de Department A
And une demande D existe pour Department B
When je recherche la demande D par mot-clé ou identifiant
Then aucun résultat n'est retourné
And rien n'indique que la demande D existe

Scenario: [front] État Erreur - échec de chargement
Given le service de lecture est temporairement indisponible
When j'ouvre mon Request Centre
Then un état d'erreur s'affiche avec une action "Réessayer"
And aucune donnée partielle d'une autre Department n'est affichée

Scenario: [front] Permission refusée
Given mon compte n'est rattaché à aucune Department active
When j'ouvre mon Request Centre
Then un message de permission refusée neutre s'affiche
And aucune existence de demande n'est révélée
```

## Hors périmètre
- Notifications e-mail (notifications plateforme uniquement, DEC-0015).
- Vue transverse multi-Department (réservée aux rôles DataDoc/Coordinator).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md (parcours 2)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/request-centre-department.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-03) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-06)
