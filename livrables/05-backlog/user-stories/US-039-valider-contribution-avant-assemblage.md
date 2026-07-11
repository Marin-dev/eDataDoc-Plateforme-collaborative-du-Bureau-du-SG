# US-039 : Valider une contribution reçue avant assemblage (porte de révision #1)

**Epic**: EPIC-03 — Demandes d'inputs & Contributions
**Feature**: F03.2 — Request Centre & contribution (Department)
**Persona**: P03 — DSG/Advisor (DataDoc, décide) ; P05 — Support/Coordinator (suivi/relance seulement) ; P04 — Contributeur (destinataire du renvoi)
**Bounded Context**: BC-03 — Demandes d'inputs & Contributions
**Aggregate(s) touchés**: DraftDocument, Contribution
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

> **Origine** : Revue des parcours utilisateurs (2026-07) — Sujet 4, **Porte #1 « Révision AVANT
> assemblage »**. **US NOUVELLE** qui **COMPLÈTE US-034** (renvoyer une contribution pour révision)
> et **US-040** (consolider les contributions reçues). US-034 fournit la branche *RENVOYER* ; US-039
> ajoute la branche *VALIDER* et pose la règle bloquante : **seules les contributions validées passent
> à l'assemblage**. Traçabilité intake : révision avant assemblage **explicite** dans l'intake
> (`Input client/09_exigences_fonctionnelles_exprimees.md:29` — « Send input(s) back to revision »).
> Ownership validé par l'humain : P03 décide (valide/renvoie), **P05 en suivi/relance seulement**.

## User Story
En tant que DSG/Advisor (DataDoc),
je veux relire chaque contribution reçue et la valider (ou la renvoyer pour révision avec commentaire),
afin que seules les contributions que j'ai validées puissent entrer dans l'assemblage du document.

