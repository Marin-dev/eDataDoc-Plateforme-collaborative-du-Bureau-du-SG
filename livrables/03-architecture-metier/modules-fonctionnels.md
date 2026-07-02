# Modules Fonctionnels - eDataDoc

**Agent**: @architecte-metier
**Date**: 2026-07-01
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Inputs used**: `capability-map.md`, `bounded-contexts.md`, `domain-model.md`,
`Input client/04_Processus-detailles.md` (modules existants PM/PS), `13_ecrans_maquettes_et_elements_ux_existants.md`
**Status**: Draft — support pour @ux/@ui (architecture d'information) et @po (epics)

## Objet

Les **modules fonctionnels** regroupent les capacités en **blocs cohérents côté utilisateur**.
Ils font le pont entre la capability map (le « quoi ») et le futur travail UX/UI (les écrans) et
le backlog (@po). Chaque module cite son **BC**, ses **capacités**, ses **personas** principaux et
les **objets/états** manipulés (langage ubiquitaire). Les modules ne sont **pas** des écrans : un
module peut donner plusieurs écrans, un écran peut croiser plusieurs modules.

## Carte des modules

| Module | Intitulé | BC | Capacités | Personas | Face |
|---|---|---|---|---|---|
| M1 | Calendrier & Planification | BC-01 | C1.1–C1.4 | P02, P03, P05 | Bureau SG |
| M2 | Workspace de Mission | BC-02 | C2.1–C2.5 | P03, P02, P05, P07 | Bureau SG |
| M3 | Gestion des demandes (DataDoc) | BC-03 | C3.1, C3.2, C3.4, C3.6 | P03, P05 | Bureau SG |
| M4 | Request Centre (Department) | BC-03 | C3.5, C3.4 | P04 | Department |
| M5 | Draft Zone / Contribution | BC-03 | C3.3, C3.6 | P04 | Department |
| M6 | Consolidation & Génération de documents | BC-04 | C4.1–C4.4 | P03, P02 | Bureau SG |
| M7 | Sign-off / Approbation | BC-05 | C5.1–C5.4 | P02, P03 | Bureau SG |
| M8 | Livraison & Consultation SG | BC-02/BC-08 | C6.1, C6.2 | P01, P02 | SG / management |
| M9 | Rapport de mission & Outcomes | BC-06 | C7.1–C7.3 | P02, P03, P05, P06 | Bureau SG |
| M10 | Knowledge Centre & Archive | BC-06 | C7.4, C7.5 | Tous | Transverse |
| M11 | Recherche | BC-07 | C8.1, C8.2 | Tous (selon droits) | Transverse |
| M12 | Profil & Accès (login simulé) | BC-08 | C9.1–C9.4 | Tous | Transverse |
| M13 | Notifications & Tableau de bord | BC-09 | C10.1 | Tous | Transverse |
| M14 | Administration | BC-08/BC-06 | C9.5, config permissions, publication | P07 | Admin |

## Détail des modules

### M1 — Calendrier & Planification (BC-01)
- **But** : point d'entrée ; visualiser et planifier les engagements ; tracer la décision d'engagement.
- **Objets/états** : Engagement (EngagementDecision: Pending/Approved/Declined), Meeting, Calendar
  (public / interne), Confidentiality.
- **Interactions clés** : identifier/cadrer un engagement, décider participation, ajouter des meetings.
- **Règles UX à respecter** : visibilité calendrier interne réservée au groupe restreint (R-ACC-01).

### M2 — Workspace de Mission (BC-02)
- **But** : espace central d'une mission ; provisioning rapide ; pilotage de l'état d'avancement.
- **Objets/états** : MissionWorkspace (Mission Lifecycle Status : Provisioned → … → Archived),
  Mission Package, Logistics Item, catégories documentaires.
- **Interactions clés** : créer une mission (< 30 s), suivre l'avancement, rattacher logistique.
- **Règles UX** : l'état de mission doit être **visible et lisible** (guide le parcours 12 étapes).

### M3 — Gestion des demandes (DataDoc) (BC-03)
- **But** : créer et piloter les demandes d'inputs ; vues « All meetings / All requests / All inputs ».
- **Objets/états** : InputRequest, DraftDocument (DraftStatus), Contribution ; échéances.
- **Interactions clés** : émettre une demande guidée, suivre statuts **y compris non soumises et
  échéances** (corrige le painpoint PM-07), annuler/reset.

### M4 — Request Centre (Department) (BC-03)
- **But** : tableau de bord miroir côté Department ; transparence sur réception et responsabilité.
- **Objets/états** : Request Centre item (miroir statut), échéances, lien Draft Zone.
- **Interactions clés** : voir les demandes reçues, prendre en charge, suivre l'avancement.
- **Règles UX** : une Department ne voit **que** ses demandes (R-ACC-03).

### M5 — Draft Zone / Contribution (BC-03)
- **But** : rédiger dans les gabarits et soumettre les contributions.
- **Objets/états** : DraftDocument (Pending → Submitted / NoInputsIntended / Cancelled), Contribution.
- **Interactions clés** : compléter le gabarit, proposer jusqu'à 5 sujets, soumettre, déclarer
  « No Inputs Intended » (R-INP-04).

### M6 — Consolidation & Génération de documents (BC-04)
- **But** : consolider les contributions et assembler les documents finaux ; gérer la version faisant foi.
- **Objets/états** : FinalDocument (DocumentType, version, source of truth), Document Assembly, Grouping.
- **Interactions clés** : revoir/retenir des contributions, « Generate Document » par type/regroupement,
  upload manuel, identifier la version courante (R-FIN-01).
- **Points de vigilance** : volume élevé (~200 docs/événement) → l'UI doit aider au tri/filtre.

### M7 — Sign-off / Approbation (BC-05)
- **But** : approuver de bout en bout avant transmission au SG ; tracer qui/quand/version.
- **Objets/états** : SignOff (Requested → InReview → Approved/ChangesRequested/Rejected), ApprovalDecision.
- **Interactions clés** : demander approbation, approuver/demander des changements/rejeter.
- **Règles UX** : transmission au SG **bloquée** sans approbation de la version exacte (R-SGN-01).

### M8 — Livraison & Consultation SG (BC-02/BC-08)
- **But** : mettre à disposition et consulter les matériaux finaux (fiable, à jour, mobile).
- **Objets/états** : Mission Package livré, FinalDocument (version faisant foi).
- **Interactions clés** : consultation web responsive (P01/P02) ; pas d'app iPad native au MVP.

### M9 — Rapport de mission & Outcomes (BC-06)
- **But** : capturer décisions/outcomes et produire/publier le mission report.
- **Objets/états** : DecisionRecord (Commitment/Decision/FollowUp), MissionReport (Unpublished →
  Published), statistiques (sans nominatif).
- **Interactions clés** : saisir outcomes, enrichir puis publier le report (admin).

### M10 — Knowledge Centre & Archive (BC-06)
- **But** : archiver les missions et offrir la mémoire réutilisable.
- **Objets/états** : ArchivedMission (archive préservante), KnowledgeCentreEntry.
- **Interactions clés** : archiver (R-ARC-01), parcourir/réutiliser reports, références, templates.

### M11 — Recherche (BC-07)
- **But** : retrouver personnes/projets/documents (léger, non-IA), filtré par droits.
- **Objets/états** : SearchIndexEntry (read model).
- **Règles UX** : résultats **filtrés par les droits** (R-SRC-02) ; pas de recherche IA au MVP.

### M12 — Profil & Accès (login simulé) (BC-08)
- **But** : sélectionner un profil (rôle simulé) au MVP ; porter les permissions/visibilités.
- **Objets/états** : AccessProfile, Role (P01..P07/Admin), ConfidentialityLevel.
- **Interactions clés** : « connexion » par sélection de persona ; bascule de profil pour démonstration.
- **Note** : matérialise clairement le caractère **simulé** (éviter la confusion avec l'auth cible).

### M13 — Notifications & Tableau de bord (BC-09)
- **But** : alerter (e-mail + dashboard) sur demandes, soumissions, échéances, approbations.
- **Interactions clés** : centre de notifications ; entrées de dashboard côté DataDoc et Department.

### M14 — Administration (BC-08/BC-06)
- **But** : configurer permissions, publier/dépublier les mission reports, partages spécifiques.
- **Objets/états** : PermissionScope, publication status du report.
- **Interactions clés** : gérer accès, publier reports (R-ACC-05), partages custom maîtrisés.

## Couverture des personas par module (lecture rapide)

| Persona | Modules principaux |
|---|---|
| P01 SGL | M8 (consultation) |
| P02 SGM | M1, M2, M6, M7, M8, M9, M14 |
| P03 DSG | M1, M2, M3, M6, M7, M9 |
| P04 DEPT | M4, M5 |
| P05 Support | M1, M2, M3, M9 |
| P06 Mission/Protocol/HR/Finance | M2 (logistique), M8, M10 |
| P07 Admin | M14, M2 (provisioning), M12 |
| Tous | M10, M11, M12, M13 |

## Cadrage pour l'aval

- **@ux / @ui** : ces modules donnent l'**architecture d'information** de départ ; les **labels,
  actions et états** doivent réutiliser le langage ubiquitaire et les machines à états
  (`domain-model.md`). Les écrans existants (source 13) sont une **référence historique**, pas une
  cible imposée (la plateforme est un **build** neuf).
- **@po** : chaque module (ou groupe de modules Core) est un candidat naturel d'**epic** (G4),
  cohérent avec le découpage « un epic par grand parcours/persona-groupe » (G0 q5).
- **@architecte-technique** : les frontières de modules ne doivent pas casser les frontières de BC
  (`context-map.md`) ; l'intégration M365 (M6/M8/M10) passe par l'ACL.

## Traçabilité

- **Amont** : `capability-map.md`, `bounded-contexts.md`, `domain-model.md`, modules PM/PS (source 04).
- **Aval** : @ux/@ui (G2), @po (epics, G4), @architecte-technique (G3).
