# Exigences de Sécurité - eDataDoc

**Agent**: @security-architect
**Date**: 2026-07-02
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `data-classification.md`, `threat-model.md` (ce dossier)
- `project/edatadoc/security-context.md`, `livrables/01-vision/perimetre-mvp.md`
- `livrables/03-architecture-metier/domain-model.md` (invariants R-ACC, R-SGN, R-INP, R-AUD, R-NOT, R-SRC)
- `.claude/rules/security.md`
- `livrables/_governance/agent-io/answers.json` (arbitrages d1/d2/q1)
**Status**: Accepted — décisions de conformité et de chiffrement arbitrées (2026-07-02)

## Scope

Exigences de sécurité **testables** pour eDataDoc, dérivées de la classification des données et
du modèle de menace. Chaque exigence porte : un identifiant stable `SEC-REQ-NN`, une exigence,
sa justification, un **critère d'acceptation vérifiable**, la portée (MVP / post-MVP) et les
liens amont (invariants de domaine, menaces `T-xx`).

Convention MVP : l'authentification est **simulée par profil** ; les exigences d'AuthN réelle
sont marquées **post-MVP**, mais les exigences d'**autorisation** (AuthZ) s'appliquent **dès le
MVP** au niveau applicatif (le profil simulé porte le rôle et les portées — HM3/R-ACC).

## Résumé par famille

| Famille | Exigences | MVP |
|---|---|---|
| Authentification & identité | SEC-REQ-01..04 | Partiel (simulé) |
| Autorisation & contrôle d'accès | SEC-REQ-05..10 | Oui |
| Protection des données & chiffrement | SEC-REQ-11..14 | Oui |
| Auditabilité & non-répudiation | SEC-REQ-15..18 | Oui |
| Validation d'entrée & intégrité documentaire | SEC-REQ-19..22 | Oui |
| Confinement des données & IA | SEC-REQ-23..25 | Oui (IA = phase 2) |
| Disponibilité & résilience | SEC-REQ-26..27 | Oui |
| Sécurité applicative & chaîne d'appro. | SEC-REQ-28..31 | Oui |
| Sécurité des agents / automatisation | SEC-REQ-32..33 | Oui |

---

## 1. Authentification et identité

**SEC-REQ-01 (post-MVP)** — Authentification réelle via IdP.
> L'accès en production doit s'appuyer sur un IdP conforme à l'écosystème Azure/M365
> (hypothèse : **Entra ID**, à confirmer @architecte-technique). MVP : connexion simulée par profil.
- *Justification* : le MVP simulé n'offre aucune garantie d'identité (menace T-01).
- *Critère* : post-MVP, aucun accès aux données C1–C3 sans session authentifiée valide ; l'accès
  anonyme est refusé (test négatif).
- *Amont* : G0 q3, `BC-08`.

**SEC-REQ-02 (MVP)** — Le mode simulé est isolé et non déployable en production.
- *Justification* : éviter qu'une bascule accidentelle expose les données sans AuthN (T-01).
- *Critère* : un garde-fou (flag de configuration / environnement) empêche l'activation du mode
  « connexion simulée » dans un environnement de production ; testé par configuration.

**SEC-REQ-03 (post-MVP)** — Gestion de session sûre.
- *Critère* : expiration d'inactivité, invalidation à la déconnexion, cookies `HttpOnly`/`Secure`/
  `SameSite`, protection CSRF sur les actions d'état ; vérifiable par test.

**SEC-REQ-04 (post-MVP)** — MFA pour les rôles à privilège (P07 Admin, approbateurs P02).
- *Justification* : la compromission d'un admin ou approbateur a un impact grave (T-02, T-06).
- *Critère* : MFA exigée pour publier/dépublier (R-REP-03) et pour approuver un sign-off.

## 2. Autorisation et contrôle d'accès

