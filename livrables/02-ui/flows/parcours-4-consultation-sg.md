# Flow : Le SG consulte le package final (vue mobile)

**Agent**: @ui-designer
**Parcours UX source**: Parcours 4 (primaire) — `../../02-ux/user-journeys.md` (étape 9 du parcours mission ; P01)
**Écrans impliqués**:
- [Consultation mobile du SG](../ecrans/consultation-mobile-sg.md) — écran 9 (variante mobile responsive)

**Personas**:
- **P01 (SGL — Secrétaire Général)** — consultation seule, en mobilité, temps très court (1-2 taps), aucune action d'édition exposée.

**Status**: Draft

## Objectif du flow

Permettre au SG d'accéder en **1 à 2 taps** à la **seule version faisant foi** du package d'une mission (RUX3, R-SGN-01), depuis une **vue mobile focalisée et robuste** (RUX5). Le flow garantit qu'un **brouillon ou une version non approuvée n'est jamais exposé** comme final et reste lisible même en connexion instable. Aucune action d'édition, de partage sortant ou d'approbation n'est présentée (consultation seule, résidence M365, G0 q8).

## Préconditions

- L'Access Profile actif est P01 (SGL) — la vue mobile n'expose que des consultations autorisées (BC-08).
- La mission dispose d'un `MissionPackage` dont le `MissionLifecycleStatus` est **au moins `SignedOff`/`Delivered`** ; sinon la mission n'apparaît pas comme « package prêt » et bascule sur l'état d'attente.
- Le `FinalDocument` cible porte `isCurrentSourceOfTruth = true` (R-FIN-01) ; le `SignOff` `Approved` couvre **cette version exacte** (R-SGN-01).
- Réseau mobile potentiellement instable : le flow prévoit un mode dégradé/offline best-effort (RUX5).

## Étapes (chemin nominal)

| # | Acteur | Écran | Action UI | Composant | Transition d'état / Domain Event | Écran suivant |
|---|---|---|---|---|---|---|
| 1 | P01 | [Consultation mobile SG](../ecrans/consultation-mobile-sg.md) | Ouvrir la vue mobile eDataDoc | `AppShell` (variante mobile, nav repliée) | — (lecture) | Consultation mobile SG |
| 2 | P01 | [Consultation mobile SG](../ecrans/consultation-mobile-sg.md) | Sélectionner la mission du jour dans la liste focalisée | Liste des missions à venir avec **package prêt uniquement** + `SourceOfTruthBadge` | filtre : seuls `MissionPackage` `Delivered` / faisant foi (garde R-MIS-02) | Consultation mobile SG (vue document) |
| 3 | P01 | [Consultation mobile SG](../ecrans/consultation-mobile-sg.md) | Ouvrir le document final | Vue document plein écran + `SourceOfTruthBadge` « Version faisant foi » + date de mise à jour | garde **R-SGN-01** (version approuvée exacte, jamais un brouillon) ; **`PackageConsulté`** (audit BC-10) | Consultation mobile SG (lecture) |
| 4 | P01 | [Consultation mobile SG](../ecrans/consultation-mobile-sg.md) | Lire / parcourir en mobilité | Rendu responsive, lecture fluide, cibles tactiles ≥ 44px | — (lecture) | — |

## Branches et cas alternatifs

| Condition | Comportement UI | État résultant |
|---|---|---|
| **Package non encore approuvé** (mission planifiée, sign-off non `Approved`) | La mission peut apparaître avec un badge **« En attente d'approbation »** ; le document final **n'est pas ouvrable** ; aucun brouillon n'est exposé comme final | Consultation bloquée sur cette mission (RUX3, **R-SGN-01**) — pas de fuite de version non approuvée |
| **Aucun package prêt** | `EmptyState` : « Aucun package prêt pour vos prochaines missions » (rassurant, action de sortie) | Liste vide, jamais de cul-de-sac (principe 4) |
| **Connexion instable / perte réseau** | Bandeau **« Hors ligne »** ; affichage du **dernier contenu chargé** (best-effort responsive) ; désactivation propre des actions nécessitant le réseau | Mode dégradé/offline (**RUX5**) — lecture préservée sur le contenu déjà chargé |
| **Erreur de chargement du document** | `ErrorState` : « Impossible de charger le document. Réessayer. » + CTA de reprise | Reprise possible, pas d'écran mort |
| **Version supersedée entre-temps** | Si une nouvelle version faisant foi a été livrée, la vue pointe **toujours** vers la version courante faisant foi (R-FIN-01) ; l'ancienne n'est jamais présentée comme faisant foi | Source unique garantie (RUX3) |
| **Contenu hautement confidentiel** | `ConfidentialityBanner` ; aucune action de partage sortant exposée (G0 q8) | Consultation seule, résidence M365 respectée |

