# Handoff Développeur - eDataDoc (UI G2)

**Agent**: @ui-designer
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**:
- `livrables/02-ui/design-system.md`, `ecrans/*.md`, `flows/*.md` (ce dossier)
- `livrables/02-ux/personas.md`, `user-journeys.md`, `wireframes.md`
- `livrables/03-architecture-metier/domain-model.md`, `ubiquitous-language.md`, `bounded-contexts.md`
- `livrables/01-vision/perimetre-mvp.md`, `project/edatadoc/stack.md`, `security-context.md`
**Status**: Accepted (convergence G2, 2026-07-02) — décisions structurantes tranchées ; prêt pour consommation @po/@developpeur/@qa

## But de ce document

Point d'entrée unique pour @po (rattacher les User Stories aux écrans), @developpeur
(implémenter les tranches verticales) et @qa (dériver les cas de test). Il **synthétise** et
**ne duplique pas** : il pointe vers le design system, les 13 écrans et les 7 flows.

> **Décisions structurantes tranchées (G2, 2026-07-02)** — `_governance/agent-io/answers.json` :
> - **d1 (DEC-0019) ACCEPTÉ** — Socle **Fluent 2** ; `@fluentui/react-components` **approuvé**
>   (utilisable librement). Brand ramp eDataDoc fourni au thème Fluent.
> - **q1 (Q-0020) DÉLÉGUÉ → exécuté** — pas de charte client ; **identité visuelle propre
>   « eDataDoc »** créée et appliquée (logo `assets/`, palette de marque fixe dans le design system).
> - **d2 (DEC-0021) ACCEPTÉ** — libellés **bilingues** : FR affiché + entités EN canoniques.
>
> Items de convergence G2 clos (voir `ubiquitous-language.md` §Convergence) : Direction/Département
> (niveau plat unique au MVP), vocabulaire **Logistique/Réunions**, Engagement vs Mission Workspace
> (un seul mot UI « Mission »), responsable de contribution (non modélisé, tracé via Audit Trail).
>
> Décisions amont absorbées (maquettées en options, **non reposées**) : accueil calendrier
> vs suivi (d1 UX), canal de notification plateforme/e-mail (d2 UX), profondeur du sign-off
> 1-2 niveaux (q2 UX / R-SGN-04).

## Cartographie écrans → parcours → personas → Bounded Context

| # | Écran (spec) | Route | Parcours | Personas | BC principal |
|---|---|---|---|---|---|
| 1 | [calendrier-missions](ecrans/calendrier-missions.md) | `/calendrier` | 1 | P03,P05,P02,(P01) | BC-01 |
| 2 | [invitation-decision-engagement](ecrans/invitation-decision-engagement.md) | `/invitations/{id}` | 1 | P05,P02 | BC-01 |
| 3 | [creation-mission-workspace](ecrans/creation-mission-workspace.md) | `/missions/nouvelle` | 1 | P03,P05 | BC-01→BC-02 |
| 4 | [espace-mission-workspace](ecrans/espace-mission-workspace.md) | `/missions/{id}` | 1,2,3,5 | P03,P05,P06 | BC-02 |
| 5 | [creer-demande-input](ecrans/creer-demande-input.md) | `/missions/{id}/demandes/nouvelle` | 2 | P03,P05 | BC-03 |
| 6 | [request-centre-department](ecrans/request-centre-department.md) | `/request-centre`, `/request-centre/{id}` | 2 | P04 | BC-03 |
| 7 | [consolidation-assemblage-document](ecrans/consolidation-assemblage-document.md) | `/missions/{id}/documents/assembler` | 3 | P03 | BC-04 |
| 8 | [sign-off-approbation](ecrans/sign-off-approbation.md) | `/missions/{id}/documents/{docId}/signoff` | 3 | P02,P03 | BC-05 |
| 9 | [consultation-mobile-sg](ecrans/consultation-mobile-sg.md) | `/m/missions` | 4 | P01 | BC-02/BC-08 |
| 10 | [capture-decisions-archivage](ecrans/capture-decisions-archivage.md) | `/missions/{id}/cloture` | 5 | P03,P05,P07 | BC-06 |
| 11 | [suivi-demandes-tableau-bord](ecrans/suivi-demandes-tableau-bord.md) | `/suivi-demandes` | 2 | P05,P03 | BC-03 |
| 12 | [recherche-knowledge-centre](ecrans/recherche-knowledge-centre.md) | `/recherche`, `/knowledge-centre` | 6 | Tous | BC-07/BC-06 |
| 13 | [administration-acces](ecrans/administration-acces.md) | `/administration` | Admin | P07 | BC-08 |

