# Journal - @architecte-technique

**Agent**: @architecte-technique
**Projet**: eDataDoc — Plateforme collaborative du Bureau du SG

## Contexte synthétisé

- Cadrage G0 : **build** d'une plateforme moderne sur **Azure**, connectée à **SharePoint/M365**,
  **aucune donnée ne sort** de cet écosystème. Auth MVP **simulée par profil** (IdP réel post-MVP).
  Recherche MVP **légère, non-IA** (techno **déléguée** à l'architecte). Sign-off **intégré**.
- Échelle **moyenne** (~20 Departments, ~200 utilisateurs, > 1000 missions/an). Critère directeur :
  **workflow le plus simple possible**.
- Domaine (G2) : **10 Bounded Contexts + M365 externe via ACL**, BC-02 (Mission Orchestration) = hub ;
  invariants critiques (sign-off R-SGN-*, source unique de vérité R-FIN-01, cloisonnement R-ACC-*).
- Front tranché en G2 : **React + `@fluentui/react-components` (Fluent 2)** — DEC-0019, librairie approuvée.

## Décisions structurantes prises (G3)

- **ADR-001** : monolithe modulaire (1 module = 1 BC), pas de microservices — cohérent simplicité + échelle.
- **ADR-002** : back-end **ASP.NET Core / .NET 8** (intégration OpenXML + Graph + Azure) — *plateforme validée*.
- **ADR-004** : persistance **Azure SQL + EF Core**, contenu documentaire dans M365 (pas en base).
- **ADR-005** : intégration M365 via **Microsoft Graph** derrière un **ACL** (`M365Gateway`), least-privilege.
- **ADR-006** : assemblage Word via **OpenXML SDK** (réutilise l'existant).
- **ADR-007** : recherche MVP = **full-text Azure SQL** sur read model (le plus léger) — *délégation reportée dans resolutions.json*.
- **ADR-008** : **événements de domaine in-process + outbox**, pas de bus externe au MVP.
- **ADR-009** : API **REST/OpenAPI 3.1** versionnée, client TS généré.
- **ADR-010** : auth **simulée MVP → Entra ID post-MVP** ; **autorisation serveur réelle dès le MVP** (non négociable, HM3).
- **ADR-011** : hébergement Azure (App Service, Key Vault + Managed Identity, Application Insights).

## Points d'attention

- **RT-01 ACL M365** = frontière de confiance la plus risquée → priorité threat model @security-architect.
- **RT-02** fuite via recherche : filtrage par droits **dans la requête** (jamais côté client).
- **RT-03** perte d'audit/notif async : **outbox** + idempotence.
- **RT-04** contournement d'autorisation : autorisation serveur réelle dès le MVP.
- Migration legacy (eShare/SharePoint 2010) **hors MVP**, cadrage dédié à planifier (RT-08).

## Items humains — RÉSOLUS (protocole G3)

- **Autorisations de librairies** : toutes accordées (politique librairies plateforme) — EF Core,
  Microsoft.Graph, DocumentFormat.OpenXml, Microsoft.Identity.Web, Microsoft.ApplicationInsights,
  Vite, MediatR. Plateforme .NET 8/ASP.NET Core validée en conséquence. → Tous les ADR passés en **Accepted**.
- **d-search** : recherche léguée (g0-q8) résolue en **full-text Azure SQL** (`resolutions.json`).
- **Sécurité (via @security-architect)** : DEC-0022 (RGPD + rétention 10 ans/3 ans),
  DEC-0023 (clés Microsoft au MVP), Q-0024 (4 niveaux) intégrées aux NFR conformité/chiffrement.

## Attente / dépendances

- Toutes les décisions et autorisations G3 sont **closes** ; livrables passés en **Accepted**.
- Convergence G3 avec **@security-architect** réalisée ; **gate G3 rédigé** (PASS).
- Confirmation indépendante recommandée par **@architecture-reviewer** avant engagement du backlog (G4).

## Interventions

| Date | Type | Résumé | Fichiers |
|---|---|---|---|
| 2026-07-02 | production-architecture-technique-G3 | Production des 4 livrables d'architecture technique + 11 ADR + items humains (autorisations librairies, recherche déléguée) | `04-architecture-technique/*.md`, `agent-io/pending-input-g3-tech.json`, `agent-io/resolutions.json` |
| 2026-07-02 | integration-arbitrages-G3 | Toutes les librairies approuvées → ADR-001..011 en Accepted ; livrables techniques en Accepted ; conformité/chiffrement (DEC-0022/0023) intégrés aux NFR ; gate G3 rédigé (PASS) | `04-architecture-technique/*.md`, `_governance/gates/G3-architecture-security-ready.md` |
