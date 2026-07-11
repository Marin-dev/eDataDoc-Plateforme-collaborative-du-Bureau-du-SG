# Journal — @end-user

Agent de recette métier / feedback utilisateur terrain. Ce journal trace mes interventions,
décisions et points d'attention pour la continuité entre sessions.

## Contexte synthétisé

- Projet **eDataDoc** — plateforme collaborative du Bureau du SG (AMN_Partners). MVP « tous
  parcours / tous personas, workflow le plus simple possible » (G0). Connexion simulée par profil.
- **DEC-0097** (« tout construire maintenant ») a réintégré au MVP ~21 US front (dont F5/F6) ;
  **aucun report autorisé**. Une US visible-utilisateur sans front = **FAIL** (`quality-gates.md`).
- **DEC-0081** : préversion interne **non-production** autorisée (feedback, données synthétiques).
- 7 personas : P01 SG (consommation mobile), P02 Management (sign-off), **P03 Advisor (pivot)**,
  P04 Contributeur, P05 Support (suivi/relances), P06 Staff cloisonné, P07 Administrateur.

## Interventions

| Date | Intervention | Sortie |
|---|---|---|
| 2026-07-03 | **Recette métier G6R** du produit livré (4 lanes de parcours en parallèle, persona ↔ spec ↔ US ↔ code front). | Gate **G6R = FAIL** (MVP engagé) ; slices livrées **acceptées avec réserves**. `recette-acceptation.md`, `G6R-recette-metier.md`, risques + décisions namespacés. |
| 2026-07-04 | **Re-recette G6R** après build F5/F6 (R-SCOPE-97 levé) + arbitrages DEC-0101/DEC-0102. 2 lanes @end-user en parallèle (F5 P03, F6 P07) + contrôle code des 2 arbitrages. | Gate **G6R = FAIL réduit** : F5/F6 **acceptés avec réserves** (2 blocages levés) ; restent 2 builds décidés non atterris (DEC-0101 bouton Relancer, DEC-0102 récap US-020). `recette-acceptation.md` réécrit ; R-G6R-01/02/03 au registre partagé ; tâches build routées @developpeur/@qa ; `pending-input.json` vide. |
| 2026-07-04 | **Re-recette G6R de sortie** après build DEC-0101 (Relancer) + DEC-0102 (récap) + résolution vue audit (R-G6R-03). Contrôle code direct + **ré-exécution vitest 155/155 + tsc 0** + lecture preuve L3 live `US-036-relancer-preuve-l3-live.md`. | Gate **G6R = PASS_WITH_RISK** : **4 écarts levés** (R-G6R-01/02/03 resolved) ; **aucune couche produit absente**. Réserves pré-production R-G6R-04/05/07/08/09 (mitigating/open), non bloquantes préversion non-prod (DEC-0081). `recette-acceptation.md` réécrit ; `risks.json`/`tasks.json`/`pending-input.json` canoniques ; matrice + CHANGELOG à jour. |

## Décisions / verdicts

| Date | Décision | Motif |
|---|---|---|
| 2026-07-03 | **G6R = FAIL** pour le périmètre MVP engagé. | 2 couches produit visibles absentes : **F5 Réutilisation** (US-081/082, valeur pivot P03, pain point #12) et **F6 Administration** (US-090→093, P07, US-093 Must). Règle `quality-gates.md` : front absent = FAIL, jamais PASS_WITH_RISK ; DEC-0097 interdit le report. Non rubber-stamp. |
| 2026-07-03 | Slices F1–F4 + 11 écrans = **Accepté avec réserves**. | Répondent réellement au besoin (RUX2/RUX3/cloisonnement/sign-off tracé). Réserves concrètes non bloquantes (feedback révision, confirmation approbation, contrat écran mission US-020, fausse promesse filtres recherche). |
| 2026-07-03 | Écriture **task-namespacée** de risks/pending-input. | `risks.json` et `pending-input.json` partagés transitoirement absents (réécriture concurrente, R-G5-09/10). Précédent projet `f3-resolutions-namespaced`. À fusionner par l'orchestrateur. |
| 2026-07-04 | **G6R = FAIL réduit** après re-recette. | F5/F6 **construits + acceptés avec réserves** → B1/B2 **levés**. B3 (bouton Relancer, DEC-0101) et contrat US-020 (DEC-0102) **décidés = construire, mais build non atterri** → reste FAIL. Non rubber-stamp d'une capacité décidée absente. |
| 2026-07-04 | **G6R = PASS_WITH_RISK** après re-recette de sortie. | DEC-0101 (Relancer) **construit + vérifié** (L3 live + vitest 155/155), DEC-0102 (récap US-020) **conforme**, vue audit **résolue** (ADR-021) → **aucune couche produit absente**. `PASS_WITH_RISK` légitime : réserves pré-production nommées/possédées/suivies (R-G6R-04/05/07/08/09), non bloquantes préversion non-prod (DEC-0081). |

## Points d'attention (suivi)

- **R-G6R-01** (Relancer, DEC-0101) : **resolved** — construit + vérifié (L3 live + vitest 155/155).
- **R-G6R-02** (récap US-020, DEC-0102) : **resolved** — conforme (aucune saisie d'ID).
- **R-G6R-03** (vue Journal d'audit F6) : **resolved** — écran `/audit` + lien header (ADR-021).
- **R-G6R-04** (medium, mitigating, @architecte-technique/@developpeur) : aperçu du contenu réel F5 —
  couture BC-04/M365 à phaser puis implémenter. Non bloquant préversion.
- **R-G6R-05** (medium, mitigating, @developpeur/@qa) : sélecteur de mission cible livré ; reste re-vérif @qa.
- **R-G6R-07** (medium, mitigating, @developpeur/@qa) : libellé « Direction » (ADR-023) à appliquer front F6/KC.
- **R-G6R-08** (low, open, @developpeur/@ux) : réserves UI F1–F4 avant production.
- **R-G6R-09** (low, open, @qa) : rapport `G6-reverification-dec0101-dec0102.md` périmé (rédigé avant le
  build) à mettre à jour sur la preuve live — integrity, non bloquant (preuve exécutée existante).
- **R-SCOPE-97** : **resolved** (F5/F6 construits + vérifiés G6). Plus de couche produit absente.
- Réserves F5/F6 + F1–F4 à traiter avant production (non bloquantes préversion) : voir
  `recette-acceptation.md §4–§5`.
- **Vocabulaire** à harmoniser (@architecte-metier) : « input » vs « contribution », terme interne
  « DataDoc » exposé à P04, jargon « source of record »/« enrichir ».

## Contrat respecté

Recette = évaluation, pas d'implémentation. Je n'ai modifié ni backlog ni code : j'accepte, ou je
renvoie des écarts précis et priorisés aux bons profils (@developpeur, @po, @ux, @architecte-metier, @qa).
