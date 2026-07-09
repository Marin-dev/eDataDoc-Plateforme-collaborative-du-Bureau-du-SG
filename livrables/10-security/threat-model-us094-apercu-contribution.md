# Threat Model - Aperçu d'une contribution au contrôle (US-094 / ADR-034)

**Agent**: @security-architect
**Date**: 2026-07-08
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Statut**: Accepted
**Risque adressé**: R-US094-02 (décision humaine — threat model ciblé)
**Inputs used**:
- `livrables/_governance/decisions/ADR-034-apercu-contribution-controle-niveau1-metadonnees-safelink.md`
- `livrables/05-backlog/user-stories/US-094-apercu-contribution-avant-validation.md`
- `livrables/06-dev/vertical-slices/US-094-impl.md`
- `src/Modules/Requests/Application/ContributionReviewService.cs` (query `GetContributionPreview`, lecture réelle)
- `src/Modules/Requests/Application/RequestsResults.cs` (read models `ContributionPreview`, `PreviewAttachment`)
- `src/Host/EDataDoc.Api/Endpoints/RequestsApiEndpoints.cs` (endpoint preview)
- `project/edatadoc/security-context.md` ; `livrables/10-security/security-requirements.md` (SEC-REQ-15/19/20) ; `livrables/10-security/threat-model.md` (T-01..16, AB-01)

## Scope

Threat model ciblé de l'endpoint additif introduit par US-094 Niveau 1 (ADR-034) :

```
GET /api/v1/missions/{missionId}/contributions/{contributionId}/preview
```

Il expose désormais, pour **une contribution individuelle** au statut `Submitted` (pré-assemblage),
le **texte intégral neutralisé** de la contribution (au lieu de l'extrait de 280 caractères de la file
US-039), la **liste des métadonnées de pièces jointes** (nom / type MIME / taille) et le **lien source
US-046** (`SourceFileLink`). Le grain est la contribution, distinct du read model d'aperçu consolidé
(US-045, clé par version). Hors scope : rendu binaire des pièces jointes (Niveau 2, post-MVP), décisions
Valider/Renvoyer (US-039/US-034 inchangées).

Le déclencheur du threat model est l'**élargissement de la surface de fuite C3** : passer d'un extrait
tronqué au texte intégral augmente le volume de contenu confidentiel restitué par requête.

## Assets

| # | Asset | Classification | Enjeu |
|---|---|---|---|
| A1 | Texte intégral d'une contribution | C2 par défaut, **C3** si confidentielle (hérité US-032) | Confidentialité — contenu de briefing avant consolidation |
| A2 | Métadonnées de pièces jointes (nom, type MIME, taille) | Sensibilité du **nom de fichier** (peut révéler sujet/personne) | Confidentialité de second ordre |
| A3 | `AttachmentRef.ContentRef` (chemin de stockage interne M365/SharePoint) | Interne — **non validé** par la liste blanche US-046 | Fuite de chemins internes / contournement du contrôle de lien |
| A4 | Existence d'une contribution / d'un Department hors périmètre | Confidentiel (non-divulgation) | Éviter l'oracle d'existence (AB-01) |
| A5 | Piste d'audit de consultation (`ContributionPreviewOpened`) | Interne — auditabilité (D1/DEC-0022, rétention audit 3 ans) | Traçabilité qui/quand/quelle contribution |

## Actors

| Acteur | Légitimité sur l'aperçu | Attente |
|---|---|---|
| P03 DataDoc, **habilité** sur la mission et le Department | Autorisé | 200 + texte intégral |
| P03 DataDoc, **hors périmètre** Department | Non autorisé sur cette contribution | 404 **neutre**, journalisé |
| P04 Contributeur / P05 Support-Coordinator | Jamais autorisé au contrôle | 403, journalisé |
| Acteur non authentifié | Aucun accès | Rejeté (au MVP : auth simulée par profil, TB-1 faible — OR-01/HS4) |
| Initié malveillant (énumération d'ID / IDOR) | — | Ne doit obtenir aucun oracle |
| P03 habilité **abusant de son accès légitime** (moissonnage de masse) | Autorisé unitairement | Détectable a posteriori (audit) |

## Trust Boundaries

- **TB-1 Navigateur ↔ API** : au MVP l'auth est **simulée par profil** (pas d'IdP réel — OR-01, HS4).
  Frontière faible en soi ; l'**AuthZ est néanmoins appliquée côté serveur** (voir TB-2). Garde-fou
  anti-prod SEC-REQ-02 déjà tracé. IdP réel = post-MVP (DEC-0077).
