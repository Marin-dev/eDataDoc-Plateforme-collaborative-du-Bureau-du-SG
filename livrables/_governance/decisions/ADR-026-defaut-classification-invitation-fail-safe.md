# ADR-026 : Défaut de classification d'une invitation = fail-safe (le plus restrictif applicable)

## Status
Accepted

## Context

L'audit de conformité spec-vs-build (2026-07-06, R-AUDIT-08) a confirmé un écart de
sécurité sur US-011 « Enregistrer une invitation » : à l'enregistrement, le niveau de
classification par défaut était `PublicInternal` — **le MOINS restrictif** — au domaine
(`RegisterEngagementCommand`), à l'endpoint (`POST /engagements`) et au front
(`RegisterInvitation.tsx`). Or l'US-011 (l.32/36) exige explicitement « par défaut le
plus restrictif applicable proposé ». La note d'implémentation `US-011-impl.md` affirmait
même à tort que ce comportement sûr était déjà en place.

Conséquence : un P05 qui ne touchait pas au champ enregistrait une invitation potentiellement
sensible au niveau le plus exposé (visible du plus grand nombre au calendrier), une
**sous-exposition silencieuse** non corrigeable a posteriori (la fuite a déjà eu lieu).

## Decision

Le défaut de classification devient **FAIL-SAFE = le plus restrictif applicable**,
`ConfidentialityLevel.HighlyConfidential` (C3), de façon cohérente sur les trois plans :

- **Domaine** : `RegisterEngagementCommand.Confidentiality` défaut = `HighlyConfidential`.
- **Endpoint** : `POST /engagements` mappe `body.Confidentiality ?? HighlyConfidential`.
- **Front** : `RegisterInvitation.tsx` pré-sélectionne C3 et affiche un hint invitant P05 à
  n'abaisser le niveau que si l'invitation le permet.

En l'absence de choix explicite, on ne retombe **jamais** sur le moins restrictif. Le
sur-classement est corrigeable à la baisse par une décision **consciente** de P05 ; la
sous-exposition silencieuse ne l'est pas.

## Alternatives Considered

1. **Champ requis sans défaut (choix explicite forcé).** Écarté : plus lourd (placeholder +
   rejet serveur d'un champ manquant sur toute la chaîne), et le spec dit « proposé par
   défaut » — donc un défaut EST attendu. Le fail-safe satisfait la lettre et l'esprit.
2. **Conserver `PublicInternal`.** Écarté : c'est l'écart de sécurité lui-même.

## Consequences

- Toute nouvelle invitation créée sans choix explicite est classée C3 (visible des seuls
  profils habilités). Direction sûre : jamais de sous-exposition.
- Les seeds/démos qui fixent explicitement une classification ne sont pas affectés (valeur
  passée explicitement).
- Test ajouté (`Us011RegisterTests`) : une commande sans classification explicite → C3.
- Note `US-011-impl.md` rectifiée pour refléter le code réel.

## Impacted Agents

- @developpeur (implémentation, ce correctif).
- @appsec-reviewer (revue du défaut fail-safe).
- @qa (rejeu du scénario de défaut).
- @po (visibilité du sur-classement par défaut, ergonomie).