Flows de bout en bout : [P1](flows/parcours-1-invitation-mission-prete.md) ·
[P2](flows/parcours-2-demander-recevoir-inputs.md) ·
[P3](flows/parcours-3-consolider-assembler-signer.md) ·
[P4](flows/parcours-4-consultation-sg.md) ·
[P5](flows/parcours-5-decisions-et-archivage.md) ·
[P6](flows/parcours-6-reutiliser-connaissance.md) ·
[Admin](flows/parcours-admin-configuration-acces.md).

## Ordre d'implémentation suggéré (tranches verticales)

Séquence proposée à @po/@developpeur pour réduire le risque d'intégration (la priorisation
finale des epics reste @po, G4) :

1. **Socle** : `AppShell` + `TopBar` + `SideNav` + `ProfileSwitcher` (connexion simulée, BC-08)
   + tokens du design system + `StatusBadge` + `ConfidentialityBanner`. Débloque tous les écrans.
2. **Cycle mission cœur** : écrans 1 → 2 → 3 → 4 (BC-01/BC-02) — provisioning < 30 s (RUX1).
3. **Collaboration** : écrans 5 → 6 → 11 (BC-03) + notifications (BC-09) + Request Centre.
4. **Production & sign-off** : écrans 7 → 8 (BC-04/BC-05) — source de vérité + audit (cœur MVP).
5. **Livraison SG** : écran 9 (mobile, RUX5).
6. **Clôture & mémoire** : écrans 10 → 12 (BC-06/BC-07).
7. **Administration** : écran 13 (BC-08) — peut avancer en parallèle dès le socle.

## Bibliothèque de composants partagés (contrats)

Contrats côté implémentation, indépendants du socle retenu (d1). Détails par composant dans
`design-system.md` § Composants réutilisables.

| Composant | Props/état clés | Source de données (BC) | Règles à respecter |
|---|---|---|---|
| `ProfileSwitcher` | role P01–P07/Admin, onSelect | AccessProfile (BC-08) | Change le périmètre de tout l'écran ; émet `AccessProfileSelected` |
| `StatusBadge` | state (EN canonique), bc | machines à états | Libellé FR + couleur du mapping design-system ; jamais couleur seule |
| `ConfidentialityBanner` | level | ConfidentialityLevel (BC-08) | Contenu hors périmètre non rendu (pas grisé), R-ACC-04 |
| `SourceOfTruthBadge` | isCurrentSourceOfTruth, version, date | FinalDocument (BC-04) | Une seule version « faisant foi » (R-FIN-01) ; « en attente d'approbation » si non signé |
| `SignOffPanel` | signOff, decisions[], depth 1..n | SignOff (BC-05) | Version figée (R-FIN-04) ; audit immuable (R-SGN-02) ; absorbe q2 |
| `AuditTrail` | events[] | BC-10 | Lecture seule, append-only ; qui/quand/version |
| `RequestTable`/`RequestCard` | requests[], per-recipient status | InputRequest/Draft (BC-03) | Filtré par droits (R-ACC-03) ; « en retard » dérivé |
| `AssemblyPanel` | selectableContributions[] | Contribution (BC-03/04) | Seules Contributions `Submitted` + sélectionnables (R-CON-03) |
| `SearchResultsList` | query, filters, results[] | SearchIndexEntry (BC-07) | Non-IA (R-SRC-01) ; résultats cloisonnés (R-SRC-02) |
| `NotificationCenter` | notifications[] groupées | BC-09 | Anti-surcharge (RUX6) ; min. de données sensibles (R-NOT-01) |

## Invariants prioritaires à câbler dans l'UI (garde-fous)

