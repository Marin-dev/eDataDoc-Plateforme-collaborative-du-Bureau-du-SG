# T-REUI-FIX-CREATEINPUT-TSC : Corriger l'erreur tsc de requests/CreateInputRequest.tsx (préexistant, hors lane V4)

**Statut**: Annulée
**Pour le profil**: Développeur
**Demandé par**: @developpeur
**Étape**: G5
**Priorité**: normal
**Créée le**: 2026-07-06T07:17:21.924Z
**Mise à jour le**: 2026-07-06T07:25:37.537Z

## Description

tsc --noEmit signale TS2322 dans modules/requests/CreateInputRequest.tsx (prop 'ref' passée à un Input dont le type n'expose pas ref — forwardRef manquant). Erreur PRÉEXISTANTE dans la lane BC-03, non touchée par V4 ; elle bloque `npm run build` global. À corriger lors de la refonte de la vague V2 (BC-03).

## Historique

- 2026-07-06T07:17:21.924Z — **Proposée** (@developpeur) : Tâche créée.
- 2026-07-06T07:25:37.537Z — **Proposée → Annulée** (gate) : Étape close — gate G5 PASS.