## Moments de vérité UX

1. **Ouvrir directement la bonne version** (étapes 2-3) — le SG ne doit **jamais** douter qu'il lit la version faisant foi. Le `SourceOfTruthBadge` + la date de mise à jour sont le cœur de confiance du parcours (RUX3, R-SGN-01).
2. **Jamais un brouillon** — sur une mission dont le package n'est pas approuvé, l'UI affiche « En attente d'approbation » et n'ouvre aucun document ; c'est une garantie d'audit visible (R-SGN-01).
3. **Robustesse mobile** — en connexion instable, le contenu déjà chargé reste lisible et le mode dégradé est explicite (bandeau hors ligne) ; le SG n'est jamais laissé devant un écran cassé (RUX5).
4. **Parcours minimal 1-2 taps** — temps très court : la liste focalisée n'affiche que les missions à package prêt, aucune action d'édition ne distrait.

## États et feedbacks transverses

- **Chargement** : `[chargement]` léger à l'ouverture du document ; privilégier l'affichage progressif.
- **Vide** : `[vide]` « Aucun package prêt pour vos prochaines missions ».
- **Succès** : document ouvert, badge « Version faisant foi » + date visible.
- **Erreur** : `ErrorState` avec reprise (« Réessayer »).
- **Permission refusée** : sans objet ici en pratique (P01 est destinataire légitime), mais tout contenu hors périmètre n'est simplement pas listé (pas de fuite).
- **Offline / dégradé** : bandeau « Hors ligne » + dernier contenu chargé (RUX5) — état de première classe pour cette vue mobile.

## Règles métier appliquées (invariants)

- **R-SGN-01** — le SG (P01) ne peut ouvrir qu'une version portée par un `SignOff` `Approved` **sur cette version exacte** ; jamais un brouillon (cœur du parcours).
- **R-FIN-01** — une seule version faisant foi par (mission, type) ; la vue pointe toujours vers `isCurrentSourceOfTruth`.
- **R-MIS-02** — un package n'est `Delivered`/consultable que si le sign-off est approuvé (garde de listage étape 2).
- **R-ACC-06** — moindre privilège : la vue ne liste que les packages autorisés pour P01 ; pas de fuite d'objets hors périmètre.
- **R-AUD-01 / BC-10** — la consultation (`PackageConsulté`) est journalisable (qui / quand / quelle version).
- **R-NOT-01** — aucune donnée sensible superflue exposée dans les notifications de mise à disposition.

## Accessibilité du parcours

- **Cibles tactiles ≥ 44×44 px** sur toute la vue mobile (SG) ; interactions au pouce.
- **Contraste et taille de police** adaptés à une lecture en mobilité ; texte redimensionnable jusqu'à 200 % sans perte de fonction.
- **`SourceOfTruthBadge` accessible** : état annoncé (aria) ; couleur jamais seul porteur d'information (libellé + icône).
- **Bandeau hors ligne** annoncé par région live ; l'utilisateur sait qu'il lit un contenu potentiellement daté.
- **`ConfidentialityBanner`** annonce le niveau de confidentialité (aria).
- **`prefers-reduced-motion`** respecté ; navigation simple, sans geste complexe requis.

## Questions ouvertes

- **Mode hors-ligne réel vs best-effort responsive** (défaut : responsive best-effort, RUX5) — un cache/offline réel au MVP relève d'un arbitrage @architecte-technique (G3) ; absorbé ici par la branche « connexion instable ».
- Faut-il exposer une pagination/sommaire pour les documents longs sur mobile ? À confirmer @ux / @po selon la longueur réelle des packages.
- Le badge « En attente d'approbation » doit-il afficher une échéance prévisionnelle d'approbation ? Hypothèse : non au MVP (min. nécessaire, RUX6). À confirmer.
