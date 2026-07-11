# T-ARCHTECH-FOUNDATION-FORWARDREF : Décider si foundation/Form.Input doit devenir forwardRef

**Statut**: Annulée
**Pour le profil**: Architecte technique
**Demandé par**: @developpeur
**Étape**: G5
**Priorité**: low
**Créée le**: 2026-07-06T07:27:59.016Z
**Mise à jour le**: 2026-07-06T07:27:59.082Z

## Description

L'écran #8 a dû utiliser un input natif pour le seul champ Titre (focus-sur-erreur R3) car foundation/Form.Input n'est pas forwardRef. Décision transverse : rendre Input/Textarea/Select forwardRef dans la couche partagée (puis remplacer le contournement) OU documenter le pattern. Non bloquant. Cf. R-G5-V2-02.

## Historique

- 2026-07-06T07:27:59.016Z — **Proposée** (@developpeur) : Tâche créée.
- 2026-07-06T07:27:59.082Z — **Proposée → Annulée** (gate) : Étape close — gate G5 PASS.
