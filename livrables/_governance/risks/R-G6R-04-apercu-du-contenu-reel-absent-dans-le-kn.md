# R-G6R-04 : Aperçu du contenu réel absent dans le Knowledge Centre (métadonnées seules)

**Statut**: Mitigating
**Sévérité**: Moyen
**Phase/Gate**: G6R
**Identifié par**: @po
**Propriétaire**: @po / @ux
**Créé le**: 2026-07-04T10:53:59.074Z
**Mis à jour le**: 2026-07-04 (Q-0106 : mécanisme de rendu tranché = PDF serveur)

## Description

F5 (US-081/082) n'expose que des métadonnées : P03 ne peut pas vérifier un contenu avant de le réutiliser. Dépend de la couture BC-04/M365 non câblée au MVP. Impact : confiance/valeur du geste de réutilisation limitée avant production.

## Mitigation / prochaine action

Design surface d'aperçu sans fuite hors droits (@ux) puis implémentation (@developpeur) une fois la couture de contenu disponible. Non bloquant préversion ; à lever avant production. Métadonnées seules acceptées au MVP.

## Historique

- 2026-07-04T10:53:59.074Z — **Identifié** (@po) : Ouvert par @po lors de T-012 (arbitrage réserves F5/F6). Métadonnées seules = décision de périmètre MVP consignée dans US-081/082.
- 2026-07-04 — **Mitigating** (@ux, T-012-UX-APERCU) : conception livrée de la surface d'aperçu sûre — `livrables/02-ui/ecrans/apercu-contenu-knowledge-centre.md` (rendu in-app via M365/Graph, re-check d'accès BC-08 refus par défaut, cloisonnement Department + Confidentiality Level, filigrane + `no-store` + journalisation sur contenu classé, 6 états R2, non-divulgation sur deep-link). **Résiduel** : implémentation différée jusqu'à la couture de contenu BC-04/M365 (routée @developpeur) + cadrage du mécanisme de rendu (routé @architecte-technique). Le risque passera `resolved` quand l'aperçu sera implémenté avec preuve L3/UI (avant production).
- 2026-07-04 — **Mitigating (mécanisme de rendu tranché)** (@qa/@appsec, intégration Q-0106) : arbitrage humain **Q-0106 = « PDF rendu » (PDF rendu serveur)**. Conséquences intégrées : conception §7/§8/§11/§12 verrouillée (rendu PDF serveur dans la frontière de confiance, **filigrane incrusté serveur**, `no-store` sur classé), et **revue AppSec de la surface d'aperçu** produite — `livrables/10-security/reviews/knowledge-preview-appsec-review.md` (checklist vérifiable + abuse cases AB-PRV-01..07 + point d'attention « surface du moteur de rendu PDF à sandboxer »). **Reste mitigating** : (a) disponibilité/phasing du seam BC-04/M365 (@architecte-technique, T-014) ; (b) implémentation + preuve L3/UI (@developpeur, T-013). `resolved` à la levée conjointe (avant production).
