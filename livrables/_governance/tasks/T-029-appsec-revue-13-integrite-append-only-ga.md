# T-029 : AppSec — revue #13 : intégrité append-only + garde du bloc Décision

**Statut**: Annulée
**Pour le profil**: Sécurité / DPO
**Demandé par**: @developpeur
**Étape**: G6
**Priorité**: normal
**Créée le**: 2026-07-06T07:25:37.431Z
**Mise à jour le**: 2026-07-06T09:39:26.663Z

## Description

Relire (prioritaire) : intégrité/immuabilité de la piste des décisions rendue en lecture seule depuis SignOffView.decisions (aucune écriture/édition côté UI ; append-only côté API BC-05), garde serveur du bloc Décision (canDecideCurrentStep), absence de fuite d'existence des sections cloisonnées et de la version. Cas d'abus : approuver une version différente de celle affichée (expectedVersion), décision sans motif requis. Pour #12 : agrégation d'inputs de confidentialités hétérogènes dans un document final (niveau résultant + droits de lecture).

## Historique

- 2026-07-06T07:25:37.431Z — **Proposée** (@developpeur) : Tâche créée.
- 2026-07-06T09:39:26.663Z — **Proposée → Annulée** (@orchestrateur) : revue AppSec append-only, hors sujet