À implémenter côté UI **et** à protéger côté domaine (l'UI ne doit jamais permettre de violer) :

| Invariant | Impact UI | Écrans/flows |
|---|---|---|
| R-ENG-04 / R-MIS-01 | Pas de création de mission sans engagement `Approved` | 2, 3 ; flow P1 |
| R-FIN-01 | Une seule version « faisant foi » par (mission, type) | 4, 7, 9, 12 ; flows P3/P4/P6 |
| R-FIN-04 | Version soumise au sign-off = figée (édition → nouvelle version) | 7, 8 ; flow P3 |
| R-SGN-01/02/03 | Pas de livraison SG sans sign-off `Approved` sur la version exacte ; trace immuable ; nouvelle version → nouveau sign-off | 8, 9 ; flows P3/P4 |
| R-INP-01/02 | Champs obligatoires + ≥1 Department ; un Draft par Department | 5 ; flow P2 |
| R-CON-01/03 | Contribution seulement depuis Draft `Submitted` ; assemblage sur inputs valides | 6, 7 ; flows P2/P3 |
| R-ACC-03/04 | Cloisonnement Departments + confidentialité RH/Finance/protocole dès le MVP | 4, 6, 8, 9, 12, 13 ; tous flows |
| R-REP-02/03 / R-ARC-01 | Publication org-wide et archivage seulement si conditions remplies (admin, report existant, Executed) | 10, 13 ; flow P5 |

## États transverses obligatoires (rappel QA)

Chaque écran implémente : **Chargement**, **Vide** (guidant), **Succès**, **Erreur**
(explicite + reprise), **Permission refusée**, et **Offline/dégradé** (écran 9). Voir la
section « États de l'écran » de chaque spec pour les libellés exacts. Aucun cul-de-sac.

## Accessibilité (critères d'acceptation UI)

- Contraste AA (4.5:1 texte / 3:1 composants) ; couleur jamais seul porteur d'information.
- Navigation clavier complète, focus visible, modales piégeant le focus (Echap ferme).
- Rôles/live regions ARIA sur badges d'état, bannière de confidentialité, accusés/erreurs.
- Vue mobile SG : cibles ≥ 44px, texte redimensionnable 200%, `prefers-reduced-motion`.
- Termes EN canoniques (mode bilingue) accompagnés d'un `aria-label`/tooltip FR.

## Données sensibles & sécurité (renvois @appsec-reviewer)

- **Aucune donnée ne sort** de la plateforme / SharePoint / M365 (G0 q8) : aperçus de
  documents rendus in-app, pas de service externe, pas de partage sortant (écran 9).
- **Trace nominative** des décisions/approbations/publications (écrans 2, 8, 10, 13) → audit
  BC-10 ; à revoir par @appsec (exposition de nominatif, surface org-wide du report).
- **Cloisonnement** RH/Finance/protocole : masquage sans fuite d'existence (écrans 4, 6, 8, 12).
- **Connexion simulée** (MVP) : le `ProfileSwitcher` ne doit pas être exploitable pour
  contourner le cloisonnement côté serveur — les gardes d'accès restent serveur (R-ACC-06).

## Questions ouvertes consolidées (par owner)

### Décisions G2 — tranchées (2026-07-02)

| Ref | Question | Décision |
|---|---|---|
| DEC-0019 (d1 UI) | Socle Fluent 2 + librairie ? | **Fluent 2** acté ; `@fluentui/react-components` approuvé |
| Q-0020 (q1 UI) | Charte graphique officielle ? | Aucune ; **identité propre eDataDoc** créée et appliquée (design system §Identité) |
| DEC-0021 (d2 UI) | Langue des libellés | **Bilingue** (FR affiché + EN canonique) |
| DEC-0014 (d1 UX) | Accueil calendrier vs suivi | **Accueil = tableau de bord « Mes tâches / demandes »** (écran 11) ; calendrier = entrée SideNav |
| DEC-0015 (d2 UX) | Canal notification | **Plateforme uniquement** au MVP (pas d'e-mail) |
| DEC-0016 (q2 UX) | Profondeur du sign-off | **Multi-étapes configurable** (1 à N) ; StatusBadge + « Étape k/n » |
| Conv. G2 | Direction vs Département | Niveau plat unique `Department` au MVP ; hiérarchie différée |
| Conv. G2 | Vocabulaire Logistique/Réunions | `Logistics Item`→« Logistique », `Meeting`→« Réunions » ; onglet « Matériel »→« Logistique » |
| Conv. G2 | Engagement vs Mission Workspace | Un seul mot UI : « Mission » |
| Conv. G2 | Responsable de contribution | Non modélisé au MVP ; tracé via Audit Trail |

### Points restants — renvoyés à G3/G4 (non bloquants pour G2)

| Question | Owner |
|---|---|
| Un ou plusieurs documents finaux typés par mission (défaut : multi-types) | @architecte-metier (G4) |
| Templates d'input imposés vs libres (ContributionEditor gère les deux) | @architecte-metier (G4) |
| Jeu de métadonnées/tags minimal à l'archivage (valeur de la recherche) | @architecte-metier/@ux (G4) |
| Configuration par défaut du sign-off multi-étapes (mono vs DSG→SGM) | @po/@security-architect (G3/G4) |
| Portée fine des permissions (P05 « toutes demandes ») | @security-architect (G3) |
| Stratégie temps réel (poll vs push) | @architecte-technique (G3) |
| Mode hors-ligne réel vs best-effort (SG, écran 9) | @architecte-technique/@appsec (G3) |
| — | Jeu de rôles simulés minimal au MVP | @security-architect (G3) | Écran 13 : rôles P01–P07 + Admin |

## Traçabilité

- **Amont** : `design-system.md`, `ecrans/*.md`, `flows/*.md` ; UX (`personas`, `user-journeys`,
  `wireframes`) ; domaine (`domain-model`, `ubiquitous-language`, `bounded-contexts`) ; `perimetre-mvp`.
- **Aval** : @po (US par écran, G4), @developpeur (slices, G5), @qa (scénarios par état/invariant, G6),
  @appsec-reviewer (données sensibles), @architecte-technique (socle/librairie, G3).
- Matrice : `livrables/_governance/traceability-matrix.md`.
