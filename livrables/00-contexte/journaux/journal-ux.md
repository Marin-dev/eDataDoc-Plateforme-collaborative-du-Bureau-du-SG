# Journal — @ux

## Contexte synthétisé

- Projet eDataDoc (bureau électronique du SG d'AMN_Partners). Critère directeur MVP : « workflow le plus simple possible » (G0 q4).
- Écrans UI sous `02-ui/ecrans/` ; règles de qualité front `ui-frontend-quality.md` (R1–R7), dont **R5 : source de vérité unique**.

## Interventions

| Date | Objet | Fichiers |
|---|---|---|
| 2026-07-04 | **DEC-0107** — Intégration de l'arbitrage humain sur les 3 écrans NOUVEAUX de l'export Stitch (`analyses-reporting`, `parametres-profil`, `parametres-securite`). Décision : **Différer (post-MVP)** — hors périmètre MVP, specs/prototypes conservés comme graine, aucun dev au MVP. Specs passées en Status « Différé — Post-MVP » ; `handoff-dev` (inventaire #21–#23 + vague V7) et `perimetre-mvp` (éléments différés) mis à jour ; ADR DEC-0107 complété. Périmètre MVP (E01–E20, 6 parcours) **inchangé**. Tâches `T-REUI-V7`→cancelled, `T-UIG-01`→done, `T-UIG-02/03`→post-MVP ; risques `R-G2-UIG-01`→closed, `R-G2-UIG-02/03`→accepted. **G2 reste PASS** (addendum). | `02-ui/ecrans/{analyses-reporting,parametres-profil,parametres-securite}.md`, `02-ui/handoff-dev.md`, `01-vision/perimetre-mvp.md`, `_governance/decisions/DEC-0107-*.md`, `_governance/gates/G2-domaine-ux-ui-ready.md`, `agent-io/{tasks-developpeur-refonte-ui,tasks-ui-designer-vague-g-support,risks-ui-designer-vague-g-support}.json` |
| 2026-07-04 | **T-012-UX-APERCU** — Concevoir la surface d'aperçu du contenu réel du Knowledge Centre (pré-production, R-G6R-04). Conception : aperçu sûr sans fuite hors droits — rendu **in-app** via M365/Graph (aucun contenu hors plateforme, G0 q8), re-check d'accès BC-08 **refus par défaut** à chaque requête (404 neutre si non autorisé), cloisonnement Department + Confidentiality Level, filigrane + `no-store` + journalisation sur contenu classé, **6 états R2**, en-tête métadonnées + « Réutiliser » indépendants du rendu. R-G6R-04 → `mitigating`. Implémentation routée @developpeur (bloquée sur seam BC-04/M365) ; rendu M365/Graph à cadrer @architecte-technique (question q1). | `02-ui/ecrans/apercu-contenu-knowledge-centre.md`, `02-ui/ecrans/recherche-knowledge-centre.md`, `05-backlog/user-stories/{US-081,US-082}-*.md`, `_governance/risks/R-G6R-04-*.md`, `_governance/tasks/T-012-UX-APERCU-*.md`, `agent-io/{tasks,risks,pending-input}-tasks-ux-mr69wmvn.json` |
| 2026-07-04 | **T-010** — Trancher le périmètre de la vue Journal d'audit dans F6. Décision **ADR-021** : la vue de consultation EST au MVP et **déjà livrée** en écran autonome `/audit` (US-004). F6 ne duplique pas un AuditTrail embarqué ; il gagne un **lien** vers `/audit` + un header honnête. Spec `administration-acces.md` alignée. R-G6R-03 → `mitigating`. Mise en œuvre routée @developpeur (T-011), re-vérif @qa (T-012), note sécurité @securite (T-013). | ADR-021, `02-ui/ecrans/administration-acces.md`, `_governance/risks/R-G6R-03-*.md`, `_governance/tasks/T-010-*.md`, `agent-io/{tasks,risks,pending-input}-tasks-ux-mr68nzse.json` |

## Décisions

| Date | Décision | Raison |
|---|---|---|
| 2026-07-04 | Journal d'audit = **un seul écran** (`/audit`) atteint par lien depuis l'Administration ; **pas** de composant AuditTrail embarqué par onglet dans F6. | Source de vérité unique (R5) + simplicité MVP ; la vue existe déjà et est atteignable — l'écart était discoverabilité + wording, pas une couche absente. ADR-021 option C. |
| 2026-07-04 | Aperçu Knowledge Centre = **surface read-only rendue in-app** ; le contrôle d'accès est **serveur, ré-appliqué par requête d'aperçu** (refus par défaut, 404 neutre) ; échec de rendu **n'ouvre jamais** un repli hors droits. | Un aperçu ne doit jamais montrer plus que le droit déjà acquis, ni ouvrir un canal d'exfiltration (résidence G0 q8, R-SRC-02/R-ACC-06/SEC-REQ-05). Métadonnées + « Réutiliser » restent disponibles même si le rendu échoue (vérification dégradée mais sûre). |

## Points d'attention

- L'item de nav `/audit` est visible pour **tous les rôles** (pas de `adminOnly`), alors que la lecture est réservée P07/audit (US-004). Pas de fuite (403 serveur + état « Permission refusée »), mais visibilité à restreindre éventuellement — routé @securite (T-013).
- R-G6R-03 passera `resolved` une fois le lien Administration → `/audit` livré (@developpeur) et re-vérifié (@qa).