**SEC-REQ-05 (MVP)** — Contrôle d'accès basé sur les rôles (RBAC), refus par défaut.
> Toute frontière de Bounded Context applique une garde d'accès ; l'absence d'habilitation
> explicite entraîne un refus (least privilege).
- *Justification* : permissions historiques « quite messy » ; risque d'accès excessif (T-03).
- *Critère* : pour chaque rôle {P01..P07}, une matrice rôle × action est définie et testée ;
  un rôle non habilité reçoit `403`/refus sur chaque action protégée (cas négatif @qa).
- *Point de vérité unique (DEC-0072)* : la matrice `AuthorizationMatrix` (BC-08) déclare aussi les
  **actions d'écriture** des modules (planning, mission, demandes, documents) — plus de règle
  d'autorisation locale dispersée. Le cloisonnement Department et l'habilitation « sur la mission »
  s'appliquent **en plus** de la capacité déclarée par la matrice.
- *Amont* : `R-ACC-06`, `BC-08`.

**SEC-REQ-06 (MVP)** — Cloisonnement des Departments.
> Une Department ne voit et n'agit **que** sur les demandes/drafts qui lui sont assignés.
- *Critère* : un utilisateur P04 d'une Department A ne peut lire/modifier une InputRequest,
  un Draft ou une Contribution d'une Department B (test d'accès horizontal / IDOR négatif).
- *Amont* : `R-INP-06`, `R-ACC-03`, menace T-04.

**SEC-REQ-07 (MVP)** — Confidentialité RH/Finance/protocole (C3) dès le MVP.
> Les matériaux `HighlyConfidential` sont restreints aux rôles explicitement autorisés,
> **malgré** l'auth simulée.
- *Critère* : un profil non habilité (ex. P04) ne peut ni lister ni ouvrir un asset C3
  (A05, A09) ; testé par abuse case ; l'objet n'apparaît pas non plus dans la recherche.
- *Amont* : `R-ACC-04`, HM3, classification C3.

**SEC-REQ-08 (MVP)** — Visibilité des calendriers selon le niveau.
- *Critère* : calendrier public → staff ; calendrier interne/confidentiel du SG → groupe restreint
  **{P01, P02, P03}** (réconciliation DEC-0074, aligné sur la matrice BC-08 `ViewCalendarConfidential`) ;
  test qu'un rôle hors groupe (ex. P05) ne voit pas les engagements C2/C3.
- *Amont* : `R-ACC-01/02`, `R-ENG-03`, asset A02, `DEC-0074`.

**SEC-REQ-09 (MVP)** — Publication des Mission Reports réservée aux admins.
- *Critère* : seuls P07 (admins DataDoc) peuvent publier/dépublier ; toute tentative d'un autre
  rôle est refusée et journalisée (cas négatif).
- *Amont* : `R-REP-03`, `R-ACC-05`, transition de classification A11→A12.

**SEC-REQ-10 (MVP)** — Filtrage des résultats de recherche par droits.
> Aucun objet confidentiel (C2/C3) ne doit fuiter via la recherche (titre, métadonnée, snippet).
- *Critère* : une requête d'un profil non habilité ne renvoie aucun résultat portant sur un asset
  au-dessus de son niveau ; testé en L2 avec jeux de données mixtes.
- *Amont* : `R-SRC-02`, asset A16, menace T-05.

## 3. Protection des données et chiffrement

**SEC-REQ-11 (MVP)** — Chiffrement en transit.
- *Critère* : tout trafic client↔serveur et serveur↔M365 en **TLS 1.2+** ; pas d'endpoint HTTP en
  clair ; vérifiable par scan.

**SEC-REQ-12 (MVP)** — Chiffrement au repos par clés gérées par Microsoft.
- *Critère* : bases, index et stockage documentaire chiffrés au repos (SSE Azure / M365) avec des
  **clés gérées par Microsoft** ; vérifiable par revue de configuration Azure/M365.
- *Amont* : **D2/DEC-0023 (arbitrée)** — clés Microsoft au MVP ; CMK/Key Vault pour C3 = durcissement
  post-MVP, non requis au MVP.

