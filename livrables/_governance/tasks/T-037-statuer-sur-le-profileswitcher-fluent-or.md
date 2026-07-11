# T-037 : Statuer sur le ProfileSwitcher Fluent orphelin src/Access/frontend/

**Statut**: Annulée
**Pour le profil**: Architecte technique
**Demandé par**: @developpeur
**Étape**: G5
**Priorité**: low
**Créée le**: 2026-07-06T08:08:38.550Z
**Mise à jour le**: 2026-07-06T08:09:24.634Z

## Description

Suite à la revue de consolidation G5 (R-G5-CONS-02) : src/Access/frontend/ProfileSwitcher.tsx importe encore @fluentui mais n'est référencé par aucun fichier de src/web (superseded par src/web/src/foundation/ProfileSwitcher.tsx). Confirmer qu'il est mort puis le supprimer/archiver. Non touché par la passe de consolidation (hors src/web, non créé par la session).

## Historique

- 2026-07-06T08:08:38.550Z — **Proposée** (@developpeur) : Tâche créée.
- 2026-07-06T08:09:24.634Z — **Proposée → Annulée** (gate) : Étape close — gate G5 PASS.
