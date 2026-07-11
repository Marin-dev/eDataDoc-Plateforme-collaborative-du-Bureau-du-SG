# AppSec Review - US-011

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/Planning/Application/RegisterEngagementService.cs`
- `src/Modules/Planning/Domain/Engagement.cs`, `PlanningPrimitives.cs` (`PlanningText`)
- `src/Modules/Planning.Tests/Tests/Us011RegisterTests.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-19/27/30, AB-08)
- `livrables/_governance/decisions/DEC-0045`
**Status**: PASS_WITH_RISK

## Périmètre & données sensibles

Enregistrement d'une invitation en `Engagement` Pending : champs libres Title/Country/Location, type fermé, DateRange, niveau de confidentialité (C0..C3). Données : un engagement C2/C3 peut porter l'agenda restreint du SG. Frontière = commande applicative depuis formulaire.

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès rôle | Conforme | `RegisterEngagementService.cs:53` (`CanRegisterInvitation` = P05, refus par défaut) ; test `Us011RegisterTests.cs:76-84` (P02 → Forbidden + audit `RegisterInvitation`/Denied) |
| Validation aux frontières (type/longueur) | Conforme | `Engagement.Register` neutralise Title/Country/Location (`Engagement.cs:71-73`) ; bornes 200/100/200 (`PlanningPrimitives.cs:85`, `Engagement.cs:72-73`) ; type dans ensemble fermé (`Engagement.cs:68-69`) ; DateRange validé (`DateRange.Create`) ; tests `Us011RegisterTests.cs:42-62` |
| Invariants de domaine | Conforme | R-ENG-01 DateRange ; EngagementType fermé rejeté serveur (`Us011RegisterTests.cs:53-62`) |
| Secrets non commités | N/A | Aucun secret |
| Journal sans données sensibles | Conforme | Audit porte Type/Confidentiality, pas le contenu (`RegisterEngagementService.cs:84-86`) |
| Erreurs sans fuite | Conforme | `PlanningValidationException` message serveur, service renvoie `Invalid(field,...)` (`RegisterEngagementService.cs:69-72`) ; commentaire non-divulgation `PlanningPrimitives.cs:6-8` |
| Dépendances/appels externes | Conforme | Aucun appel sortant |
| Bornes de ressources (SEC-REQ-27) | Écart mineur | Longueurs bornées ; pas de garde anti-création massive au niveau service (attendue à la gateway) |
| Test négatif/abuse | Conforme | AB-08 XSS + rôle non habilité (`Us011RegisterTests.cs:64-84`) |

## Abuse cases

**AB-08 — XSS stocké dans Title** : test réel `Us011RegisterTests.cs:64-74`. Charge `<script>alert(1)</script>Sommet` → enregistrement accepté, `Title` ne contient PAS `<script>`, contient `&lt;script&gt;`. Résultat : neutralisé à l'enregistrement (inerte). Exécution réelle : `dotnet test src/Modules/Planning.Tests` → 5/5 réussi.

Note visibilité : la lecture C2/C3 (agenda confidentiel) relève de la garde de lecture calendrier (R-ENG-03, SEC-REQ-08) et non de cette US d'écriture ; hors périmètre de cette revue.

## Constats critiques

- **Anti-XSS testé au stockage** : `PlanningText.Sanitize` (`PlanningPrimitives.cs:91-107`) encode `& < > " '`, vérifié par le test d'inertie.
- **Même écart DEC-0045 / `dev-antixss-defense`** que US-030/032 : encodage au **stockage** au lieu de « brut + encodage à la sortie ». Risque de double-encodage à l'affichage, pas de faille active. L'encodage de sortie primaire n'est pas prouvé ici (pas de front dans le périmètre).

## Résidus (owner)

- **R-G5-01 — Encodage au stockage vs DEC-0045** : Owner @developpeur (aligner ou documenter l'écart) ; encodage sortie à prouver à l'intégration front.
- **R-G5-05 — Abus de ressources (SEC-REQ-27)** : Owner @architecte-technique / @devops (rate limiting gateway).

## Décision

**PASS_WITH_RISK** — Autorisation serveur (P05 seul), validation et neutralisation testées. Résidus non bloquants : alignement anti-XSS avec DEC-0045 (double-encodage) et borne de ressources SEC-REQ-27.