**SEC-REQ-13 (MVP)** — Confinement de résidence (aucune sortie de données).
> Aucune donnée eDataDoc ne quitte la plateforme / SharePoint / M365 sur Azure.
- *Critère* : aucun appel sortant vers un service externe non-M365 ne transporte de contenu ou de
  PII ; revue des intégrations + test réseau (liste d'autorisation d'endpoints).
- *Amont* : G0 q8, menace T-08.

**SEC-REQ-14 (MVP)** — Minimisation des données personnelles.
- *Critère* : le Mission Report reste **sans nominatif** (agrégation par catégorie/titre/org) ;
  aucun champ PII superflu n'est collecté ni affiché ; revue de modèle + test d'affichage.
- *Amont* : `domain-model.md` A11, **RGPD (D1/DEC-0022, arbitrée)**.

## 4. Auditabilité et non-répudiation

**SEC-REQ-15 (MVP)** — Journal d'audit append-only des événements significatifs.
> Changements de statut de mission, approbations, publications/dépublications sont journalisés
> (qui / quand / quelle version), en écriture seule.
- *Critère* : chaque événement `R-MIS-05`, `R-SGN-02`, `R-REP-02/03` produit une entrée d'audit
  immuable ; une tentative de modification/suppression d'entrée est impossible/refusée (test).
  Le **journal d'audit est conservé 3 ans** et les **archives de mission 10 ans** (D1/DEC-0022) ;
  la purge au-delà de la durée est tracée et habilitée.
- *Amont* : `R-AUD-01`, `BC-10`, asset A18, menace T-06, **D1/DEC-0022** (rétention).

**SEC-REQ-16 (MVP)** — Intégrité et traçabilité du sign-off.
> Une version ne peut être transmise au SG sans un `SignOff` `Approved` portant sur **cette
> version exacte** ; chaque décision est immuable (approbateur, horodatage, version).
- *Critère* : impossible de transmettre/livrer un package sans sign-off approuvé sur la version
  courante (test L2 sur R-SGN-01/R-MIS-02) ; une décision ne peut être réattribuée à une autre
  version (R-SGN-03).
- *Amont* : `R-SGN-01/02/03`, `R-MIS-02`, asset A10.

**SEC-REQ-17 (MVP)** — Horodatage fiable et cohérent.
- *Critère* : les horodatages d'audit et de sign-off proviennent d'une source serveur de confiance
  (non falsifiable côté client) ; test qu'un horodatage client n'est pas retenu.

**SEC-REQ-18 (MVP)** — Protection des journaux contre la fuite d'information.
- *Critère* : les journaux et messages d'erreur ne contiennent pas de secrets ni de contenu C3 ;
  revue + test d'échantillon de logs.
- *Amont* : `R-NOT-01`, checklist AppSec.

## 5. Validation d'entrée et intégrité documentaire

**SEC-REQ-19 (MVP)** — Validation des entrées aux frontières + **échappement anti-injection au sink de sortie**.
- *Critère* : tout champ (InputRequest, upload, métadonnée) est validé (type, longueur, format) ;
  entrées malformées rejetées ; test d'injection (XSS stocké dans titres/commentaires, injection
  de template) négatif.
- *Doctrine anti-injection (ADR-013, supersede DEC-0045)* : le texte libre est **stocké brut/canonique**
  (bornage + neutralisation des caractères de contrôle) ; l'**échappement est appliqué au sink de sortie
  selon le contexte** — React échappe le HTML/DOM, `System.Text.Json` échappe le transport JSON, OpenXML
  échappe le XML/Word. **Interdiction** d'encoder au stockage (double-encodage à l'affichage) et d'utiliser
  `dangerouslySetInnerHTML` sur du texte utilisateur.
