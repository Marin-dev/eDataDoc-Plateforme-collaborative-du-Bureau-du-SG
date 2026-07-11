# AppSec Review - US-030

**Reviewer**: @appsec-reviewer
**Date**: 2026-07-02
**Project**: eDataDoc
**Inputs used**:
- `src/Modules/Requests/Application/CreateInputRequestService.cs`
- `src/Modules/Requests/Domain/InputRequest.cs`
- `src/Modules/Requests/Domain/RequestsPrimitives.cs` (`RequestsText`, `Deadline`)
- `src/Modules/Requests/Application/RequestsPolicies.cs`
- `src/Modules/Requests.Tests/Tests/Us030CreateTests.cs`, `TestHarness.cs`
- `livrables/10-security/security-requirements.md` (SEC-REQ-19/27/30, AB-08)
- `livrables/_governance/decisions/DEC-0045` (neutralisation au stockage/affichage)
**Status**: PASS_WITH_RISK

## Périmètre & données sensibles

Création d'une `InputRequest` avec champs texte libres (Title, Deliverables, Topic, Audience, TypeOfSpeech, Length, Comments, MeetingRef), Departments ciblées, échéance et classification (C1..C3 hérités par les Drafts). Données : contenu de briefing potentiellement C2/C3, identités de Departments. Frontière = commande applicative depuis un formulaire (entrées non fiables).

## Checklist AppSec

| Item | Verdict | Preuve |
|---|---|---|
| Contrôle d'accès rôle/ownership | Conforme | `CreateInputRequestService.cs:59` refus par défaut via `RequestsCommandPolicy.CanCreateRequest` (matrice BC-08) ; test `Us030CreateTests.cs:89-92` (P04 → Forbidden + audit) |
| Validation aux frontières (type/longueur/format) | Conforme | `InputRequest.Create` neutralise/borne tous les champs (`InputRequest.cs:87-94`) ; bornes `RequestsText.MaxTitleLength=200 / MaxLongTextLength=4000` (`RequestsPrimitives.cs:138-139`) ; champs requis + ≥1 Department (`InputRequest.cs:96-98`) ; test `Us030CreateTests.cs:39-50` |
| Invariants de domaine protégés | Conforme | Dédup Departments (`InputRequest.cs:108-115`), échéance strictement future (`Deadline.Create`, `RequestsPrimitives.cs:114-119`), classification dans l'ensemble (`InputRequest.cs:100-101`) |
| Secrets non commités | N/A | Aucun secret dans ce chemin |
| Journal sans données sensibles | Conforme | Audit ne porte que compteur/classification (`CreateInputRequestService.cs:103-111`, `Detail=Departments=N`), jamais le texte |
| Erreurs sans fuite interne | Conforme | `RequestsValidationException` message serveur ; le service renvoie `Invalid(field,...)` sans stack (`CreateInputRequestService.cs:82-90`) ; commentaire non-divulgation `RequestsPrimitives.cs:6-9` |
| Dépendances/appels externes raisonnables | Conforme | Aucun appel sortant |
| Test négatif/abuse présent | Conforme | AB-08 XSS + P04 refusé (`Us030CreateTests.cs:72-93`) |
| Bornes de ressources (SEC-REQ-27) | Écart mineur | Longueur des champs bornée ; **nombre de Departments ciblées non borné** — pas de plafond sur la taille de `TargetDepartmentCodes` (chaque code génère un Draft, `InputRequest.cs:109-115`). Pas de garde anti-création massive à ce niveau (attendu au niveau HTTP/gateway) |

## Abuse cases

**AB-08 — XSS stocké dans un champ libre** : test réel `Us030CreateTests.cs:72-84`. Charge `<script>alert('x')</script>` dans Comments → création acceptée, `Comments` ne contient PAS `<script>` et contient `&lt;script&gt;`. Résultat : neutralisé à l'enregistrement (valeur inerte). Exécution réelle : `dotnet test src/Modules/Requests.Tests` → 8/8 réussi (scénarios internes tous PASS).

## Constats critiques

- **Stratégie anti-XSS effectivement testée** : oui côté stockage. `RequestsText.SanitizeCore` (`RequestsPrimitives.cs:157-170`) encode `& < > " '`. Le test vérifie l'inertie de la valeur stockée.
- **Écart avec DEC-0045 / décision `dev-antixss-defense`** : la stratégie de référence est **stockage brut + encodage contextuel à la sortie** (défense primaire), validation à l'entrée en défense en profondeur. Ici le code **encode au stockage** (`&lt;script&gt;` est persisté). Conséquence : **risque de double-encodage** si la couche de rendu ré-encode à la sortie (affichage de `&amp;lt;script&amp;gt;`). Ce n'est pas une faille XSS (la valeur reste inerte) mais un **écart de contrat** avec la décision et une dette de correction d'affichage. L'encodage de sortie « preuve primaire » n'est PAS testé ici (pas de couche front dans le périmètre) → à prouver à l'intégration.
- Injection de template : non applicable (pas de moteur de template serveur sur ces champs au MVP).

## Résidus (owner)

- **R-G5-01 — Encodage au stockage vs décision « brut + sortie »** : divergence d'implémentation avec DEC-0045/`dev-antixss-defense`. Risque = double-encodage à l'affichage, pas de faille active. Owner : @developpeur (aligner : soit stocker brut et encoder à la sortie, soit documenter formellement l'écart). Mitigation : l'encodage de sortie doit être prouvé à l'intégration front.
- **R-G5-05 — Abus de ressources (SEC-REQ-27)** : nombre de Departments/créations non borné au niveau service. Owner : @architecte-technique / @devops (rate limiting + plafond à la gateway).

## Décision

**PASS_WITH_RISK** — Validation d'entrée et neutralisation solides et testées ; autorisation serveur correcte. Résidus non bloquants : alignement anti-XSS avec DEC-0045 (double-encodage) et borne de ressources SEC-REQ-27, tous deux détenus et hors périmètre unitaire.
