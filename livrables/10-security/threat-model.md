# Threat Model - eDataDoc

**Agent**: @security-architect
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `data-classification.md`, `security-requirements.md` (ce dossier)
- `project/edatadoc/security-context.md`, `livrables/03-architecture-metier/bounded-contexts.md`,
  `context-map.md`, `domain-model.md`, `livrables/01-vision/perimetre-mvp.md`
- `.claude/rules/security.md`
- `livrables/_governance/agent-io/answers.json` (arbitrages d1/d2/q1)
**Status**: Accepted — risques d'arbitrage (OR-02/03/04) résolus (2026-07-02)

## Scope

Modèle de menace au niveau architecture (G3) pour eDataDoc : plateforme collaborative du bureau
du Secrétaire Général, hébergée sur **Azure**, intégrée à **SharePoint / M365** (aucune donnée
ne sort). Il couvre le périmètre MVP (auth simulée par profil, recherche légère non-IA) et signale
les menaces qui évoluent post-MVP (IdP réel) et en phase 2 (IA).

Méthode : STRIDE léger, priorisé par la classification des données. Chaque menace référence les
assets `A-xx` (`data-classification.md`), les invariants de domaine `R-xx` et les exigences
`SEC-REQ-xx` (`security-requirements.md`). Le contexte institutionnel/diplomatique élève l'impact
des atteintes à la **confidentialité (C3)**, à l'**intégrité des approbations** et à la
**traçabilité**.

## Assets

Assets prioritaires (voir inventaire complet dans `data-classification.md`) :

- **Contenus stratégiques pré-publication** (A08 discours/briefings, A02 agenda interne du SG) — C2/C3.
- **Données RH / Finance / protocole / logistique** (A05, A09) — C3, PII.
- **Chaîne d'approbation / sign-off** (A10) — intégrité et non-répudiation critiques.
- **Journal d'audit** (A18) — intégrité append-only.
- **Modèle d'accès / profils** (A17) — cible d'élévation de privilège.
- **Secrets d'intégration M365** (A20) — clé de l'écosystème.
- **Index de recherche** (A16) — surface de fuite transverse.
- **Contenu documentaire M365** (A21) — résidence confinée.

## Actors

| Acteur | Type | Confiance | Intérêt |
|---|---|---|---|
| P01 SGL / P02 SGM | Interne privilégié | Élevée | Consommation contenus finaux, décision, approbation |
| P03 DSG / P05 Support | Interne central | Élevée | Orchestration, préparation |
| P04 Department | Interne cloisonné | Moyenne | Contribue à son périmètre uniquement |
| P06 Mission/Protocol/HR/Finance | Interne sensible | Moyenne | Manipule des données C3 |
| P07 Admin DataDoc | Interne à privilège | Élevée (cible) | Permissions, publication, config |
| Utilisateur interne malveillant / curieux | Menace interne | — | Accès horizontal/vertical non autorisé |
| Attaquant externe | Menace externe | Nulle | Vol de contenus sensibles, compromission |
| Automatisation / agent IA (phase 2) | Système | Variable | Traitement de contenu — surface d'exfiltration/injection |
| Système externe M365/SharePoint | Externe de confiance (via ACL) | Moyenne | Stockage, collaboration |

## Trust Boundaries

1. **TB-1 Client ↔ Application** : navigateur des utilisateurs ↔ back-end eDataDoc (AuthZ, validation).
2. **TB-2 Auth** : au MVP, **simulée par profil** (frontière de confiance faible — HS4) ; post-MVP,
   IdP réel (Entra ID présumé). C'est la frontière la plus fragile au MVP.
3. **TB-3 Application ↔ M365/SharePoint** : via Anti-Corruption Layer + Graph API (cohérence ACL).
4. **TB-4 Inter-Departments** : cloisonnement applicatif entre périmètres (BC-08).
5. **TB-5 Niveau de confidentialité** : frontière C2/C3 ↔ C0/C1 (déclassification = point de contrôle).
6. **TB-6 Application ↔ Externe (Internet)** : frontière de résidence — **aucune sortie de données**.
7. **TB-7 Écriture métier ↔ Audit** : le journal (BC-10) est en aval, append-only, non modifiable.

## Threats And Mitigations