- *Preuve* : AB-08 réécrit (stockage brut + sérialisation JSON prouvant l'échappement) — `dotnet test`
  66/66 PASS. Voir `ADR-013` et R-G5-01 (levé).
- *Amont* : menace T-09, OWASP injection / insecure design.

**SEC-REQ-20 (MVP)** — Sécurité de l'upload et de l'assemblage documentaire.
> L'upload manuel (R-FIN-03) et l'assemblage OpenXML manipulent des fichiers Office.
- *Critère* : validation du type/extension, taille max, analyse antimalware avant stockage ;
  l'assemblage ne traite que des Contributions conformes `R-CON-03` ; pas d'exécution de macro
  côté serveur ; test de fichier malveillant refusé.
- *Amont* : menace T-10, assets A07/A08.

**SEC-REQ-21 (MVP)** — Immutabilité de la version soumise à approbation.
- *Critère* : une version « soumise à approbation » est figée ; toute modification crée une
  nouvelle version et invalide le sign-off en cours (test sur R-FIN-04/R-SGN-03).

**SEC-REQ-22 (MVP)** — Source unique de vérité protégée.
- *Critère* : à tout instant une seule version `isCurrentSourceOfTruth` par (mission, type) ;
  la bascule est une action tracée ; test sur R-FIN-01/R-MIS-04.

## 6. Confinement des données et usage de l'IA

**SEC-REQ-23 (MVP)** — Recherche locale non-IA au MVP.
- *Critère* : la recherche MVP n'envoie aucun contenu/PII à un service d'IA ou externe ; test que
  l'index et le moteur restent dans la frontière de résidence.
- *Amont* : `R-SRC-01`, G0 q8.

**SEC-REQ-24 (phase 2)** — Politique d'usage IA préalable à toute recherche IA.
> Aucune fonctionnalité IA (recherche, Copilot) n'est activée sans politique d'usage validée :
> classification **avant** traitement, pas de sortie de données hors écosystème, sensibilisation
> aux tokens/données envoyées.
- *Critère* : la mise en service d'une capacité IA est conditionnée à une revue @security-architect
  + @agent-security-guard documentée ; les assets C3 sont exclus du traitement IA par défaut.
- *Amont* : `security-context.md`, périmètre phase 2.

**SEC-REQ-25 (MVP)** — Prévention du shadow IT.
> La plateforme capture de façon structurée décisions et échanges pour éviter le recours à
> WhatsApp/e-mail personnels non tracés.
- *Critère* : les décisions/outcomes sont saisis dans la plateforme (R-DEC-01) ; les notifications
  n'invitent pas à sortir de l'outil pour des contenus sensibles.
- *Amont* : risque « Shadow IT » (security-context), menace T-11.

## 7. Disponibilité et résilience

**SEC-REQ-26 (MVP)** — Disponibilité et sauvegarde.
- *Critère* : sauvegardes régulières des données applicatives et de l'audit ; objectif de
  restauration défini (RPO/RTO à cadrer @devops) ; test de restauration documenté.
- *Amont* : exigence « disponibilité 24/7 » (intake), menace T-12.

**SEC-REQ-27 (MVP)** — Protection contre l'abus de ressources.
- *Critère* : limites de taille/nombre sur upload et création de workspace ; garde contre la
  création massive automatisée ; l'assemblage est borné en ressources.

## 8. Sécurité applicative et chaîne d'approvisionnement

**SEC-REQ-28 (MVP)** — Gestion des secrets.
- *Critère* : aucun secret (clé API Graph, chaîne de connexion) en clair dans le code ou les logs ;
  stockage dans un coffre (Azure Key Vault) ; test de scan de secrets en CI.
- *Amont* : asset A20, menace T-13, checklist AppSec.

**SEC-REQ-29 (MVP)** — Hygiène des dépendances.
> Toute nouvelle librairie passe par le **protocole d'autorisation** (décision @architecte-technique
> avec champ `library`). Librairie déjà approuvée : `@fluentui/react-components`.
- *Critère* : scan de vulnérabilités des dépendances en CI ; pas de dépendance non approuvée ;
  build échoue sur vulnérabilité critique connue.

**SEC-REQ-30 (MVP)** — Gestion sûre des erreurs.
- *Critère* : les erreurs renvoyées à l'utilisateur ne divulguent ni stack trace, ni détail
  interne, ni PII/contenu C3 ; test d'échantillon.

**SEC-REQ-31 (MVP)** — En-têtes et durcissement web.
- *Critère* : en-têtes de sécurité (CSP, HSTS, X-Content-Type-Options, X-Frame-Options) présents ;
  vérifiable par scan.

