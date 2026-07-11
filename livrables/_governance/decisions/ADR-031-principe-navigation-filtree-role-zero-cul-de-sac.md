# ADR-031 : Principe « aucun point d'entrée UI ne mène à un refus » (navigation filtrée par rôle)

## Status
Accepted

> **Ratifiée (Accepted) par le porteur / Chef de projet le 2026-07-07** (revue des parcours utilisateurs).
> Pose un **principe transverse** (correction d'un défaut, violation R5) qui contraint chaque
> écran/point d'entrée. Proposée par @po (revue des parcours 2026-07, Sujet 2), ratifiée par arbitrage
> humain avec @architecte-technique / @security-architect en support. Encadre US-008.

## Context

Constat sur `src/web/src/app/AppShell.tsx` (l.48-53) : la section « Collaboration » de la SideNav expose
« Request Centre » (`/request-centre`, destiné à P04) et « Suivi des demandes » (`/suivi-demandes`,
réservé DataDoc P03/P05) à **tous** les profils. Seuls `/audit` (`auditOnly`, ADR-022) et
`/administration` (`adminOnly`, R-ACC-06) sont filtrés. Résultat : un P01/P02/P06 qui clique atterrit sur
un mur « …ne donne pas accès… le serveur reste l'autorité ».

Cela **viole la règle R5** de `.claude/rules/ui-frontend-quality.md` (masquer les actions non permises,
ne pas les afficher-puis-refuser) et dégrade l'expérience (culs-de-sac). Le filtrage actuel est **ad hoc**
(drapeaux par item) au lieu d'être **systématique** (dérivé de l'autorisation par rôle).

## Decision

Adopter le principe transverse : **aucun point d'entrée de l'UI (item de navigation, raccourci d'accueil,
CTA, lien inter-écrans) ne conduit un rôle vers un écran/route qu'il n'a pas le droit d'ouvrir.**

1. Une **table d'accès rôle → route** (projection de l'autorisation serveur, US-003) devient la source de
   vérité de la **visibilité UI**. Un item non ouvert au rôle courant est **non rendu** (masqué), pas
   grisé-puis-refusé (R-ACC-06 / R5), sauf cas « disabled + explication » explicitement requis.
2. Le **serveur reste l'autorité** (défense en profondeur) : un accès direct (URL) à une route non
   autorisée renvoie toujours un **refus (403) + redirection/écran sûr**, sans divulgation d'existence,
   et est journalisé (US-003/US-004).
3. Un **audit de tous les CTA/raccourcis/liens** garantit **zéro cul-de-sac**.
4. Mise en œuvre portée par **US-008** (remplace les drapeaux `adminOnly`/`auditOnly` par un filtrage
   par rôle généralisé) ; les raccourcis d'accueil (US-006) et la file de tâches (US-007) respectent le
   même filtre.

## Alternatives Considered

- **Statu quo (mur serveur affiché après clic)** : rejeté — viole R5, produit des culs-de-sac, dégrade
  la confiance.
- **Griser (disabled) les items non permis** : rejeté par défaut — révèle l'existence de rubriques
  réservées (fuite) et reste un cul-de-sac ; réservé aux cas explicitement justifiés.
- **Filtrage ad hoc item par item (drapeaux)** : rejeté — non systématique, source de régressions
  (le défaut actuel en est la preuve).

## Consequences

- **+** Fin des culs-de-sac ; conformité R5 ; moindre privilège lisible à la couche UI ; pas de fuite
  d'existence de rubriques réservées.
- **+** Cohérence UI ⇄ serveur vérifiable (item visible ⇒ route autorisée).
- **−** Nécessite d'exposer/maintenir la table d'accès rôle → route et de la garder synchronisée avec
  l'autorisation serveur (impact @architecte-technique / @developpeur).
- **−** L'autorisation serveur (US-003) reste **obligatoire** : le masquage UI ne la remplace jamais
  (défense en profondeur).

## Impacted Agents

- @sponsor / Chef de projet : ratifier le principe.
- @architecte-technique : exposer/valider la table d'accès rôle → route comme projection de US-003.
- @developpeur : implémenter le filtrage généralisé + redirection sûre (US-008).
- @security-architect : confirmer la défense en profondeur (masquage UI + garde serveur) et l'absence de fuite d'existence.
- @qa / @ui-designer : vérifier zéro cul-de-sac sur tous les points d'entrée.
