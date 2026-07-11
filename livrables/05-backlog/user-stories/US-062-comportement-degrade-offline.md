# US-062 : Comportement dégradé acceptable en connexion instable

**Epic**: EPIC-06 — Livraison & Consultation SG
**Feature**: F06.1 — Consultation mobile fiable des matériaux de mission
**Persona**: P01 — SGL (consommateur mobile)
**Bounded Context**: BC-02 — Mission Package
**Aggregate(s) touchés**: MissionPackage (lecture seule)
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: S
**Portée technique**: Full-stack

## User Story
En tant que P01 — SGL, je veux un comportement dégradé acceptable lorsque ma connexion est instable, afin de comprendre l'état de l'application et de reprendre ma consultation sans me retrouver dans un cul-de-sac (RUX5).

## Contexte
Le SGL consulte en déplacement, dans des conditions réseau variables. Au MVP, l'approche est best-effort : un état Offline explicite, un message clair et une reprise à la reconnexion. Le mode hors-ligne réel (cache complet, synchronisation) est à arbitrer avec `@architecte-technique` en G3 et reste hors périmètre MVP.

## Invariants / règles métier
- Aucun invariant métier propre : cette US porte sur la résilience de la consultation en lecture.

## Exigences non fonctionnelles
- État Offline explicite avec message clair et action de reprise.
- Aucune impasse (cul-de-sac) : l'utilisateur peut toujours réessayer ou revenir.
- Résilience à l'indisponibilité : dégradation gracieuse plutôt qu'écran blanc ou plantage.
- Respect de `prefers-reduced-motion` sur les indicateurs de reprise.

## Exigences sécurité
- **Autorisation** : à la reprise, l'autorisation est revérifiée côté serveur avant de re-servir tout contenu.
- **Validation** : les données remises en cache lors de la reprise sont revalidées auprès du serveur.
- **Journalisation / audit** : les échecs de récupération et reprises ne journalisent aucune donnée sensible.
- **Classification** : pas de mise en cache locale de contenu C2/C3 non protégé ; le mode dégradé n'expose pas de matériau confidentiel hors ligne.
- Abuse case : un attaquant tente d'exploiter le mode dégradé pour extraire du contenu C2/C3 depuis un cache non protégé -> aucun contenu sensible n'est disponible hors ligne, la reprise repasse par l'autorisation serveur.

## Découpage Back / Front
- **Back** : revérification serveur de l'autorisation à la reprise avant de re-servir tout contenu ; revalidation des données remises en cache auprès du serveur ; garantie qu'aucun contenu C2/C3 non protégé n'est disponible hors ligne ; journalisation des échecs de récupération / reprises sans données sensibles.
- **Front** : écran `02-ui/ecrans/consultation-mobile-sg.md` ; états **Chargement** / **Vide** / **Erreur** (distinct de Offline, avec reprise) / **Permission refusée** / **Offline / dégradé** (message clair, action de reprise, jamais de cul-de-sac, `prefers-reduced-motion`) ; dégradation gracieuse (jamais d'écran blanc ni plantage) ; composants `02-ui/ui-kit/` (bannière d'état, action de reprise).

## Critères d'acceptation
```gherkin
Scenario: [front] Perte de connexion pendant la consultation
Given je consulte une Mission Package autorisée
When ma connexion devient indisponible
Then un état Offline explicite est affiché avec un message clair
And aucun contenu C2/C3 non protégé n'est conservé localement

Scenario: [serveur] Reprise à la reconnexion
Given je suis en état Offline explicite
When la connexion est rétablie
Then une action de reprise est proposée
And à la reprise l'autorisation est revérifiée côté serveur avant affichage

Scenario: [front] Pas de cul-de-sac (abuse de robustesse)
Given une récupération échoue de façon répétée en connexion instable
When je reste sur l'écran
Then je conserve toujours une action pour réessayer ou revenir
And aucun écran blanc ni plantage n'est présenté

Scenario: [front] État Erreur distinct de l'état Offline
Given la connexion est présente mais le serveur répond en erreur
When je tente de consulter
Then un message d'erreur (non Offline) clair est affiché avec reprise

Scenario: [serveur] Pas d'extraction de contenu sensible hors ligne (abuse)
Given une mission classée C3
When je passe hors ligne
Then aucun matériau C3 n'est accessible depuis un cache non protégé
And la reprise repasse par le contrôle d'autorisation serveur
```

## Hors périmètre
- Offline complet et synchronisation bidirectionnelle (post-MVP, à arbitrer avec `@architecte-technique` en G3).
- Cache chiffré local de contenu confidentiel.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/consultation-mobile-sg.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-02) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-13)
