# eDataDoc — Front (React / Vite / Fluent 2)

Front de la plateforme eDataDoc. Ce paquet **monte le scaffold** et **câble les 11 composants
d'écran** conçus en G2 (`livrables/02-ui/`) en écrans cliquables, reliés à l'API .NET.

> **Source de vérité runtime** (ports/URL/commandes) : `/livrables/00-contexte/infrastructure-locale.md`.
> Ne rien dupliquer ici. Le back n'est **pas** modifié par ce paquet.

## Prérequis

- Node.js LTS
- Le back (`dotnet run --project src/Host/EDataDoc.Api`) qui écoute sur `http://localhost:5000`.

## Commandes

```bash
npm ci            # installer les dépendances
npm run dev       # serveur de dev Vite (http://localhost:5173), proxy /api -> :5000
npm run lint      # typecheck strict (tsc -b --noEmit)
npm run test      # tests unitaires (vitest)
npm run build     # build de production (dist/)
npm run preview   # prévisualiser le build
```

Cible de l'API surchargeable via `VITE_API_TARGET` (voir `.env.example`).

## Architecture du câblage

- `modules/` — composants d'écran + clients API **conçus en G2** (non réécrits ici).
- `src/theme/` — thème Fluent 2 + brand ramp eDataDoc (fixée en G2).
- `src/app/apis.ts` — instanciation unique des clients HTTP (URLs relatives `/api/v1/...`).
- `src/app/router.ts` — routeur interne hash-based (**sans librairie externe** ; voir
  `resolutions.json`), avec matcher testé (`router.test.ts`).
- `src/app/screens.tsx` — wrappers fins qui injectent l'API et traduisent les callbacks
  `onXxx` en navigation. Aucune logique métier ajoutée.
- `src/app/routes.tsx` — table des 13 écrans du handoff G2 + accueil/notifications/audit.
- `src/app/AppShell.tsx` — TopBar + SideNav + ProfileSwitcher + bannière **mode simulé** (US-093).
- `src/app/ProfileContext.tsx` — connexion **simulée par profil** (US-001).

## Couverture

11 écrans câblent un composant réel (calendrier, création mission, espace mission, consultation
SG mobile, consolidation/assemblage, sign-off, Request Centre, tableau de bord, recherche,
notifications, audit). 4 écrans (invitation-décision, créer-demande, clôture/décisions,
administration) sont des **placeholders honnêtes** — le composant reste à concevoir/câbler ;
ils respectent la règle « zéro cul-de-sac » (message clair + action de sortie).

## Sécurité (rappel)

Les composants n'envoient **jamais** d'identité ni de portée : toute autorisation/cloisonnement
est décidé **côté serveur** (session cookie httpOnly). Aucune donnée ne sort de la plateforme :
les aperçus documentaires sont des URI in-app.
