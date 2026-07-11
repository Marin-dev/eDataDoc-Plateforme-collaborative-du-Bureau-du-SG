# Implémentation US-092 : Configurer la profondeur du workflow de sign-off [INTÉGRATION inter-BC : BC-08]

**Agent**: @developpeur (lane BC-05 — Approval & Sign-off)
**Date**: 2026-07-02
**Project**: eDataDoc
**Status**: Draft — tests exécutés 100 % verts ; prêt pour @qa (G6) et @appsec-reviewer
**Inputs used**:
- `livrables/05-backlog/user-stories/US-092-configurer-profondeur-signoff.md`
- `livrables/03-architecture-metier/domain-model.md` (BC-05 R-SGN-04, BC-08 AccessProfile)
- `livrables/02-ui/ecrans/administration-acces.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-05)

## Contexte

L'Admin (P07) configure la **profondeur** du workflow de Sign-off (1..N) par type de document /
mission. Le **défaut est mono-étape** (« workflow le plus simple possible ») ; un preset
`DSG → SGM` (2 étapes) est disponible. Invariant fort : **minimum 1 étape** — une configuration à 0
est **interdite** (au moins une approbation avant toute transmission). Seul un Access Profile de rôle
Admin peut modifier la configuration (intégration BC-08).

## Scope livré

- `ConfigureSignOffDepthService` : garde d'accès serveur (P07 uniquement) → construction de la config
  (preset ou liste de rôles ordonnés) → validation **>= 1** (0 refusé, portée par le domaine) →
  persistance → **trace avant/après** en append-only.
- `SignOffDepthConfiguration` (domaine) : invariant `>= 1` et `<= MaxDepth` (garde-fou simplicité) ;
  fabriques `DefaultSingleStep` (P02) et `PresetDsgThenSgm` (P03→P02).
- `GetEffectiveAsync` : renvoie la config d'une portée, ou le **défaut mono-étape** si non réglée.
- Cette configuration alimente `RequestApprovalService` (US-050) qui instancie les étapes du Sign-off.

## Points d'intégration inter-BC (non modifiés ici)

| Contrat partagé | Dépendance BC-05 | Traitement |
|---|---|---|
| Access Profile / rôle Admin (BC-08) | Seul P07 configure | Port `ISignOffAuthorization.CanConfigureDepth` (rôle P07). Adaptateur `AccessGuard` au câblage. **Non réécrit.** |
| Journal d'audit (BC-10) | Trace du changement (avant/après) | Port `ISignOffAuditSink`. **Non réécrit.** |
| Écran administration-acces (BC-08 UI) | Onglet de config profondeur | La config est exposée par le service ; l'intégration UI admin est portée par la lane BC-08. |

## Tests (exécutés — 100 % verts)

| Scénario US-092 | Niveau | Test |
|---|---|---|
| Configuration mono-étape par défaut (portée non réglée) | L2 | `Us092DepthConfigTests` |
| Multi-étapes avec preset DSG→SGM (journalisé avant/après) | L2 | `Us092DepthConfigTests` |
| Interdiction de 0 étape → refus, config précédente conservée | L1/L2 | `Us092DepthConfigTests` |
| Non-admin refusé (abuse) → refus + journalisation | L2 | `Us092DepthConfigTests` |
| Profondeur > max → refus (garde-fou simplicité) | L1 | `Us092DepthConfigTests` |
| État Erreur avec retry : service indisponible | L2 | `Us092DepthConfigTests` |

Commande : `dotnet run --project tests/Modules/SignOff.Tests` → **68 PASS / 0 FAIL**.

## Sécurité

- **Autorisation (SEC-REQ-05)** : configuration réservée à P07 (refus par défaut) ; tentatives
  refusées journalisées.
- **Validation serveur** : entier `>= 1` ; refus de toute config à 0 (la config `>= 1` précédente
  reste en vigueur).
- **Journalisation** : tout changement tracé (auteur, horodatage serveur, avant/après) en append-only.
- **Classification** : la config peut **renforcer** l'approbation sur les documents sensibles, jamais
  la réduire sous 1.

## Décisions déléguées (reportées dans resolutions.json)

- **Portée de configuration** au MVP : clé de portée par **type de cible** (`FinalDocument` / `Package`)
  et clé libre (ex. `Mission:HighLevel`). Presets `SingleStepSgm` (défaut) et `DsgThenSgm`. Le routage
  dynamique complexe reste post-MVP (conforme au périmètre US).
- **MaxDepth = 5** comme garde-fou de simplicité (aucune valeur imposée par les inputs ; choix sûr,
  ajustable par l'Admin/l'architecte).

## Risques et limites

- L'intégration de l'écran admin (onglet profondeur) relève de la lane BC-08 (UI administration) ;
  BC-05 expose le service et le contrat de config.
- Adaptateur EF Core du `ISignOffConfigurationStore` à fournir au scaffold (store en mémoire ici).