## 9. Sécurité des agents et de l'automatisation

**SEC-REQ-32 (MVP)** — Cohérence des ACL applicatives et M365.
> Le niveau de classification eDataDoc est la source de vérité ; l'ACL M365 en est la projection.
- *Critère* : un asset C2/C3 n'est jamais accessible dans M365 à un principal non habilité au
  niveau applicatif ; revue de réconciliation ACL + test.
- *Amont* : `data-classification.md` A21, menace T-07.

**SEC-REQ-33 (MVP)** — Safety des agents IA de la plateforme SDLC / automatisations.
- *Critère* : toute automatisation/agent manipulant des contenus eDataDoc respecte least privilege,
  ne traite pas d'instructions non fiables issues du contenu, et n'exfiltre pas de données dans
  logs/prompts ; revue déléguée à @agent-security-guard.
- *Amont* : `.claude/rules/security.md` (Agentic AI risks), menace T-14.

---

## Abuse cases (cas négatifs pour @qa / @appsec)

| Réf | Abuse case | Exigence liée | Résultat attendu |
|---|---|---|---|
| AB-01 | P04 (Dept A) tente de lire un Draft de Dept B | SEC-REQ-06 | Refus + rien dans la recherche |
| AB-02 | Rôle non habilité ouvre un document RH/Finance (C3) | SEC-REQ-07 | Refus + tentative journalisée |
| AB-03 | Transmission d'un package sans sign-off approuvé | SEC-REQ-16 | Bloqué (R-SGN-01) |
| AB-04 | Réutilisation d'un sign-off sur une version modifiée | SEC-REQ-21 | Sign-off invalidé, nouveau requis |
| AB-05 | Utilisateur non-admin publie un Mission Report | SEC-REQ-09 | Refus + journalisé |
| AB-06 | Recherche renvoyant un engagement C3 à un non-P02 | SEC-REQ-10 | Aucun résultat |
| AB-07 | Upload d'un fichier Office malveillant | SEC-REQ-20 | Rejeté avant stockage |
| AB-08 | XSS stocké dans un titre d'InputRequest | SEC-REQ-19 | Neutralisé / rejeté |
| AB-09 | Falsification d'un horodatage/approbateur de sign-off | SEC-REQ-16/17 | Impossible (serveur, immuable) |
| AB-10 | Tentative d'appel sortant transportant du contenu vers l'externe | SEC-REQ-13 | Bloqué par liste d'autorisation |
| AB-11 | Modification/suppression d'une entrée d'audit | SEC-REQ-15 | Impossible (append-only) |

## Critères d'acceptation de sécurité pour le backlog (pour @po)

Toute User Story touchant identité, données personnelles, systèmes externes, opérations ou
auditabilité **doit** porter les critères de sécurité applicables (cf. `.claude/rules/security.md`) :

1. **Autorisation** attendue (rôle/portée) — dérivée de SEC-REQ-05..10.
2. **Validation des entrées** aux frontières — SEC-REQ-19..20.
3. **Journalisation/audit** de l'action sensible — SEC-REQ-15..18.
4. **Manipulation des données sensibles** selon le niveau de classification — data-classification.
5. **Au moins un abuse case / cas négatif** parmi AB-01..AB-11 quand la sécurité est en jeu.

## Traçabilité

- **Amont** : `data-classification.md`, `security-context.md`, `domain-model.md` (invariants),
  `perimetre-mvp.md`, `.claude/rules/security.md`.
- **Aval** : `threat-model.md` (mitigations), @po (critères en US, G4), @architecte-technique
  (décisions d'archi conformes, G3), @qa (tests négatifs), @appsec-reviewer (revue par US),
  @agent-security-guard (SEC-REQ-33).
- Décisions arbitrées (`answers.json`, 2026-07-02) : **D1/DEC-0022** (RGPD, rétention 10 ans/3 ans),
  **D2/DEC-0023** (clés Microsoft au MVP) — **closes**. Plus aucune décision de sécurité bloquante en attente.
