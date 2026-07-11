# ADR-027 : Calendrier — patron « ligne = lien » plutôt qu'un `EngagementDetailPanel` d'aperçu latéral

## Status

Accepted (2026-07-06)

**Agent**: @developpeur (correctif sous-vague P2-B, R-AUDIT-09 / US-010)
**Contexte de saisine**: T-AUDIT-P2-DROPS — l'audit spec-vs-build relève que la spec écran
`calendrier-missions.md` décrit un `EngagementDetailPanel` (panneau latéral d'aperçu in-place)
absent du build, sans arbitrage de gouvernance (drop silencieux low).
**Co-concernés**: @ui-designer / @ux (spec écran), @po (périmètre), @qa (preuve).

## Context

La spec `02-ui/ecrans/calendrier-missions.md` (§Layout, §Composants) prévoit un panneau latéral
droit `EngagementDetailPanel` : à la sélection d'une ligne du calendrier, un aperçu in-place
(titre, type, `DateRange`, meetings, statut, confidentialité) avec CTA « Ouvrir la mission » /
« Traiter l'invitation ».

Or, entre la rédaction de la spec et le build, le **patron d'interaction du calendrier a évolué
délibérément** (correctifs T-045/T-046/T-047, risque R-G6-RUNBOOK-02 / R-G6-NAV-01) vers un patron
**« ligne = lien »** : chaque ligne du calendrier est elle-même un lien opérable au clavier
(`role="link"`, `tabIndex=0`, `:focus-visible`, `aria-label` explicite) qui **ouvre directement** :

- l'**espace mission** (US-021) par le `MissionId` canonique quand une mission est provisionnée
  ET lisible par le profil (projection cloisonnée serveur) ;
- sinon l'**espace engagement / décision** (US-012) par l'`engagementId` — jamais un cul-de-sac (R2).

Ce patron a été introduit pour lever un dead-end de navigation (lignes non cliquables) et il est
prouvé E2E (`pilote-mission.e2e.ts`). Il n'a jamais fait l'objet d'un ADR : d'où le « drop
silencieux » du panneau relevé par l'audit.

Constat : avec « ligne = lien », un aperçu latéral **double la navigation** (le clic ouvre déjà la
cible complète) sans valeur additionnelle proportionnée. Le détail complet de l'engagement est déjà
rendu par l'écran de destination (`EngagementWorkspace`, US-012, qui expose titre/type/`DateRange`/
meetings/statut/confidentialité + la timeline de décision — cf. US-012). Un panneau d'aperçu
réintroduirait un état de sélection, une seconde source de détail à maintenir, et un risque de
divergence — pour un bénéfice marginal en regard du critère MVP « workflow le plus simple possible ».

## Decision

**Le calendrier conserve le patron « ligne = lien » ; le `EngagementDetailPanel` d'aperçu latéral
n'est PAS au périmètre MVP.** La navigation depuis le calendrier se fait par ouverture directe de la
ligne vers l'espace mission (US-021) ou l'espace engagement (US-012), qui portent le détail complet.

En conséquence :

1. **Pas de panneau d'aperçu latéral.** La sélection-puis-aperçu est remplacée par l'ouverture
   directe (un geste au lieu de deux), sans perte d'information (le détail vit sur l'écran de
   destination). Zéro cul-de-sac (R2) : toute ligne est navigable, mission ou engagement.
2. **FilterBar conservée et implémentée.** L'autre élément de la spec (FilterBar type d'engagement +
   niveau de confidentialité, rechargement serveur) EST au périmètre et est **implémenté** dans la
   même sous-vague (US-010, item 1) — voir la note d'impl `T-AUDIT-P2B`.
3. **Spec alignée.** `02-ui/ecrans/calendrier-missions.md` est corrigée : `EngagementDetailPanel`
   n'est plus décrit comme un panneau d'aperçu embarqué mais comme **l'écran de destination atteint
   par la ligne-lien** (US-021 / US-012).

## Alternatives Considered

- **A — Implémenter le `EngagementDetailPanel` d'aperçu latéral (spec initiale).** Rejetée :
  double la navigation (la ligne ouvre déjà la cible), réintroduit un état de sélection et une
  seconde source de détail à synchroniser, alourdit le MVP sans valeur proportionnée. Contredit le
  patron anti-dead-end « ligne = lien » déjà livré et prouvé E2E.
- **B — Conserver « ligne = lien », arbitrer le panneau hors MVP + implémenter la FilterBar.**
  **Retenue** : coût minimal, ferme l'écart réel (FilterBar manquante) et gouverne explicitement le
  descope du panneau (plus de drop silencieux), respecte R2/R3/R5 et le critère de simplicité MVP.
- **C — Panneau d'aperçu ET ligne-lien.** Rejetée : redondance d'affordances, complexité a11y
  (deux cibles pour une même intention) sans bénéfice.

## Consequences

- **US-010 item 2 (EngagementDetailPanel)** passe de « drop silencieux » à **descope gouverné** :
  la couche d'aperçu n'est pas une couche produit manquante mais une affordance remplacée par un
  patron équivalent et plus simple (ouverture directe). Ce n'est pas un FAIL DoD (le détail est
  livré, sur l'écran de destination).
- **US-010 item 1 (FilterBar)** est **implémenté** (back service + endpoint validés/bornés serveur +
  front FilterBar rechargeant serveur) — l'autre moitié de l'écart est fermée par du code, pas par un ADR.
- **Spec** `02-ui/ecrans/calendrier-missions.md` à aligner (tâche @ui-designer / @ux).
- **@qa** : la preuve de navigation reste `pilote-mission.e2e.ts` (ligne → mission/engagement) ; la
  FilterBar est couverte L2/L3 (voir note d'impl).

## Impacted Agents

- **@developpeur** — implémente la FilterBar ; ne construit pas le panneau (arbitré ici).
- **@ui-designer / @ux** — aligne `calendrier-missions.md` (aperçu = écran de destination via ligne-lien).
- **@po** — informé : descope gouverné du panneau d'aperçu, aucune perte d'information utilisateur.
- **@qa** — preuve navigation (e2e existant) + FilterBar (L2/L3).
