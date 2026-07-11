# Implémentation US-072 : Publier / dépublier un Mission Report (admins uniquement)

**Agent**: @developpeur (lane BC-06 — Knowledge & Archive)
**Date**: 2026-07-02
**[INTÉGRATION inter-BC : BC-08]**
**Inputs used**:
- `livrables/05-backlog/user-stories/US-072-publier-depublier-report.md`
- `livrables/03-architecture-metier/domain-model.md` (§BC-06 R-REP-02/03)
- `livrables/02-ui/ecrans/capture-decisions-archivage.md`, `administration-acces.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-09)

## Contexte
La visibilité org-wide d'un Mission Report n'est accordée qu'après publication, réservée aux admins
DataDoc (P07) et réversible.

## Scope livré
`Publish` / `Unpublish` réservés P07 (garde serveur), transitions réversibles, journalisation
acteur/transition/horodatage, et conditionnement de la visibilité org-wide (croisé avec le Knowledge
Centre : un report Unpublished n'apparaît jamais).

## Bounded Context et couches ciblées
BC-06 (owner du `MissionReport.publicationStatus`) ; **intégration BC-08** pour la garde de rôle
(action `PublishReport`/`UnpublishReport` déjà présente dans l'`AccessAction` de BC-08) et pour la
diffusion org-wide (consommée par BC-07/BC-08). L'autorisation fine est déléguée par port ; BC-08
n'est PAS réécrit.

## Changements code
| Fichier | Changement |
|---|---|
| `src/Modules/Knowledge/Domain/MissionReport.cs` | `Publish`/`Unpublish` (gardes machine à états, publishedBy/At) |
| `src/Modules/Knowledge/Application/MissionReportService.cs` | `Publish`/`Unpublish` : garde P07 (R-REP-03), transitions, audit |
| `src/Modules/Knowledge/Application/KnowledgePolicies.cs` | `CanPublishOrUnpublish` (P07 uniquement) |

## Tests
| Niveau | Commande | Résultat |
|---|---|---|
| L1/L2 | `dotnet run --project src/Modules/Knowledge.Tests -c Release` | PASS (section US-072) |

Scénarios couverts : publication d'un report enrichi (org-wide, journalisée), dépublication
réversible (retrait org-wide immédiat), **non-admin refusé (abuse AB-05)** + journalisé + statut
inchangé, **visibilité org-wide conditionnée à Published** (via Knowledge Centre : invisible avant,
visible après), permission refusée pour non-P07, transition invalide (publier un report non enrichi
→ Conflict), état Erreur avec reprise.

## Sécurité
- **SEC-REQ-09 / R-REP-03** : seuls les P07 publient/dépublient ; toute autre tentative refusée
  côté serveur + journalisée (`SecurityEvent:UnauthorizedPublication`). L'action n'est pas offerte
  dans l'UI des autres rôles (handoff UI), mais la garde est **serveur** (pas seulement UI).
- Transitions validées au regard de l'état courant (pas de publish d'un report inexistant/non
  enrichi ; pas de double publish) → `Conflict`.
- Journalisation `MissionReportPublished` / `MissionReportUnpublished` (acteur, transition,
  horodatage) — support d'audit R-AUD-01.
- Classification : une fois Published, le report devient org-wide ; la cohérence C0/C1 relève de
  l'enrichissement (non nominatif) et de la revue @appsec.

## Point d'intégration inter-BC (BC-08 / BC-07)
- La garde de rôle s'appuie sur le contrat BC-08 (rôle P07). L'adaptateur réel de
  `IMissionAccessPolicy`/matrice reste possédé par BC-08.
- La diffusion org-wide après publication est consommée en aval (recherche BC-07, consultation).
  Ici, le conditionnement est démontré via le read model Knowledge Centre (US-081) : R-REP-02 est
  garanti côté serveur (le reader exclut tout report non Published).

## Commandes / URLs de vérification
Voir `/livrables/00-contexte/infrastructure-locale.md`. Harnais console autonome (sortie 0 = verts).

## Risques et limites
- Publication planifiée/différée et publication segmentée hors périmètre (post-MVP).
- Granularité des droits P07 (un seul rôle admin vs distinction publication/administration) :
  question ouverte renvoyée @security-architect (G3) — voir écran `capture-decisions-archivage.md`.
