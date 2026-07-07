# Scénarios & rapport de tests — Lane Knowledge / BC-07

**Agent**: @qa
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/Knowledge.Tests/Tests/Us070DecisionCaptureTests.cs`
- `src/Modules/Knowledge.Tests/Tests/Us071EnrichReportTests.cs`
- `src/Modules/Knowledge.Tests/Tests/Us072PublishReportTests.cs`
- `src/Modules/Knowledge.Tests/Tests/Us073ArchiveTests.cs`
- `src/Modules/Knowledge.Tests/Tests/Us081KnowledgeCentreTests.cs`
- `src/Modules/Knowledge.Tests/Tests/Us082ReuseTests.cs`
- `src/Modules/Knowledge.Tests/TestHarness.cs`, `src/Modules/Knowledge.Tests/HarnessFacts.cs`
- `src/Modules/Knowledge/**` (Domain, Application, Infrastructure)
- `livrables/05-backlog/user-stories/US-070..073, US-081, US-082`
- `livrables/10-security/security-requirements.md` (SEC-REQ-09, SEC-REQ-14, SEC-REQ-25, AB-05)
**Status**: Accepted

Ce rapport agit à la fois comme jeu de scénarios G6 et comme rapport d'exécution.
La **source de vérité** est le code de test xUnit ci-dessus : chaque scénario Given/When/Then
est mappé à un `[Fact]` et à un ou plusieurs `t.Check(...)` réels. Aucun scénario n'est
inventé ; chaque assertion citée existe littéralement dans les fichiers `*.cs`.

---

## Synthèse d'exécution de la lane

**Commande exécutée** : `dotnet test src/Modules/Knowledge.Tests/EDataDoc.Modules.Knowledge.Tests.csproj`
**Résultat brut** : `Réussi! - échec : 0, réussite : 6, ignorée(s) : 0, total : 6, durée : 50 ms`
Cohérent avec la solution complète `dotnet test EDataDoc.sln` = 66 tests / 0 échec.

| Suite ([Fact]) | US | Niveau | Outil | Tests | `t.Check` (vérifications) | Résultat |
|---|---|---|---|---:|---:|---|
| `Us070_DecisionCapture` | US-070 | L1 (domaine/app) | xUnit + harnais BCL | 1 | 18 | PASS |
| `Us071_EnrichReport` | US-071 | L1 (domaine/app) | xUnit + harnais BCL | 1 | 18 | PASS |
| `Us072_PublishReport` | US-072 | L2 (intégration inter-BC : BC-08) | xUnit + harnais BCL | 1 | 13 | PASS |
| `Us073_Archive` | US-073 | L1/L2 (app + ports BC-01/BC-02) | xUnit + harnais BCL | 1 | 19 | PASS |
| `Us081_KnowledgeCentre` | US-081 | L1/L2 (lecture + cloisonnement BC-08) | xUnit + harnais BCL | 1 | 13 | PASS |
| `Us082_Reuse` | US-082 | L2 (intégration inter-BC : BC-02) | xUnit + harnais BCL | 1 | 15 | PASS |
| **Total lane** | | | | **6** | **96** | **PASS** |

Décision serveur, refus par défaut, horodatage serveur figé (`FakeClock`, SEC-REQ-17), audit BC-10
capturé via `RecordingKnowledgeAuditSink`. Chaque `[Fact]` instancie un `TestRunner` neuf : isolation garantie.

---

## US-070 — Capturer les décisions et outcomes post-mission

**Critère clé** : un profil habilité (P03/P05) autorisé sur la mission enregistre une décision/outcome
structurée (type énuméré), tracée (auteur + horodatage serveur, R-DEC-01) et journalisée BC-10 ;
tout écart de rôle, de périmètre mission, de type ou de champ est refusé serveur et journalisé.
**Fichier** : `Us070DecisionCaptureTests.cs` — **Niveau L1**.

### TC-070-1 — Capture nominale d'une décision (P03 autorisé) — L1
```gherkin
Given un profil P03_DSG autorisé sur la mission M-2026-014
When il capture une décision de type "Decision" avec une description valide
Then le Decision Record est enregistré, l'auteur et la date de capture serveur sont tracés (R-DEC-01)
And la capture est journalisée BC-10 (OutcomeCaptured/Recorded)
```
Mappé à `t.Check` : "Decision Record enregistré", "Auteur tracé (R-DEC-01)", "Date de capture tracée (R-DEC-01)", "Capture journalisée (BC-10)". **PASS**.

### TC-070-2 — Follow-up avec owner + dueDate (P05 autorisé) — L1
```gherkin
Given un profil P05_Support autorisé sur la mission
When il capture un "FollowUpAction" avec owner "Cabinet" et une dueDate à +7 jours
Then le follow-up est enregistré avec owner, dueDate et type = FollowUpAction
```
Mappé à : "Follow-up enregistré avec owner", "dueDate enregistrée", "Type = FollowUpAction". **PASS**.

### TC-070-3 — Cas négatif / abuse : type hors énumération — L1
```gherkin
Given un profil P03 autorisé
When il tente de capturer un type "Rumor" (hors énumération)
Then le type est rejeté (Validation, field=type), aucun OutcomeCaptured n'est journalisé
And la tentative est journalisée (InvalidDecisionType) et aucun enregistrement n'est créé
```
Mappé à : "Type hors énumération rejeté", "Aucun OutcomeCaptured journalisé", "Tentative journalisée (InvalidDecisionType)", "Aucun enregistrement créé". **PASS**.

### TC-070-4 — Validation : description vide — L1
```gherkin
Given un profil P03 autorisé
When la description ne contient que des espaces
Then la capture est rejetée (Validation, field=description)
```
Mappé à : "Description obligatoire rejetée". **PASS**.

### TC-070-5 — Permission refusée : non autorisé sur la mission (abuse) — L1
```gherkin
Given un profil P03 (rôle habilité) NON autorisé sur la mission M-2026-014
When il tente de capturer une décision
Then le serveur refuse (Forbidden) et journalise MissionAccessDenied
```
Mappé à : "Refus serveur (non autorisé sur la mission)", "Refus journalisé (MissionAccessDenied)". **PASS**.

### TC-070-6 — Permission refusée : rôle non habilité P04 (abuse) — L1
```gherkin
Given un profil P04_DEPT autorisé sur la mission mais non habilité à capturer
When il tente de capturer une décision
Then le serveur refuse (Forbidden) et journalise UnauthorizedCapture
```
Mappé à : "Rôle non habilité → refus serveur", "Tentative journalisée (UnauthorizedCapture)". **PASS**.

### TC-070-7 — État Vide — L1
```gherkin
Given un profil P03 autorisé et aucune décision capturée
When il liste les décisions de la mission
Then la liste est exposée vide (état Vide) sans erreur
```
Mappé à : "État Vide exposé (liste vide)". **PASS**.

### TC-070-8 — État Erreur avec reprise (store indisponible) — L1
```gherkin
Given le DecisionStore est indisponible
When P03 tente de capturer une décision
Then l'état Erreur est renvoyé (Unavailable) sans perte silencieuse (reprise possible)
```
Mappé à : "Sauvegarde indisponible → état Erreur (reprise)". **PASS**.

**Sécurité couverte** : R-DEC-01 (traçabilité), refus par défaut, audit BC-10 des refus (MissionAccessDenied, UnauthorizedCapture, InvalidDecisionType).

---

## US-071 — Enrichir le Mission Report (sans nominatif)

**Critère clé** : le report est auto-créé Unpublished (R-REP-01, jamais manuellement, idempotent) ;
seul P03 autorisé sur la mission l'enrichit (métadonnées événement + personnes décrites **par
catégorie/titre/organisation, jamais nominatif** — minimisation RGPD SEC-REQ-14) ; il reste Unpublished
(publication hors périmètre, réservée admins).
**Fichier** : `Us071EnrichReportTests.cs` — **Niveau L1**.

### TC-071-1 — Auto-création Unpublished + idempotence (R-REP-01) — L1
```gherkin
Given une mission provisionnée
When le report est auto-créé sur l'évènement de provisioning
Then il est Created/Unpublished, à l'état Vide tant que non enrichi
And une seconde réaction ne recrée pas le report (idempotence, même ReportId)
```
Mappé à : "Report auto-créé (R-REP-01)", "État initial Created/Unpublished", "État Vide tant que non enrichi", "Auto-création idempotente". **PASS**.

### TC-071-2 — Enrichissement nominal (P03 autorisé) — L1
```gherkin
Given un report auto-créé et un P03 autorisé sur la mission
When il enrichit avec des métadonnées valides
Then le report passe Enriched (R-REP-01), reste Unpublished
And l'enrichissement est journalisé avec la transition Created->Enriched
```
Mappé à : "Report enrichi", "Passe en Enriched (R-REP-01)", "Reste Unpublished (publication réservée admins)", "Enrichissement journalisé avec transition". **PASS**.

### TC-071-3 — Personnes décrites sans nominatif (SEC-REQ-14) — L1
```gherkin
Given un P03 autorisé
When il décrit une personne par catégorie/titre/organisation (aucun nom/prénom)
Then la personne est enregistrée par descripteur non nominatif
```
Mappé à : "Personne enregistrée par catégorie/titre/organisation". **PASS**.

### TC-071-4 — Cas négatif : descripteur nominatif/incomplet rejeté (SEC-REQ-14) — L1
```gherkin
Given un P03 autorisé
When il soumet un descripteur de personne vide (tentative de glisser un nominatif hors structure)
Then le descripteur est rejeté (Validation, minimisation RGPD) et le champ person.* est signalé
```
Mappé à : "Descripteur nominatif/incomplet rejeté (minimisation RGPD, SEC-REQ-14)", "Champ personne signalé". **PASS**.
Note QA : le modèle ne possède **aucun** champ nom/prénom — la minimisation est structurelle (privacy by design), pas seulement une validation.

### TC-071-5 — Validation : country manquant — L1
```gherkin
Given un P03 autorisé
When il enrichit avec un country vide
Then l'enrichissement est rejeté (Validation, field=country)
```
Mappé à : "Country obligatoire rejeté". **PASS**.

### TC-071-6 — Permission refusée : rôle non P03 (abuse) — L1
```gherkin
Given un P05_Support autorisé sur la mission
When il tente d'enrichir le report
Then le serveur refuse (Forbidden) et journalise UnauthorizedEnrich
```
Mappé à : "Rôle non P03 → refus serveur", "Refus journalisé (UnauthorizedEnrich)". **PASS**.

### TC-071-7 — Permission refusée : non autorisé sur la mission (abuse) — L1
```gherkin
Given un P03 non autorisé sur la mission
When il tente d'enrichir le report
Then le serveur refuse (Forbidden) et journalise MissionAccessDenied
```
Mappé à : "Non autorisé sur la mission → refus serveur", "Refus journalisé (MissionAccessDenied)". **PASS**.

### TC-071-8 — État Vide — L1
```gherkin
Given un report auto-créé mais non enrichi
When P03 consulte le report par mission
Then l'état Vide est explicite
```
Mappé à : "État Vide explicite". **PASS**.

### TC-071-9 — État Erreur avec reprise — L1
```gherkin
Given le ReportStore est indisponible
When P03 tente d'enrichir
Then l'état Erreur (Unavailable) est renvoyé (reprise)
```
Mappé à : "Sauvegarde indisponible → état Erreur (reprise)". **PASS**.

**Sécurité couverte** : SEC-REQ-14 (minimisation PII, mission report sans nominatif — TC-071-3/4), R-REP-01, refus par défaut + audit des refus.

---

## US-072 — Publier / dépublier un Mission Report (admins uniquement)

**Critère clé** : la publication/dépublication est **réservée aux admins P07** (SEC-REQ-09, R-REP-03,
AB-05), déléguée à la matrice d'autorisation BC-08 ; la visibilité org-wide est conditionnée à Published
(R-REP-02) ; transitions invalides et pannes ne laissent aucun état incohérent.
**Fichier** : `Us072PublishReportTests.cs` — **Niveau L2 (intégration inter-BC : BC-08)**.

### TC-072-1 — Publication nominale par un admin — L2
```gherkin
Given un P07_Admin et un report enrichi Unpublished
When il publie le report
Then le report passe Published, l'acteur est tracé
And la publication est journalisée (acteur, transition Unpublished->Published, horodatage)
```
Mappé à : "Report passe en Published", "Acteur de publication tracé", "Publication journalisée (acteur, transition, horodatage)". **PASS**.

### TC-072-2 — Dépublication réversible par un admin — L2
```gherkin
Given un report publié par P07
When P07 le dépublie
Then il repasse Unpublished (retrait org-wide) et la dépublication est journalisée (Published->Unpublished)
```
Mappé à : "Report repasse Unpublished", "Dépublication journalisée". **PASS**.

### TC-072-3 — Cas négatif AB-05 : non-admin tente de publier — L2
```gherkin
Given un P03_DSG (non-admin) et un report enrichi
When il tente de publier
Then le serveur refuse (Forbidden, SEC-REQ-09), journalise UnauthorizedPublication
And le statut reste inchangé (Unpublished)
```
Mappé à : "Non-admin → refus serveur (SEC-REQ-09)", "Refus journalisé (UnauthorizedPublication)", "Statut inchangé (reste Unpublished)". **PASS** — couvre directement **AB-05**.

### TC-072-4 — Visibilité org-wide conditionnée à Published (R-REP-02) — L2
```gherkin
Given un report enrichi Unpublished avec une entrée Knowledge Centre adossée
When un lecteur org-wide parcourt le Knowledge Centre
Then le report Unpublished n'est pas visible (TotalVisible = 0)
When P07 publie le report
Then il devient visible org-wide (TotalVisible = 1)
```
Mappé à : "Report Unpublished non visible org-wide", "Après publication → visible org-wide". **PASS**.

### TC-072-5 — Permission refusée : dépublication hors P07 — L2
```gherkin
Given un P05_Support et un report enrichi
When il tente de dépublier
Then le serveur refuse (Forbidden)
```
Mappé à : "Dépublication refusée pour non-P07". **PASS**.

### TC-072-6 — Transition invalide : publier un report non enrichi — L2
```gherkin
Given un P07 et un report Created (non enrichi)
When il tente de publier
Then la transition est refusée (Conflict)
```
Mappé à : "Publier un report non enrichi → Conflict". **PASS**.

### TC-072-7 — État Erreur avec reprise sans état incohérent — L2
```gherkin
Given le ReportStore est indisponible
When P07 tente de publier un report enrichi
Then l'état Erreur (Unavailable) est renvoyé sans état incohérent
```
Mappé à : "Transition échoue → état Erreur (reprise sans état incohérent)". **PASS**.

**Sécurité couverte** : **SEC-REQ-09** (publication réservée admins), **AB-05** (non-admin publie → refus + journalisé, TC-072-3), R-REP-02 (visibilité conditionnée), délégation BC-08.

---

## US-073 — Archiver une mission (archive préservante)

**Critère clé** : l'archivage n'est possible que si la mission est Executed et possède un Mission Report
(R-ARC-01) ; l'archive est préservante (source of record), conserve la classification, applique la
rétention 10 ans (DEC-0022), redirige le lien calendaire (R-MIS-03) et est **immuable** (R-ARC-02) ;
réservé à P03 autorisé sur la mission et à P07.
**Fichier** : `Us073ArchiveTests.cs` — **Niveau L1/L2 (app + ports BC-01/BC-02)**.

### TC-073-1 — Archivage nominal préservant (P03 autorisé) — L2
```gherkin
Given une mission Executed classifiée Confidential avec Report et un P03 autorisé
When il archive la mission
Then une archive préservante (source of record) est créée, classification C2 préservée
And le lien calendaire est redirigé vers l'archive (R-MIS-03), rétention 10 ans (DEC-0022), archivage journalisé
```
Mappé à : "Archive préservante créée (source of record)", "Classification préservée (C2)", "Lien calendaire redirigé vers l'archive (R-MIS-03)", "Rétention 10 ans appliquée (DEC-0022)", "Archivage journalisé". **PASS**.

### TC-073-2 — Cas négatif : mission non Executed (R-ARC-01) — L1
```gherkin
Given une mission connue mais NON Executed avec Report
When P03 tente d'archiver
Then l'archivage est bloqué (Conflict) et journalisé (MissionNotExecuted)
```
Mappé à : "Archivage bloqué (non Executed, R-ARC-01)", "Blocage journalisé (MissionNotExecuted)". **PASS**.

### TC-073-3 — Cas négatif : Mission Report absent (R-ARC-01) — L1
```gherkin
Given une mission Executed mais sans Report
When P03 tente d'archiver
Then l'archivage est bloqué (Conflict) et journalisé (MissionReportMissing)
```
Mappé à : "Archivage bloqué (report absent, R-ARC-01)", "Blocage journalisé (MissionReportMissing)". **PASS**.

### TC-073-4 — Cas négatif : immuabilité de l'archive (R-ARC-02) + ré-archivage — L1
```gherkin
Given une mission archivée
When on tente de modifier l'archive
Then la modification est refusée (Forbidden) et journalisée (ArchiveImmutable)
When on tente de ré-archiver la même mission
Then c'est refusé (Conflict) — une mission ne s'archive qu'une fois
```
Mappé à : "Modification d'une archive refusée (R-ARC-02)", "Tentative journalisée (ArchiveImmutable)", "Ré-archivage refusé (déjà archivée)". **PASS**.

### TC-073-5 — Permission refusée : rôle non habilité P05 — L1
```gherkin
Given un P05_Support autorisé sur la mission
When il tente d'archiver
Then le serveur refuse (Forbidden) et journalise UnauthorizedArchive
```
Mappé à : "Rôle non habilité (P05) → refus serveur", "Refus journalisé (UnauthorizedArchive)". **PASS**.

### TC-073-6 — P07 (Admin DataDoc) peut archiver — L1
```gherkin
Given un P07_Admin autorisé sur la mission Executed avec Report
When il archive
Then l'archivage réussit
```
Mappé à : "P07 autorisé à archiver". **PASS**.

### TC-073-7 — Permission refusée : non autorisé sur la mission — L1
```gherkin
Given un P03 non autorisé sur la mission
When il tente d'archiver
Then le serveur refuse (Forbidden) et journalise MissionAccessDenied
```
Mappé à : "Non autorisé sur la mission → refus serveur", "Refus journalisé (MissionAccessDenied)". **PASS**.

### TC-073-8 — État Erreur sans archive partielle — L2
```gherkin
Given le ArchiveStore est indisponible
When P03 tente d'archiver
Then l'état Erreur (Unavailable) est renvoyé et aucune archive partielle n'est créée
```
Mappé à : "Sauvegarde indisponible → état Erreur", "Aucune archive partielle créée". **PASS**.

**Sécurité couverte** : R-ARC-01/02 (préconditions + immuabilité), R-MIS-03 (redirection calendaire), DEC-0022 (rétention 10 ans), refus par défaut + audit des refus. Intégrité de l'archive comme source of record.

---

## US-081 — Parcourir le Knowledge Centre

**Critère clé** : le parcours regroupe par catégorie et n'expose **que** le contenu habilité ; un report
Unpublished ou une entrée cloisonnée (confidentialité/Department, R-SRC-02) **n'est pas visible et son
existence n'est pas divulguée** (accès direct → refus NEUTRE NotFound, journalisé) ; l'habilitation
confidentielle rend l'entrée visible.
**Fichier** : `Us081KnowledgeCentreTests.cs` — **Niveau L1/L2 (lecture + cloisonnement BC-08)**.

### TC-081-1 — Parcours nominal groupé par catégorie — L1
```gherkin
Given un report publié + un template + une référence habilités et un lecteur P03
When il parcourt le Knowledge Centre
Then les 3 entrées habilitées sont visibles, regroupées par catégorie (MissionReport, Template, Reference)
```
Mappé à : "Parcours réussi", "Entrées habilitées visibles", "Regroupées par catégorie". **PASS**.

### TC-081-2 — Cas négatif : report Unpublished non divulgué (R-REP-02) — L2
```gherkin
Given un report enrichi mais NON publié avec une entrée adossée
When un lecteur parcourt le Knowledge Centre
Then l'entrée est absente de toutes les catégories (TotalVisible = 0)
When il tente un accès direct par identifiant
Then le refus est NEUTRE (NotFound, non-divulgation) et la tentative est journalisée (UnauthorizedEntryAccess)
```
Mappé à : "Report Unpublished absent de toutes les catégories (R-REP-02)", "Accès direct au report Unpublished → refus NEUTRE", "Tentative journalisée". **PASS**.

### TC-081-3 — Cas négatif : cloisonnement Department Finance (R-SRC-02) — L2
```gherkin
Given une entrée Finance confidentielle et un lecteur non habilité Finance
When il parcourt puis tente un accès direct
Then l'entrée n'est pas affichée et l'accès direct est refusé (NotFound), journalisé
```
Mappé à : "Entrée cloisonnée Finance non affichée (R-SRC-02)", "Accès direct à l'entrée cloisonnée refusé", "Refus journalisé". **PASS**.

### TC-081-4 — Habilitation confidentielle → visibilité + consultation — L2
```gherkin
Given un profil habilité au confidentiel et à la Department Finance
When il parcourt puis consulte l'entrée Finance confidentielle
Then l'entrée est visible (TotalVisible = 1) et la consultation autorisée est journalisée (KnowledgeEntryConsulted)
```
Mappé à : "Profil habilité voit l'entrée Finance confidentielle", "Consultation autorisée journalisée". **PASS**.

### TC-081-5 — État Vide avec sortie — L1
```gherkin
Given un lecteur P04 et uniquement du contenu confidentiel non habilité
When il parcourt le Knowledge Centre
Then l'état Vide est exposé (IsEmpty)
```
Mappé à : "État Vide (aucune entrée habilitée)". **PASS**.

### TC-081-6 — État Erreur avec retry — L2
```gherkin
Given le catalogue est indisponible en lecture
When un lecteur parcourt le Knowledge Centre
Then l'état Erreur (Unavailable) est renvoyé (retry)
```
Mappé à : "Service indisponible → état Erreur (retry)". **PASS**.

**Sécurité couverte** : R-REP-02 (Unpublished non divulgué), R-SRC-02 (cloisonnement confidentialité/Department), non-divulgation par refus NEUTRE (NotFound), audit des accès autorisés et refusés.

---

## US-082 — Réutiliser un contenu antérieur

**Critère clé** : seul P03 réutilise un contenu **habilité** (respect du cloisonnement) vers une mission
cible **éditable** (BC-02) ; le lien source est enregistré, le compteur de réutilisation (KPI K8)
incrémenté, l'action journalisée ; tout écart (droits, rôle, cible non éditable, panne) est refusé sans
réutilisation partielle. **Prévention du shadow IT (SEC-REQ-25)** : la réutilisation reste dans la
plateforme, tracée et cloisonnée.
**Fichier** : `Us082ReuseTests.cs` — **Niveau L2 (intégration inter-BC : BC-02)**.

### TC-082-1 — Réutilisation nominale d'un contenu autorisé — L2
```gherkin
Given un Mission Report publié adossé à une entrée et une mission cible M-NEW éditable par P03
When P03 réutilise l'entrée vers M-NEW
Then le contenu est réutilisé, le lien vers la Knowledge Centre Entry source est enregistré (BC-02)
And le compteur de réutilisation est incrémenté (KPI K8) et l'action journalisée
```
Mappé à : "Contenu réutilisé dans la nouvelle mission", "Lien vers la Knowledge Centre Entry source enregistré (BC-02)", "Compteur de réutilisation incrémenté (KPI K8)", "Réutilisation journalisée". **PASS**.

### TC-082-2 — Cas négatif : réutilisation hors droits (Department non habilité) — L2
```gherkin
Given une entrée Finance confidentielle et un P03 non habilité Finance, mission cible éditable
When il tente de réutiliser l'entrée
Then le serveur refuse (Forbidden), journalise ReuseAccessDenied
And le compteur n'est PAS incrémenté et aucun rattachement n'est effectué
```
Mappé à : "Réutilisation hors droits refusée", "Tentative journalisée (ReuseAccessDenied)", "Compteur NON incrémenté", "Aucun rattachement effectué". **PASS**.

### TC-082-3 — Permission refusée : rôle non P03 — L2
```gherkin
Given un P05_Support et une mission cible éditable
When il tente de réutiliser un template
Then le serveur refuse (Forbidden) et journalise UnauthorizedReuse
```
Mappé à : "Rôle non habilité → refus serveur", "Refus journalisé (UnauthorizedReuse)". **PASS**.

### TC-082-4 — Cas négatif : mission cible non éditable — L2
```gherkin
Given un P03 et une mission cible NON déclarée éditable
When il tente de réutiliser un contenu
Then le serveur refuse (Forbidden) et journalise TargetNotEditable
```
Mappé à : "Mission cible non éditable → refus", "Refus journalisé (TargetNotEditable)". **PASS**.

### TC-082-5 — État Vide (aucun contenu réutilisable) — L1
```gherkin
Given un P03 et uniquement du contenu confidentiel non habilité
When il parcourt le contenu réutilisable
Then l'état Vide est exposé (IsEmpty)
```
Mappé à : "Aucun contenu réutilisable → état Vide (sortie)". **PASS**.

### TC-082-6 — État Erreur sans réutilisation partielle — L2
```gherkin
Given le gateway de rattachement échoue
When P03 tente de réutiliser un template vers une mission éditable
Then l'état Erreur (Unavailable) est renvoyé et le compteur reste inchangé (aucune réutilisation partielle)
```
Mappé à : "Service indisponible → état Erreur", "Aucune réutilisation partielle (compteur inchangé)". **PASS**.

**Sécurité couverte** : **SEC-REQ-25** (anti shadow-IT : réutilisation cloisonnée, tracée, dans la plateforme), respect du cloisonnement au réemploi, intégrité transactionnelle (pas de réutilisation partielle), KPI K8.

---

## Couverture & lacunes

**Ce qui est couvert (L1/L2)** :
- Tous les critères d'acceptation des 6 US sont couverts par les 96 vérifications, avec pour chaque US :
  chemin nominal + états Vide / Erreur (reprise) / Permission refusée + au moins un cas négatif/abuse.
- Cas négatifs de sécurité explicites : AB-05 (non-admin publie, TC-072-3), mission report sans nominatif
  (SEC-REQ-14, TC-071-3/4), non-divulgation de l'existence (R-REP-02/R-SRC-02, TC-081-2/3), immuabilité
  de l'archive (R-ARC-02, TC-073-4), intégrité transactionnelle (aucune archive/réutilisation partielle).
- Points d'intégration inter-BC vérifiés au niveau L2 par doubles de ports (BC-08 autorisation/cloisonnement,
  BC-01/BC-02 redirection calendaire et éditabilité cible, BC-10 audit).

**Lacunes assumées (hors périmètre MVP-0, non bloquantes)** :
1. **Front non exécuté (MVP-0)** : aucun test L3 UI/E2E. Les états Vide/Erreur/Permission refusée sont
   vérifiés au niveau application (résultats structurés `FailureKind`), pas au rendu écran. À couvrir en L3
   quand le front Knowledge Centre sera livré.
2. **Adaptateurs réels non branchés (R-G5-04 / R-G5-05)** : les ports transverses (BC-08 `AuthorizationMatrix`
   réelle, persistance Azure SQL, audit BC-10 réel, redirection calendaire réelle, gateway BC-02) sont
   couverts par des **doubles in-memory**, pas par les adaptateurs de production. La logique métier/décision
   serveur est donc pleinement vérifiée ; le raccordement réel reste à valider en intégration ultérieure
   (L2 sur adaptateurs réels + smoke tests).
3. **US-072 réservée P07** : la publication est vérifiée via la garde de rôle P07 déléguée à BC-08 ; la
   propagation org-wide réelle (projection de lecture réelle) est simulée par le catalogue in-memory.

Ces lacunes sont **cohérentes avec le périmètre MVP-0** et n'affaiblissent aucune assertion de sécurité
citée : elles déplacent seulement une partie de la vérification vers une itération d'intégration ultérieure.

---

## Verdict lane

**Verdict : PASS.**

- 6 tests xUnit / 0 échec, 96 vérifications, exécution reproduite localement
  (`dotnet test src/Modules/Knowledge.Tests` → `échec : 0, réussite : 6`).
- Tous les critères d'acceptation des US-070, US-071, US-072, US-073, US-081, US-082 sont couverts au bon
  niveau (L1 domaine/app majoritaire, L2 pour les intégrations inter-BC).
- Cas de sécurité obligatoires présents et verts : SEC-REQ-09 + AB-05 (publication par non-admin refusée),
  SEC-REQ-14 (mission report sans nominatif), SEC-REQ-25 (anti shadow-IT au réemploi), plus R-REP-02 /
  R-SRC-02 (non-divulgation) et R-ARC-02 (immuabilité).
- Lacunes (front L3, adaptateurs réels R-G5-04/05) explicitement documentées et non bloquantes au MVP-0.

Prêt pour l'agrégation G6 avec `@test-reviewer` et `@appsec-reviewer`.

---

```yaml
check_sortie:
  agent: "@qa"
  journal_a_jour: "NA"
  changelog_impacte: "N"
  traceabilite_impactee: "N"
  fichiers_modifies:
    - livrables/07-tests/scenarios/knowledge-scenarios-rapport.md
```
