# DEC-0110 : Report post-MVP tracé des oublis d'intake O2..O6

**Statut**: Partiellement superseded — **O4 basculé MVP** (arbitrage humain 2026-07-08, cf. `02-ui/ecrans/knowledge-centre-datadoc-wall.md`) ; O2/O3/O5/O6 restent reportés
**Soulevé par**: @po (revue de couverture intake -> MVP, Temps 2 — `09-feedback/couverture-intake-vs-mvp-2026-07-08.md`)
**Décidé par**: @po (arbitrage de périmètre, 2026-07-08) — clôt les tâches T-COV-PO-02..06
**Date**: 2026-07-08
**Phase**: G4 (backlog)

## Mise à jour 2026-07-08 — O4 retiré de la liste des reports (basculé MVP, LIVRÉ)

L'humain a **arbitré l'inclusion MVP de O4** (DataDoc Wall + annuaires Contacts/Hôtels), rattaché au
Knowledge Centre (BC-06). O4 **n'est donc plus un report** : la ligne O4 du tableau ci-dessous est
**caduque**. La vertical slice back+front a été **livrée** (`06-dev/vertical-slices/O4-datadoc-wall-impl.md`)
en sous-onglets du Knowledge Centre (sobriété R6, pas de nouvelle entrée de nav). Les **cinq autres
oublis** de cette décision (O2, O3, O5, O6) **restent reportés** tels quels.

## Contexte

La revue de couverture « Intake -> MVP » a identifié **6 oublis non tracés**. L'humain a décidé de
**traiter les 6, O1 en tête**. **O1 (Request Calendar)** est traité par une US dédiée **US-095**
(Proposed) et la clôture de la capability C1.5. Les **cinq autres (O2..O6)** sont tous de gravité
**Low / Low-Medium**, périphériques au cœur de valeur (le cycle mission 12 étapes est couvert de bout
en bout). Cette décision **acte leur report post-MVP** et **ferme leur trace** pour qu'aucun ne reste
en « à confirmer ».

## Décision

Pour chacun des oublis O2..O6, décision **explicite** :

| Oubli | Source intake | Décision | Justification |
|---|---|---|---|
| **O2 — Transmission Notes (TN)** | SRC-004 §400-415 (app .Net + SQL, import lettres/réponses, FAST Search) | **Legacy, hors périmètre applicatif MVP.** Rattaché explicitement au cadrage **Migration de l'historique legacy** (déjà tracé hors MVP). Pas un workflow métier actif à reconstruire au MVP ; l'éventuel besoin de correspondance active est **post-MVP**. | Système de correspondance **legacy** distinct du cycle mission ; aucune source ne l'exprime comme un parcours à couvrir au MVP. Le rattacher au cadrage migration ferme l'ambiguïté sans coût. |
| **O3 — Change tracking** | SRC-001 slide 4 ; `10`§27, `11`§33, `18` | **Intention MVP satisfaite par audit + versioning.** La traçabilité « qui/quand/quelle version » sur décisions, approbations et documents est **couverte** (US-004/US-053/US-070 audit append-only ; US-043/US-044/US-061 versioning + source unique de vérité). Le **change tracking de contenu documentaire fin** (diff intra-corps « qui a modifié quelle phrase ») est **post-MVP** (dépend de la co-édition M365/OpenXML, DEC-0077). | Le critère exprimé est un **critère de technologie récurrent**, servi au niveau attendu par audit + versioning au MVP ; le diff de contenu fin est disproportionné et dépend d'intégrations différées. |
| **O4 — DataDoc Wall + annuaires (contacts/hôtels)** | SRC-004 §416-449 (Knowledge Centre) | ~~Post-MVP~~ → **BASCULÉ MVP, LIVRÉ (2026-07-08).** Voir « Mise à jour » ci-dessus. Livré en sous-onglets du Knowledge Centre (Wall + Annuaires Contacts/Hôtels), back BC-06 additif (read models `DataDocWallPost` / `DirectoryEntry`, gardes P03/P07 Wall & P05/P07 annuaires, cloisonnement R-ACC-04) + front. | Ligne d'origine caduque : inclusion arbitrée par l'humain. |
| **O5 — Drag & drop (usabilité P05)** | SRC-010 slide 7 (`11`§27) | **Post-MVP (amélioration d'ergonomie progressive).** Au MVP, l'upload/la contribution utilisent des sélecteurs de fichiers standard accessibles (états Chargement/Vide/Erreur des écrans contribution/upload). Le drag & drop est un **enhancement** progressif, non un parcours. | Attente d'ergonomie ciblée, faible risque fonctionnel ; à ajouter en itération sans re-découper un parcours. À noter pour @ui-designer comme amélioration future. |
| **O6 — Pages pays (country pages)** | SRC-004 §371-385 (`10`§16, `16`§25) | **Post-MVP, groupé avec ses sources déjà différées.** La page pays agrégative consomme speeches / media review / experts / délégations ; sa source **RSS / Media review** est **déjà tracée hors MVP**. La page pays elle-même est **rattachée au même lot post-MVP**. | Feature portail dépendante de sources différées ; la reporter avec elles ferme la trace de façon cohérente. |

## Alternatives considérées

- **Créer une US par oubli O2..O6** — rejeté : valeur cœur faible, aucun n'est un parcours métier ; du backlog engagé serait disproportionné et diluerait l'effort MVP « workflow le plus simple ».
- **Laisser en « à confirmer »** — rejeté : c'est précisément l'anti-pattern que la revue de couverture corrige (besoin exprimé ni couvert, ni reporté = oubli).
- **Traiter O3 comme un manque à combler au MVP** — rejeté : audit + versioning satisfont l'intention exprimée au niveau MVP ; le diff de contenu fin dépend de M365/OpenXML différé.

## Conséquences

- **+** Les 5 traces sont **fermées** (aucun oubli résiduel non arbitré) ; `definition-mvp.md` et
  `perimetre-mvp.md` portent désormais O2/O4/O5/O6 dans les tables « Hors MVP », O3 étant marqué
  **satisfait par audit+versioning** (diff fin post-MVP).
- **+** O2 rattaché au cadrage migration legacy déjà prévu : pas de nouveau chantier.
- **−** Écart de fidélité assumé sur les composants KC nommés (Wall, annuaires) et l'ergonomie P05
  (drag & drop) : à re-prioriser en post-MVP si le feedback préversion le remonte.
- **−** O6 reste subordonné aux sources RSS/Media review différées.

## Agents impactés

@po (backlog / traçabilité), @sponsor (confirmation des reports à valeur transverse), @ux/@ui-designer
(drag & drop O5 et composants KC O4 en post-MVP), @architecte-technique (cadrage migration legacy pour O2,
co-édition M365 pour O3 diff fin), @qa (aucune couverture MVP attendue sur O2..O6).
