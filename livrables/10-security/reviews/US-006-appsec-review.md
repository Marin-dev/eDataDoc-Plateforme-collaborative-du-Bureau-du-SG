# AppSec Review - US-006

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-07
**Project**: eDataDoc
**Status**: PASS

Accueil-cockpit rôle-aware (responsabilités front-mappées statiques + raccourcis/CTA filtrés par la
table d'accès). Enjeu : pas de contenu confidentiel exposé, raccourcis pointant seulement des routes
autorisées.

## Evidence Reviewed

- `livrables/06-dev/vertical-slices/US-006-impl.md`
- `src/web/modules/home/{homeContent.ts, HomeDashboard.tsx}` (bloc rôle + filtrage)
- Réutilise : `src/web/src/app/routeAccess.ts` (verrouillé sur `RouteAccessMap` serveur, US-008) ; file « Mes tâches » (cloisonnement serveur, US-007)
- Tests : vitest 288/288 (+6 SSR US-006), e2e `accueil-cockpit-us006` 2/2

## Findings

| Severity | Finding | Evidence | Recommendation |
|---|---|---|---|
| — (conforme) | Bloc « responsabilités » = **texte statique** dérivé de `personas.md` — aucune donnée de portée (`PermissionScope`), aucun Department, aucun contenu C2/C3, aucun compteur de rubrique hors portée | `homeContent.ts` `HomeRoleContent` ; impl §Back (front-only justifié) | Aucune — pas de surface de fuite |
| — (conforme) | CTA + raccourcis = **sous-ensemble strict** des routes ouvertes au rôle via `isRouteAllowed` (miroir `routeAccess.ts`), **verrouillé sur la table serveur** par le lock de concordance (US-008) — aucune dérive front⇄serveur possible sans casser un test | `homeRoleContentForPersona` ; `routeAccess.concordance.test.ts` | Aucune — conforme R-ACC-06 / R5 |
| — (conforme) | Correction d'un **cul-de-sac latent** : ancien état Vide pointait « Knowledge Centre » **en dur** (route refusée P04/P06) ; remplacé par les raccourcis filtrés du rôle (sortie toujours autorisée) — **réduit** une dette R5 | `HomeDashboard.tsx` ; impl §Front | Aucune — amélioration nette |
| — (conforme) | Code de rôle issu de `ProfileContext` (cookie `x-sim-profile` résolu **serveur**) ; repli fail-safe P03 pour code inconnu ; aucune saisie utilisateur | impl §Sécurité | Aucune — pas de vecteur d'entrée |
| Info | Le développeur signale : si un futur champ du bloc rôle devenait **dynamique** (ex. Department d'appartenance), il devrait être **résolu serveur** — hors périmètre MVP | impl §Risques | Point de vigilance conservé pour toute évolution (voir Residual Risks) |

## Security Tests Reviewed

- **e2e** : P02 et P04 n'obtiennent **aucun** raccourci/CTA vers une rubrique réservée (Suivi des demandes / Request Centre / Administration / Journal d'audit selon le rôle) — abuse case couvert.
- **SSR** : responsabilités distinctes P02/P03/P04, montage synchrone pendant le chargement de la file, raccourcis filtrés sans route interdite.
- File « Mes tâches » : titres C2/C3 anonymisés (hérité US-002/007), cloisonnement serveur inchangé.

## Residual Risks

- **Contenu de responsabilités statique** : aucun risque actif. **Watch** : toute future dépendance à la portée réelle d'un profil doit être résolue serveur (ne pas front-mapper une donnée de portée). Pas d'ouverture de risque au registre (front-only, non sensible aujourd'hui).

## Decision

**PASS.** Le cockpit n'expose que du texte de description statique non sensible ; la seule dimension à
enjeu (CTA/raccourcis ne pointant que des routes autorisées) est filtrée via un miroir **verrouillé sur
la table serveur**, et le cloisonnement des tâches reste serveur. La correction du cul-de-sac Knowledge
Centre réduit une dette R5. Aucune faille active.
