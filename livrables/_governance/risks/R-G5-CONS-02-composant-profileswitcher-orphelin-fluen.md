# R-G5-CONS-02 : Composant ProfileSwitcher orphelin (Fluent) hors SPA assemblée

**Statut**: Identifié
**Sévérité**: Faible
**Phase/Gate**: G5
**Identifié par**: @developpeur
**Propriétaire**: @architecte-technique
**Créé le**: 2026-07-06T08:08:38.525Z
**Mis à jour le**: 2026-07-06T08:08:38.525Z

## Description

src/Access/frontend/ProfileSwitcher.tsx (BC-08, ère G2/US-001) importe encore @fluentui/react-components et @fluentui/react-icons. Il n'est importé par AUCUN fichier de src/web (la SPA assemblée utilise src/web/src/foundation/ProfileSwitcher.tsx, sans Fluent). C'est un duplicata précurseur superseded par la fondation. Il ne fait PAS partie du bundle exécuté (grep Fluent = 0 sur src/web ; le paquet src/web ne compile pas src/Access). Impact : code mort trompeur + surface Fluent résiduelle dans le dépôt hors périmètre runtime.

## Mitigation / prochaine action

Confirmer que src/Access/frontend/ProfileSwitcher.tsx est bien mort (aucune build ne le référence) puis le supprimer ou l'archiver. Non supprimé par cette passe (fichier non créé par la présente session, hors src/web) : à trancher/exécuter par le propriétaire du module. Tâche routée.

## Historique

- 2026-07-06T08:08:38.525Z — **Identifié** (@developpeur) : Risque identifié.
