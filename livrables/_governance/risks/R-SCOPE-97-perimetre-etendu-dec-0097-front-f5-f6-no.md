# R-SCOPE-97 : Perimetre etendu DEC-0097 : front F5/F6 non construit (6 US), non verifiable

**Statut**: En traitement
**Sévérité**: Élevé
**Phase/Gate**: G6
**Identifié par**: @qa
**Propriétaire**: @developpeur
**Créé le**: 2026-07-03T14:44:25.692Z
**Mis à jour le**: 2026-07-03T14:44:25.692Z

## Description

DEC-0097 confirme dans le MVP les ~15 US en placeholder. Front F1-F4 (15 US : US-011/012/023, US-030/032-036, US-041/042, US-070-073) desormais CONSTRUIT, cable et EXECUTE end-to-end, et RE-VERIFIE en G6. Restent NON CONSTRUITS le front F5 (Knowledge Centre : US-081 parcours par categories, US-082 reutilisation de contenu ; /knowledge-centre pointe encore sur l'ecran de recherche) et F6 (Administration : US-090/091/092/093 ; /administration reste un PlaceholderScreen). Une couche produit visible-utilisateur absente = FAIL pour ces parcours (quality-gates.md), pas un risque accepte.

## Mitigation / prochaine action

Construire F5 (US-081/082) et F6 (US-090-093) en tranches verticales (patron ADR-015 pour le seam HTTP, aucune nouvelle librairie), puis @qa re-verifie chaque parcours (etats R2, a11y R3, cloisonnement R5, criteres d'acceptation). NB : la fonction de SURETE de US-093 (banniere mode simule + barriere A-SIM cote host) est deja construite et testee (SimulatedLoginBarrierTests) ; seule l'UI d'administration reste a batir.

## Historique

- 2026-07-03T14:44:25.692Z — **En traitement** (@qa) : Reduit en G6 : de ~15 US non construites a 6 US restantes (F1-F4 verifies). Impact aval : le MVP complet depasse ce qui a ete juge en G7 -> @orchestrateur / @release-judge.