## Contexte
Chaque contribution soumise par un Department (P04) passe une **porte de révision** tenue par le
DataDoc (P03) avant l'assemblage : soit **validée** (elle devient sélectionnable pour la consolidation,
US-040/US-041), soit **renvoyée** au contributeur avec un commentaire (branche US-034, transition
`Submitted → Pending`). Tant qu'une contribution n'est pas validée, elle n'est **pas** sélectionnable
pour l'assemblage. **P05 (Support/Coordinator)** n'a pas ce pouvoir de décision : son rôle est le
**suivi et la relance** (il voit l'état de révision, il peut relancer, il ne valide/renvoie pas).
Le statut de révision est visible côté contributeur (transparence, RUX2). Bilingue : libellés FR,
entités canoniques EN (Draft Document, Contribution, Draft Status).

## Invariants / règles métier
- Une contribution ne devient **sélectionnable pour l'assemblage** (R-CON-03, US-040) qu'après **validation** par un DataDoc habilité.
- La validation n'est possible que depuis `DraftStatus = Submitted` ; elle est **exclusive** de la branche renvoi (US-034).
- Le renvoi (US-034) et la validation sont les deux seules issues de la porte #1 ; toute contribution non encore décidée reste « en attente de révision » et non sélectionnable.
- **P05 n'a pas le droit de valider ni de renvoyer** : il consulte l'état et peut relancer (US-036/US-037) uniquement.
- La décision (valider/renvoyer + auteur + horodatage + éventuel commentaire) est tracée.

## Exigences non fonctionnelles
- États : **Chargement** (décision en cours), **Vide** (aucune contribution à réviser), **Erreur** (transition invalide), **Succès** (contribution validée → sélectionnable ; ou renvoyée → US-034).
- Le contributeur perçoit clairement le résultat (validée / renvoyée avec commentaire).
- Accessibilité : statut de révision jamais signalé par la couleur seule ; actions opérables au clavier.

## Exigences sécurité
- **Autorisation attendue** : seul un DataDoc habilité sur la mission peut valider/renvoyer (contrôle serveur réel, 403 sinon) ; **P05 et P04 ne peuvent pas décider**.
- **Validation des entrées** : le commentaire de renvoi (branche US-034) est validé/échappé côté serveur ; la validation ne porte aucune saisie libre à risque.
- **Journalisation/audit** : décision tracée en append-only (qui / quand / quelle contribution / issue validée|renvoyée / commentaire éventuel).
- **Manipulation selon classification** : la décision ne change pas le niveau de classification de la contribution.
- **Abuse case** : un contributeur (P04) ou un Support (P05) tente de valider/renvoyer une contribution → refus serveur + journalisation ; forcer la sélection d'une contribution non validée pour l'assemblage → refus (R-CON-03).

## Découpage Back / Front
- **Back** : transition de porte #1 sur `DraftDocument`/`Contribution` : **valider** (depuis `Submitted` → contribution marquée sélectionnable pour l'assemblage) ou **renvoyer** (US-034, `Submitted → Pending`) ; garantir qu'une contribution non validée n'est **jamais** sélectionnable (R-CON-03, cohérent US-040) ; autorisation serveur rôle DataDoc de la mission (403 pour P04/P05) ; journal append-only de la décision ; conservation du niveau de classification.
- **Front** : écran `02-ui/ecrans/request-centre-department.md` (côté DataDoc : action « Valider » / « Renvoyer pour révision » + commentaire ; côté contributeur : résultat visible) ; pour P05 : vue en **lecture/relance** (actions de décision **non rendues** — R-ACC-06/R5) ; états **Chargement**, **Vide** (rien à réviser), **Erreur** (transition invalide), **Permission refusée** (P04/P05 tentant la décision), **Succès** ; composants `02-ui/ui-kit/` (badge de statut de révision, boutons, champ commentaire).

## Critères d'acceptation
```gherkin
Scenario: [serveur] Validation nominale d'une contribution soumise
Given une contribution de Department A est en Draft Status = Submitted
And je suis DataDoc habilité sur la mission
When je valide la contribution
Then la contribution devient sélectionnable pour l'assemblage (R-CON-03)
And le résultat "validée" est visible par le contributeur
And la décision est journalisée (moi / horodatage serveur / contribution)

Scenario: [serveur] Une contribution non validée n'est pas assemblable
Given une contribution en Draft Status = Submitted non encore validée
When une sélection pour assemblage est tentée (US-040/US-041)
Then le serveur refuse la sélection tant que la contribution n'est pas validée

Scenario: [front] P05 ne peut pas décider — suivi/relance seulement
Given je suis P05 (Support/Coordinator)
When j'ouvre la contribution en attente de révision
Then les actions "Valider" / "Renvoyer" ne me sont pas proposées
And je peux consulter l'état et relancer (US-036/US-037)

Scenario: [serveur] Abuse — un contributeur tente de valider
Given je suis P04 (contributeur, non DataDoc)
When je tente de valider une contribution
Then l'action est refusée côté serveur (403)
And la tentative est journalisée

Scenario: [front] Renvoi depuis la porte #1 (branche US-034)
Given une contribution en Draft Status = Submitted
And je suis DataDoc habilité
When je choisis "Renvoyer pour révision" avec un commentaire
Then le comportement de US-034 s'applique (Submitted → Pending, commentaire visible)
And la contribution reste non sélectionnable pour l'assemblage
```

## Hors périmètre
- Édition du contenu de la contribution par le DataDoc (post-MVP).
- Fils de discussion/commentaires multiples (post-MVP ; renvoi US-034 hors périmètre).
- Révision de la version consolidée (porte #2) — portée par US-050/US-051/US-054.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md ; intake `Input client/09_exigences_fonctionnelles_exprimees.md:29`
- Journey: livrables/02-ux/user-journeys.md (parcours 2/3)
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/request-centre-department.md ; livrables/02-ui/ecrans/consolidation-assemblage-document.md (aval assemblage)
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-03/BC-04) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-15 ; cloisonnement)
- US liées: US-034 (renvoyer — complétée), US-040 (consolider — complétée : sélectabilité conditionnée à la validation), US-041 (assembler)
```