| Réf | Asset | Actor | Boundary | Threat (STRIDE) | Mitigation | Risque résiduel |
|---|---|---|---|---|---|---|
| T-01 | A17, tous | Attaquant externe / interne | TB-2 | **Spoofing** : usurpation d'identité, l'auth simulée n'authentifie pas réellement | Mode simulé isolé et non déployable en prod (SEC-REQ-02) ; IdP réel + gestion de session + MFA rôles à privilège post-MVP (SEC-REQ-01/03/04) | **Élevé au MVP** (accepté tant que hors prod) ; faible post-MVP |
| T-02 | A17, A20 | Interne à privilège compromis | TB-1/TB-3 | **Elevation of privilege** : compromission d'un compte P07 admin | RBAC least privilege (SEC-REQ-05), MFA admin post-MVP (SEC-REQ-04), journalisation des actions admin (SEC-REQ-15), secrets en coffre (SEC-REQ-28) | Moyen |
| T-03 | Tous C2/C3 | Interne curieux/malveillant | TB-1 | **Information disclosure** : accès vertical non autorisé (permissions « messy » héritées) | RBAC refus-par-défaut testé rôle×action (SEC-REQ-05), revue du modèle d'accès | Faible-Moyen |
| T-04 | A06, A07 | P04 d'une autre Department | TB-4 | **Information disclosure / tampering** : accès horizontal (IDOR) aux drafts d'une autre Department | Cloisonnement Department appliqué à chaque frontière (SEC-REQ-06, R-INP-06/R-ACC-03), tests IDOR négatifs (AB-01) | Faible |
| T-05 | A16 | Utilisateur non habilité | TB-5 | **Information disclosure** : fuite de contenu C2/C3 via résultats/snippets de recherche | Filtrage des résultats par droits (SEC-REQ-10, R-SRC-02), index porte `confidentialityLevel`, tests jeux mixtes (AB-06) | Faible |
| T-06 | A10, A18 | Interne malveillant | TB-7 | **Repudiation / tampering** : falsification ou déni d'une approbation ; altération de l'audit | Sign-off immuable qui/quand/version (SEC-REQ-16, R-SGN-02), audit append-only (SEC-REQ-15, R-AUD-01), horodatage serveur (SEC-REQ-17), tests AB-09/AB-11 | Faible |
| T-07 | A21 | Interne / mauvaise config | TB-3 | **Information disclosure** : divergence ACL applicative ↔ ACL M365 exposant un doc C3 | Réconciliation ACL, niveau applicatif = source de vérité (SEC-REQ-32), revue d'intégration M365 | Moyen (dépend de l'implémentation Graph) |
| T-08 | Tous | Externe / intégration | TB-6 | **Information disclosure** : exfiltration de données hors écosystème (résidence) | Aucune sortie de données, liste d'autorisation d'endpoints (SEC-REQ-13), test réseau (AB-10) | Faible |
| T-09 | A06, A08 | Interne / externe | TB-1 | **Tampering** : injection (XSS stocké, injection de template dans titres/commentaires) | Validation aux frontières + encodage sortie (SEC-REQ-19), tests d'injection (AB-08) | Faible |
| T-10 | A07, A08 | Contributeur malveillant | TB-1/TB-3 | **Tampering / EoP** : upload de fichier Office malveillant (macro, contenu piégé) traité par l'assemblage | Validation type/taille, antimalware avant stockage, pas de macro serveur, assemblage restreint aux Contributions conformes (SEC-REQ-20, R-CON-03), test AB-07 | Moyen |
| T-11 | A13 | Interne (contournement) | hors plateforme | **Information disclosure** : shadow IT (WhatsApp/e-mail perso) pour décisions urgentes | Capture structurée des décisions (SEC-REQ-25, R-DEC-01), canaux intégrés tracés | Moyen (comportemental, non purement technique) |
| T-12 | Tous | Panne / attaque dispo | infra | **Denial of service** : indisponibilité, perte de données | Sauvegardes + restauration testée (SEC-REQ-26), limites anti-abus ressources (SEC-REQ-27) ; RPO/RTO @devops | Moyen |
| T-13 | A20 | Externe / fuite dépôt | TB-3 | **Information disclosure** : secret M365 exposé dans code/logs | Coffre Key Vault, scan de secrets CI, logs assainis (SEC-REQ-28/18/30) | Faible |
| T-14 | A08, A09 | Agent IA / automatisation | TB-6 (phase 2) | **Info disclosure / excessive agency** : prompt injection via contenu, exfiltration dans prompts, IA traitant du C3 | Politique d'usage IA préalable, classification avant traitement, exclusion C3, revue @agent-security-guard (SEC-REQ-24/33) | **Différé** (activation conditionnée phase 2) |
| T-15 | A08, A12 | Admin / erreur | TB-5 | **Tampering** : déclassification indue (publication d'un report/contenu non prêt) | Publication réservée admins + journalisée + réversible (SEC-REQ-09, R-REP-03), déclassification = action explicite habilitée (data-classification §transitions), AB-05 | Faible |
| T-16 | Dépendances / build | Chaîne d'appro. | TB-1 | **Tampering** : dépendance vulnérable/non approuvée introduite | Protocole d'autorisation de librairie, scan de vulnérabilités CI (SEC-REQ-29) | Faible |

## Security Requirements For Backlog

Le modèle de menace confirme et priorise, pour @po (G4), les exigences suivantes comme
**critères de sécurité obligatoires** dans les User Stories concernées (détail et critères de
test dans `security-requirements.md`) :

1. **Contrôle d'accès RBAC refus-par-défaut** sur chaque frontière (T-02/T-03) — SEC-REQ-05.
2. **Cloisonnement Department** testé par IDOR négatif (T-04) — SEC-REQ-06 / AB-01.
3. **Confidentialité C3 RH/Finance/protocole dès le MVP** (T-03) — SEC-REQ-07 / AB-02.
4. **Recherche filtrée par droits** (T-05) — SEC-REQ-10 / AB-06.
5. **Intégrité et immutabilité du sign-off + audit append-only** (T-06) — SEC-REQ-15/16 / AB-03/09/11.
6. **Cohérence ACL applicative ↔ M365** (T-07) — SEC-REQ-32.
7. **Confinement de résidence, aucune sortie de données** (T-08) — SEC-REQ-13 / AB-10.
8. **Validation d'entrée + sécurité de l'upload/assemblage** (T-09/T-10) — SEC-REQ-19/20 / AB-07/08.
9. **Publication/déclassification habilitée et tracée** (T-15) — SEC-REQ-09 / AB-05.

Chaque US touchant ces domaines porte au moins un abuse case (AB-01..AB-11).

## Open Risks

| Réf | Risque ouvert | Propriétaire | Prochaine mitigation |
|---|---|---|---|
| OR-01 | **Auth simulée = frontière faible** au MVP (T-01) | @security-architect + @architecte-technique | IdP réel (Entra ID à confirmer) post-MVP ; garde-fou anti-prod entre-temps (SEC-REQ-02) |
| OR-02 | ~~Régime de conformité et rétention non confirmés~~ **RÉSOLU (D1/DEC-0022)** : RGPD ; archives 10 ans, audit 3 ans | @security-architect | Clos — durées normatives (SEC-REQ-15, data-classification §Rétention) |
| OR-03 | ~~Gestion des clés C3 (Microsoft vs CMK)~~ **RÉSOLU (D2/DEC-0023)** : clés Microsoft au MVP | @security-architect | Clos — CMK/Key Vault = durcissement post-MVP (SEC-REQ-12) |
| OR-04 | ~~Marquage officiel existant à mapper ?~~ **RÉSOLU (Q1/Q-0024)** : aucun ; les 4 niveaux C0–C3 font foi | @security-architect | Clos — mapping ultérieur si labels Purview apparaissent |
| OR-05 | **Cohérence ACL M365** dépend de l'implémentation Graph (T-07) | @architecte-technique (G3) | Décision d'intégration + tests de réconciliation |
| OR-06 | **RPO/RTO et disponibilité 24/7** non chiffrés (T-12) | @devops (G7) | Définir objectifs et tester la restauration |
| OR-07 | **Safety IA phase 2** (T-14) | @security-architect + @agent-security-guard | Politique d'usage IA avant toute activation |
| OR-08 | **Shadow IT résiduel** comportemental (T-11) | @po / conduite du changement | Capture structurée + adoption ; hors périmètre purement technique |

## Traçabilité

- **Amont** : `data-classification.md`, `security-requirements.md`, `security-context.md`,
  `bounded-contexts.md`, `context-map.md`, `domain-model.md`, `perimetre-mvp.md`.
- **Aval** : @po (critères de sécurité en US, G4), @architecte-technique (décisions d'archi
  conformes + intégration M365, G3), @qa (abuse cases AB-01..11), @appsec-reviewer (revue par US),
  @agent-security-guard (T-14 / SEC-REQ-33), @devops (OR-06).
- La décision de gate G3 est consolidée dans `_governance/gates/G3-architecture-security-ready.md`
  (convergence @architecte-technique + @security-architect après intégration des arbitrages humains).
- Décisions/questions arbitrées (`answers.json`, 2026-07-02) : d1/DEC-0022, d2/DEC-0023, q1/Q-0024 —
  **toutes closes** (OR-02/03/04). Risques ouverts restants : OR-01, OR-05, OR-06, OR-07, OR-08
  (non bloquants pour G3, portés post-MVP / autres agents).
