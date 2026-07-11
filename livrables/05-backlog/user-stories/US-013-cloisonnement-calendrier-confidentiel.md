# US-013 : Cloisonner le calendrier interne/confidentiel du SG

**Epic**: EPIC-01 — Planification & Décision d'engagement
**Feature**: F01.1 — Calendrier des missions
**Persona**: P02 — SGM (groupe restreint) vs autres profils (P03, P05, P06)
**Bounded Context**: BC-01 — Planning & Calendar / BC-08 — Access & Confidentiality
**Aggregate(s) touchés**: Engagement, AccessProfile
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Back-only

## User Story
En tant que responsable de la confidentialité de l'agenda du Secrétaire Général, je veux garantir que le calendrier interne/confidentiel n'est visible que du groupe restreint (P02) et qu'aucun engagement C2/C3 n'apparaît via la recherche pour un non-P02, afin d'éviter toute fuite d'existence d'un engagement sensible.

## Contexte
Cette US durcit le cloisonnement introduit en US-010 et couvre le vecteur recherche. Le calendrier interne/confidentiel du SG (engagements C2/C3) ne doit apparaître ni dans la vue calendrier ni dans les résultats de recherche pour un profil non habilité. Le masquage est un non-rendu (l'élément n'est pas envoyé au client), pas un grisage. En UI, un seul mot est exposé : « Mission » (entité canonique EN : Engagement ; AccessProfile pour le profil d'accès). Écran de référence : `calendrier-missions.md`.

## Invariants / règles métier
- R-ENG-03 : un engagement classé C2/C3 relève du périmètre interne/confidentiel et n'est accessible qu'au groupe restreint P02.
- R-ACC-01 : public -> staff ; interne -> restreint.
- R-ACC-02 : la décision d'accès est portée par l'AccessProfile serveur de l'utilisateur, pas par le client.

## Exigences non fonctionnelles
- Test négatif systématique par profil (P03, P05, P06 vs P02) exécutable par @qa sans deviner le résultat attendu.
- Latence de recherche : réponse filtrée sans dégradation notable perçue par l'utilisateur habilité.
- Accessibilité : état Vide de recherche explicite, sans divulguer qu'un résultat masqué existe.

## Exigences sécurité
- Autorisation : SEC-REQ-08 — un rôle non-P02 ne voit pas les engagements confidentiels C2/C3 (calendrier et recherche).
- Validation des entrées : la requête de recherche est bornée et échappée ; pas d'injection dans le filtre serveur.
- Journalisation/audit : accès et tentatives d'accès au périmètre confidentiel journalisés (qui, quand, requête).
- Manipulation selon classification : le filtrage s'applique à la source (requête serveur), la classification C2/C3 conditionne l'inclusion dans tout résultat.
- SEC-REQ-10 : pas de fuite via la recherche (nombre de résultats, pagination, suggestions incluses).
- Abuse case : AB-06 — un non-P02 lance une recherche qui matcherait un engagement C2/C3 -> aucun résultat, aucune fuite d'existence (ni compteur, ni suggestion, ni écart de temps de réponse exploitable).

## Découpage Back / Front
- **Back** : garde serveur de cloisonnement — filtrage à la source (calendrier et recherche) selon l'AccessProfile serveur (R-ACC-02), non-rendu des engagements C2/C3 pour un non-P02 (R-ENG-03, R-ACC-01, SEC-REQ-08) ; pas de fuite via la recherche — ni résultat, ni compteur, ni suggestion, ni écart de temps exploitable (SEC-REQ-10, AB-06) ; requête de recherche bornée et échappée (pas d'injection) ; le serveur ignore tout paramètre client de « niveau d'accès » ; journalisation des accès et tentatives d'accès au périmètre confidentiel.
- **Front** : N/A (Back-only). *(L'écran calendrier et son état Vide de recherche relèvent de US-010 ; cette US ne livre que la garde serveur.)*

## Critères d'acceptation
```gherkin
Scenario: [serveur] Le groupe restreint voit le périmètre confidentiel
Given je suis authentifié avec le profil P02 (groupe restreint)
And un engagement classé C3 existe
When je consulte le calendrier interne et que je recherche cet engagement
Then l'engagement C3 est visible dans le calendrier et retourné par la recherche

Scenario: [serveur] Cloisonnement calendrier - non-P02
Given je suis authentifié avec le profil P03 (ou P05, ou P06)
And un engagement classé C2 existe
When je consulte le calendrier
Then l'engagement C2 n'est pas rendu et n'est pas présent dans la réponse serveur

Scenario: [serveur] Abuse AB-06 - recherche ne fuit pas un engagement confidentiel (SEC-REQ-10)
Given je suis authentifié avec le profil P05
And un engagement classé C3 dont le titre correspond au terme recherché existe
When je lance une recherche avec ce terme
Then aucun résultat correspondant à l'engagement C3 n'est retourné
And aucun compteur, suggestion ou indice ne révèle l'existence de cet engagement

Scenario: [serveur] Décision d'accès portée par le serveur (R-ACC-02)
Given un client tente de forcer un paramètre "niveau d'accès" côté requête
When la requête atteint le serveur avec le profil P05
Then le serveur ignore le paramètre client et applique l'AccessProfile réel
And les engagements C2/C3 restent masqués

Scenario: [serveur] État Vide de recherche sans fuite
Given je suis authentifié avec le profil P05
And ma recherche ne correspond qu'à des engagements confidentiels que je ne suis pas habilité à voir
When je lance la recherche
Then un état Vide "aucun résultat" est affiché, identique à une absence réelle de résultat
```

## Hors périmètre
- Niveaux de confidentialité plus fins que public/interne (post-MVP).
- Cloisonnement basé sur des groupes ad hoc au-delà du groupe restreint P02 (post-MVP).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/calendrier-missions.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-01, BC-08) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-08, SEC-REQ-10)