- **TB-2 Host ↔ Application (`ContributionReviewService`)** : **frontière de confiance réelle**. L'endpoint
  (`RequestsApiEndpoints.cs`) résout le profil et **délègue** au service (ADR-001) ; aucune décision
  d'autorisation n'est prise dans l'UI ni dans l'endpoint. C'est ici que jouent les gardes.
- **TB-3 Application ↔ Stores** (`IContributionStore`, `IInputRequestStore`) : lecture seule ; in-memory
  au MVP, Azure SQL / M365 en cible. Aucun flux binaire de pièce jointe (aucun port d'octets — ADR-034).
- **TB-4 Sink d'affichage React** : le texte est **neutralisé au stockage** (SEC-REQ-19) et **échappé au
  rendu** (ADR-013). Le contrat client `ContributionPreviewView` **n'a structurellement pas** de `ContentRef`.

## Threats And Mitigations

| # | Asset | Actor | Boundary | Threat | Mitigation existante (code vérifié) | Risque résiduel |
|---|---|---|---|---|---|---|
| TM-1 | A1 | P04 / P05 | TB-2 | Broken access control : un profil non-décideur ouvre l'aperçu de contrôle | `CanReviewContributions(actor.Role)` → **403** + `AuditDenied("PreviewContribution")` (append-only) | **Faible** |
| TM-2 | A1/A2/A4 | P03 hors périmètre | TB-2 | Accès hors périmètre Department (fuite C2/C3 d'un autre Department) | `RequestsCloisonnement.CoversDepartment` → **404 NEUTRE** + `AuditDenied` (non-divulgation AB-01) | **Faible** |
| TM-3 | A4 | Initié / IDOR | TB-2 | Énumération de `contributionId` pour inférer l'existence d'une contribution/mission/Department | Introuvable **OU** id invalide **OU** autre mission **OU** hors périmètre → **le MÊME 404 neutre** (aucun oracle) | **Faible** |
| TM-4 | A1 | P03 habilité (guard bypass hypothétique) | TB-2 | Fuite C3 accrue : texte intégral (vs 280 car.) restitué si une garde échoue | Mêmes gardes réutilisées que `ListForReview`/`ValidateContribution` (couverture testée `Us094PreviewTests`) ; aucune surface d'AuthZ nouvelle | **Faible-moyen** (surface intrinsèque, réalisée seulement si garde défaillante) |
| TM-5 | A3 | Tout appelant | TB-4 | Fuite de `ContentRef` (chemin interne) / contournement liste blanche US-046 via un lien cliquable | `ContributionPreview`/`PreviewAttachment` **n'ont aucun champ `ContentRef`** (structurel) ; seul `SourceFileLink` (schéma en liste blanche) sort ; test sentinelle `DO-NOT-LEAK` back + front | **Faible** |
| TM-6 | A1 | Contributeur malveillant (contenu piégé) | TB-4 | XSS / contenu actif injecté via le texte de contribution | Neutralisé au stockage (SEC-REQ-19) + échappé par React au sink (ADR-013) ; `FullContent` transporté inerte | **Faible** |
| TM-7 | A1/A2 | Plateforme | TB-3 | Exfiltration hors résidence (viewer binaire / service externe) | **Aucun flux d'octets serveur** ; aucun appel binaire externe ; rendu binaire renvoyé post-MVP (G0 q8 / ADR-013 / ADR-030) | **Faible** |
| TM-8 | A5 | Exploitant sécurité | TB-2 | Journalisation insuffisante : consultation C3 non traçable / non alertable | Consultation journalisée **systématiquement** (`ContributionPreviewOpened`, qui/quand/quelle contribution, sans le contenu) ; refus append-only | **Moyen** — l'entrée d'audit **ne porte pas** le niveau de classification (C2/C3) : le tri/alerte ciblée sur consultations **C3** est plus difficile |
| TM-9 | A1 | P03 habilité (abus d'accès légitime) | TB-2/TB-4 | Moissonnage de masse : un décideur habilité ouvre en série les aperçus de son périmètre pour exfiltrer du texte C3 (copie écran) | Contrôle **détectif** : chaque ouverture est journalisée. Aucun contrôle **préventif** (pas de limitation de débit, pas de watermark, pas de revue d'accès périodique) | **Moyen** — inhérent au rôle P03 (habilité à réviser tout son périmètre) |

## Security Requirements For Backlog

Exigences **satisfaites en l'état** par le code livré (traçabilité US-094 §Exigences sécurité) :

- **SR-P1 (AuthZ serveur)** — seul P03 habilité obtient 200 ; P04/P05 → 403. **Satisfaite** (TM-1).
- **SR-P2 (Cloisonnement Department)** — hors périmètre → 404 neutre, jamais 403 révélateur. **Satisfaite** (TM-2).
- **SR-P3 (Non-oracle)** — introuvable / hors périmètre / autre mission indistincts (404 neutre unique). **Satisfaite** (TM-3).
- **SR-P4 (Non-exposition `ContentRef`)** — read model sans `ContentRef` ; seul `SourceFileLink` (liste blanche) sort. **Satisfaite** (TM-5).
- **SR-P5 (Neutralisation au sink)** — texte inerte, échappé au rendu, aucun binaire actif. **Satisfaite** (TM-6).
- **SR-P6 (Résidence des données)** — aucun appel binaire/externe. **Satisfaite** (TM-7).
- **SR-P7 (Journalisation de consultation + refus, append-only, sans contenu)** — **Satisfaite** (TM-8), avec la réserve de granularité ci-dessous.

Durcissements **non bloquants** (recommandés, post-MVP ou opportunistes) :

- **SR-H1 (audit granulaire C3)** — enrichir l'entrée `ContributionPreviewOpened` du **niveau de classification**
  (C2/C3) pour permettre le tri et l'alerte ciblés sur les consultations C3. Petit durcissement CODE, améliore
  le contrôle détectif de TM-8. → tâche `@developpeur` (non bloquante).
- **SR-H2 (surveillance de volume / abus d'accès légitime)** — alerte sur volume anormal de consultations
  d'aperçu par un même P03 (détectif) ; à traiter côté observabilité/SIEM lors du durcissement audit global
  (dépend de OR-06 / @devops). Adresse TM-9.
- **SR-H3 (watermark / revue d'accès périodique)** — mesures dissuasives contre le moissonnage (watermark
  visuel d'aperçu, revue périodique des habilitations P03). **Post-MVP**, à arbitrer si la volumétrie C3 croît.
- **SR-H4 (liens sûrs par pièce jointe)** — étendre la validation US-046 à `AttachmentRef` pour un jour offrir
  un lien par pièce jointe sans exposer `ContentRef`. **Post-MVP** (dette assumée ADR-034).

## Conclusion — risque résiduel R-US094-02

**Le résiduel est ACCEPTABLE en l'état : les mitigations sont suffisantes pour le MVP ; aucun durcissement
CODE n'est bloquant.**

Les menaces **nommées** par R-US094-02 sont couvertes par des mitigations **préventives, réelles et testées** :

- fuite C3 hors périmètre → gardes serveur P03 (403) + cloisonnement Department (404 neutre) réutilisées et
  couvertes par tests (TM-1, TM-2, TM-4) ;
- IDOR / oracle d'existence → 404 neutre unique, aucun oracle (TM-3) ;
- exposition de `ContentRef` → structurellement impossible dans le read model, testée par sentinelle (TM-5) ;
- injection au sink et exfiltration hors résidence → neutralisation ADR-013 + absence de flux binaire (TM-6, TM-7) ;
- journalisation → consultation et refus systématiquement tracés, append-only (TM-8).

Deux résiduels **moyens** subsistent et sont **acceptés** pour le MVP, avec durcissements non bloquants tracés :

1. **Granularité d'audit (TM-8 / SR-H1)** : l'entrée d'audit ne porte pas le niveau C2/C3 → alerte ciblée C3
   plus difficile. Durcissement CODE léger recommandé → tâche `@developpeur` **non bloquante**.
2. **Abus d'accès légitime / moissonnage (TM-9 / SR-H2, SR-H3)** : inhérent au rôle P03 (habilité à réviser
   tout son périmètre) ; couvert en **détectif** par l'audit, la surveillance de volume et le watermark
   relèvent du durcissement observabilité post-MVP (OR-06 / @devops).

Aucun de ces résiduels ne justifie de **bloquer** US-094 : le contrôle préventif d'accès et de non-fuite est
complet et vérifié en code. Le durcissement CODE (SR-H1) est **souhaitable mais non requis** pour l'acceptation
— routé en tâche non bloquante au `@developpeur`. R-US094-02 passe **accepted** (mitigations en place, résiduel
explicitement porté).

## Open Risks

- **OR-US094-A** — abus d'accès légitime P03 (moissonnage C3) : détectif seulement au MVP ; préventif
  (rate-limit/watermark/revue d'accès) post-MVP. Owner résiduel : `@security-architect` (durcissement) + `@devops` (observabilité, OR-06).
- **OR-US094-B** — audit sans niveau de classification : à durcir (SR-H1, tâche `@developpeur` non bloquante).
- **Rappel MVP** — auth simulée par profil (TB-1 faible, OR-01/HS4) : l'AuthZ serveur reste appliquée ;
  garde-fou anti-prod SEC-REQ-02 ; IdP réel post-MVP (DEC-0077).
```

