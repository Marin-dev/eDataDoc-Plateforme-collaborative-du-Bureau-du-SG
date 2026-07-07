# ADR-022 : Visibilité de l'item de navigation « Journal d'audit » (/audit) restreinte au rôle habilité

## Status

Accepted (2026-07-04)

**Agent**: @security-architect (profil Sécurité / DPO)
**Contexte de saisine**: T-013 — Évaluer la restriction de visibilité de l'item de nav `/audit`, note de sécurité renvoyée par ADR-021 §Consequences pour arbitrage séparé.
**Co-concernés**: @developpeur (mise en œuvre), @qa (preuve L3/UI), @ux (cohérence nav), @po (aucune réduction de périmètre).

## Context

ADR-021 a confirmé que la vue de consultation du journal d'audit est livrée en écran
autonome `/audit` (US-004) et a signalé, en note non bloquante, un écart de moindre
privilège côté navigation :

- L'item de nav `/audit` (« Journal d'audit ») dans `src/web/src/app/AppShell.tsx` est
  actuellement **visible pour tous les rôles** : il ne porte **pas** le flag `adminOnly`,
  contrairement à `/administration` (réservé P07, non rendu hors P07 — R-ACC-06).
- Or la **lecture du journal est réservée P07/audit** (US-004 §Exigences sécurité :
  « la lecture du journal est réservée aux rôles habilités (P07/audit) via la garde
  serveur US-003 »).

État vérifié dans le code :

1. **Pas de fuite de confidentialité.** L'autorisation reste **côté serveur**
   (`AuditTrailController` / garde US-003) : un rôle non habilité reçoit `403` et
   l'écran rend l'état **« Permission refusée »** sans divulguer le contenu ni l'existence
   d'entrées (SEC-REQ-05, conforme R5 ui-frontend-quality). Le modèle `ProfileContext`
   confirme que toutes les décisions d'accès sont serveur ; le sélecteur de profil n'est
   qu'une commodité d'UI.
2. **Le défaut est donc un défaut de moindre privilège à la couche UI, pas une fuite** :
   la plateforme **affiche une affordance** (item de nav) vers une capacité que le rôle
   courant ne peut pas exercer. Conséquences :
   - **Cul-de-sac UX** : tout rôle ≠ P07 qui clique « Journal d'audit » n'obtient qu'un
     écran « Permission refusée » (dead-end, contraire à l'esprit R2/R5).
   - **Incohérence** avec `/administration`, qui applique déjà `adminOnly` (hide, don't
     disable — R5 : « hide, don't disable-and-show, actions the current role/state may not
     perform »).
   - **Écart de défense en profondeur** : la visibilité de l'item ne reflète pas la matrice
     rôle × action (SEC-REQ-05) appliquée au serveur.

Coût de correction : **une ligne** (poser `adminOnly: true` sur l'item `/audit`), le
mécanisme de filtrage (`visibleNav = NAV.filter((item) => !item.adminOnly || isAdminRole(...))`)
existant étant déjà utilisé pour `/administration`.

## Decision

**Restreindre la visibilité de l'item de nav `/audit` au rôle habilité, DÈS LE MVP**
(pas de report post-MVP).

1. L'item `/audit` (« Journal d'audit ») doit être **rendu uniquement pour le rôle habilité
   à lire le journal** (P07/audit au MVP) et **non rendu** (pas seulement désactivé) pour
   les autres rôles — même traitement que `/administration` (R-ACC-06, R5).
2. Au MVP, **audit = admin = P07** : le rôle habilité à la lecture du journal est P07,
   identique au rôle Administrateur eDataDoc. La correction réutilise donc le mécanisme
   `adminOnly` existant (`isAdminRole` → P07). Aucune nouvelle librairie, aucun nouveau
   concept d'autorisation client (l'autorité reste le serveur).
3. **Alignement sémantique recommandé (non bloquant)** : pour que l'intention reste lisible
   si un rôle « auditeur » distinct de l'administrateur apparaît post-MVP, exposer un
   prédicat dédié `canReadAuditTrail(code)` (aujourd'hui `=== isAdminRole`) plutôt que de
   coupler durablement audit et administration. Le comportement observable au MVP est
   identique ; c'est une clarté d'intention, pas un changement de périmètre.
4. Ce durcissement de la couche UI **ne remplace pas** la garde serveur : il la **double**
   (défense en profondeur). La garde US-003/403 + l'état « Permission refusée » restent la
   source de vérité et le filet de sécurité si l'item venait à être atteint par URL directe.

## Alternatives Considered

- **A — Reporter la restriction post-MVP (statu quo).** Rejetée : le correctif coûte une
  ligne, ferme un cul-de-sac UX, et rétablit la cohérence de moindre privilège avec
  `/administration`. Reporter maintiendrait une affordance trompeuse pour 6 rôles sur 7 sans
  aucun gain. Ce n'est ni un risque à accepter, ni une couche produit absente : c'est un
  défaut mineur immédiatement corrigible.
- **B — Désactiver l'item (grisé + visible) au lieu de le masquer.** Rejetée : contraire à
  R5 (« hide, don't disable-and-show ») et incohérent avec `/administration` qui masque.
- **C — Masquer `/audit` pour tout rôle ≠ habilité, réutiliser `adminOnly` (P07) au MVP,
  avec prédicat `canReadAuditTrail` recommandé pour l'évolutivité.** **Retenue** : coût
  minimal, défense en profondeur, cohérence R5/R-ACC-06, aucune régression de la garde
  serveur.

## Consequences

- **Nouveau risque enregistré** `R-G6R-04` (moindre privilège UI — item nav `/audit` visible
  hors rôle habilité), sévérité **low** (pas de fuite : serveur 403 + état neutre),
  statut **`mitigating`** (décision prise ; deviendra `resolved` quand @developpeur aura
  posé `adminOnly` sur `/audit` **et** @qa aura re-vérifié par assertion L3/UI SSR).
- **Tâche routée @developpeur** (`T-013-DEV-nav-audit-adminonly`, priorité normale, G6R) :
  poser `adminOnly: true` sur l'item `/audit` de `NAV` dans `AppShell.tsx` (idéalement via
  un prédicat `canReadAuditTrail`), avec assertion de rendu SSR : (a) `/audit` **rendu**
  dans la nav pour P07 ; (b) `/audit` **non rendu** pour un rôle non habilité (ex. P04).
- **Tâche routée @qa** (`T-013-QA-verif-nav-audit`, G6R) : re-vérifier l'assertion ci-dessus
  dans le harnais existant (vitest SSR + smoke Playwright si pertinent), en parité avec la
  vérification déjà faite pour `/administration`.
- **Aucune réduction de périmètre.** La vue journal reste livrée et accessible au rôle
  habilité ; seule l'affordance parasite pour les autres rôles disparaît.
- **Non bloquant** pour la préversion non-prod (DEC-0081) : le correctif est un durcissement
  additif ; l'absence de fuite était déjà acquise.

## Impacted Agents

- **@developpeur** — pose `adminOnly` (ou `canReadAuditTrail`) sur `/audit` + assertion L3/UI.
- **@qa** — re-vérifie que `/audit` est rendu pour P07 et non rendu pour un rôle non habilité.
- **@ux / @ui-designer** — cohérence : `/audit` suit désormais le même patron nav que
  `/administration` (item réservé, non rendu hors rôle habilité).
- **@po** — informé : aucune réduction de périmètre ; simple durcissement de moindre privilège.
