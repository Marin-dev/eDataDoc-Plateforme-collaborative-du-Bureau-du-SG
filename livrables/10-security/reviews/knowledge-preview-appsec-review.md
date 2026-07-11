# AppSec Review — Surface d'aperçu du contenu (Knowledge Centre)

**Agent**: @appsec-reviewer
**Date**: 2026-07-04
**Project**: eDataDoc — Plateforme collaborative du Bureau du SG
**Status**: Draft — **revue de conception pré-implémentation** (l'aperçu du contenu réel est
différé jusqu'au câblage du seam BC-04/M365 ; R-G6R-04). Cette revue **cadre les attentes de
sécurité** pour que l'implémentation (T-013) soit testable et sûre par construction.
**Inputs used**:
- `livrables/02-ui/ecrans/apercu-contenu-knowledge-centre.md` (conception @ux, mécanisme de rendu)
- `livrables/_governance/agent-io/answers.json` (Q-0106 = « PDF rendu » serveur)
- `livrables/05-backlog/user-stories/US-081-parcourir-knowledge-centre.md`, `US-082-reutiliser-contenu-anterieur.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-05 refus par défaut, SEC-REQ-10 journalisation)
- `livrables/04-architecture-technique/architecture-applicative.md` (BC-04/M365Gateway, ADR-005, résidence G0 q8)
- `.claude/rules/security.md`, `.claude/rules/quality-gates.md`

---

## 1. Contexte & décision de rendu

L'aperçu du contenu réel dans le Knowledge Centre (F5, US-081/082) n'est pas construit au MVP
(métadonnées seules, décision de périmètre — R-G6R-04). La **conception** est livrée par @ux et
le **mécanisme de rendu** vient d'être tranché par arbitrage humain :

> **Q-0106 (2026-07-04) = « PDF rendu » — PDF rendu côté serveur.** Le contenu M365 est converti
> en PDF **dans la frontière de confiance plateforme/Azure** (via `M365Gateway`/Graph), puis
> servi au front comme flux paginé lecture seule.

Cette revue évalue la **posture de sécurité** de ce choix et fixe les **exigences vérifiables**
que @qa et @appsec devront contrôler à l'implémentation (levée de R-G6R-04, avant production).

## 2. Verdict de la revue de conception

**PASS_WITH_RISK (conception)** — le mécanisme retenu est **le plus favorable à la sécurité**
des trois options envisagées ; aucun défaut de conception bloquant. Les risques résiduels sont
d'**implémentation** (à vérifier au build) et de **disponibilité du seam** (phasing @architecte).

### Pourquoi « PDF rendu serveur » est le choix le plus sûr

| Menace | Graph natif / lien direct | Pages images client | **PDF rendu serveur (retenu)** |
|---|---|---|---|
| Fuite hors frontière (résidence, G0 q8, R-SRC-01) | Risque : viewer/lien tiers | Faible | **Nul** — rendu dans notre frontière, seul le PDF sort vers le front authentifié |
| Contournement du filigrane | Élevé (client) | Élevé (client) | **Faible** — filigrane incrusté serveur dans le PDF |
| Exposition du fichier source natif | Élevée (lien/handle Graph exposé) | Moyenne | **Nulle** — le client ne reçoit qu'un rendu, jamais le fichier ni un handle réutilisable |
| Exfiltration passive (cache disque) | Difficile à contrôler | Difficile | **Contrôlable** — `no-store` + `Content-Disposition: inline` sur classé |

Compromis accepté : **coût CPU de rendu serveur + latence** supérieure au lien natif — atténué
par pagination à la demande (`?page=n`) et re-check d'accès amont. Acceptable pour une surface
de vérification de faible fréquence.

## 3. Checklist AppSec (attendus vérifiables à l'implémentation)

Conforme à `.claude/rules/security.md` — chaque point devient un **critère de test** (T-013 /
preuve L3/UI) :

- [ ] **Contrôle d'accès (SEC-REQ-05, refus par défaut)** — `GET /api/v1/knowledge/entries/{id}/preview`
  ré-applique `IKnowledgeAccessPolicy.CanAccess` (Department + Confidentiality Level) **côté
  serveur AVANT** tout appel `M365Gateway` **et avant** de lancer le rendu PDF (pas de rendu
  spéculatif d'un contenu non autorisé).
- [ ] **Non-divulgation** — deep-link vers une entrée non autorisée ⇒ **`404` neutre**, indistinct
  d'absent ; **jamais `403`** révélateur ; aucun détail (titre, Department, existence) ni dans le
  corps, ni dans les en-têtes, ni dans les temps de réponse (pas d'oracle de timing entre
  « absent » et « interdit »).
- [ ] **Résidence (G0 q8, R-SRC-01)** — le PDF est rendu dans la frontière Azure/plateforme ;
  aucun octet de contenu ne transite par un service tiers/IA ; aucun `<iframe>` externe ; aucun
  lien/handle Graph direct renvoyé au client.
- [ ] **Filigrane serveur** — pour Confidentiel / Fortement confidentiel, filigrane (identité +
  horodatage + niveau) **incrusté serveur dans le PDF**, non retirable côté client.
- [ ] **Anti-cache** — en-têtes `no-store` (+ `Content-Disposition: inline`) sur les niveaux
  classés ; pas de mise en cache disque navigateur du contenu confidentiel.
- [ ] **Journalisation (SEC-REQ-10)** — l'ouverture d'un aperçu classé émet `KnowledgeEntryConsulted`
  (auteur / horodatage / entrée / niveau) ; un accès refusé émet `UnauthorizedEntryAccess`
  (neutre côté UI). Le PDF rendu **ne journalise pas** le contenu lui-même.
- [ ] **Moindre privilège Graph (ADR-005)** — `Sites.Selected` uniquement ; throttling/backoff
  (RT-01) ; pas d'élévation de scope pour le rendu.
- [ ] **Robustesse du convertisseur** — le composant de rendu PDF traite un **fichier source non
  fiable** (contenu M365) : exécuter le rendu en **moindre privilège / sandbox**, avec timeout et
  limites de taille/pages, pour contenir un document malformé ou piégé (DoS, RCE du moteur de
  rendu). Journaliser les échecs de rendu sans exposer d'internes (⇒ `ErrorPreviewState`).
- [ ] **Validation d'entrée** — `{id}` et `?page=n` validés serveur (bornes de pagination ;
  rejet des valeurs hors intervalle sans divulguer le nombre de pages d'un contenu non autorisé).
- [ ] **Pas de fuite d'erreur** — un échec du seam/rendu ⇒ message générique + `Réessayer` ;
  jamais de stack/chemin M365/détail interne dans la réponse.

## 4. Abuse cases à couvrir (QA — au build)

| # | Abuse case | Attendu |
|---|---|---|
| AB-PRV-01 | Deep-link d'aperçu vers une entrée d'un autre Department | `404` neutre, `UnauthorizedEntryAccess` journalisé, aucun rendu déclenché |
| AB-PRV-02 | Aperçu d'un contenu de Confidentiality Level > droits courants | `404` neutre, aucun PDF produit |
| AB-PRV-03 | Tentative de récupérer le fichier source natif / un handle Graph via l'endpoint | Impossible — l'endpoint ne renvoie qu'un PDF rendu ; aucun lien direct |
| AB-PRV-04 | Retrait du filigrane côté client (DOM) sur contenu classé | Sans effet — filigrane incrusté serveur |
| AB-PRV-05 | Pagination hors bornes (`?page=99999`) sur entrée non autorisée | `404` neutre, pas d'oracle sur le nombre de pages |
| AB-PRV-06 | Document source malformé/piégé | Rendu échoue proprement (sandbox/timeout) ⇒ `ErrorPreviewState`, pas de crash serveur |
| AB-PRV-07 | Rejeu du flux PDF classé depuis le cache navigateur après déconnexion | Bloqué par `no-store` ; aperçu indisponible hors session |

## 5. Risques & suivi

- **R-G6R-04 (mitigating)** — aperçu du contenu réel absent au MVP (métadonnées seules). La
  décision de rendu (Q-0106) **fait avancer** la conception vers l'implémentabilité ; le risque
  **reste mitigating** tant que (a) le seam BC-04/M365 n'est pas câblé (phasing @architecte,
  T-014) et (b) l'implémentation (T-013) n'a pas produit la preuve L3/UI + les abuse cases §4.
  Passera `resolved` à la levée conjointe. Owner @po / @ux ; co-revue sécurité @appsec.
- **Nouveau point d'attention sécurité** — **surface du moteur de rendu PDF** (traite du contenu
  non fiable) : à sandboxer / limiter (checklist §3). À confirmer avec @architecte-technique lors
  du cadrage du seam (T-014) et de la sélection du composant de rendu (toute nouvelle librairie
  de rendu PDF = décision de librairie via le protocole avant introduction).

## 6. Required Next Action

1. **@architecte-technique (T-014)** — cadrer la **disponibilité du seam** BC-04/M365 (phase) et
   le **composant de rendu PDF serveur** (moindre privilège/sandbox ; si nouvelle librairie de
   rendu, la faire approuver via le protocole). Le mécanisme (PDF serveur) est **acté**.
2. **@developpeur (T-013)** — implémenter l'endpoint + rendu selon cette checklist et §11 de la
   conception ; fournir la **preuve L3/UI** (aperçu autorisé, `404` neutre, filigrane serveur,
   `no-store`, `EmptyPreviewState`, `ErrorPreviewState`) et les **abuse cases §4**.
3. **@qa** — intégrer AB-PRV-01..07 au plan de vérification de l'aperçu (à exécuter au build).
4. **@appsec-reviewer** — re-revue à l'implémentation, avant levée de R-G6R-04.

## 7. Traçabilité

- **Amont** : Q-0106 (answers.json), conception `02-ui/ecrans/apercu-contenu-knowledge-centre.md`,
  US-081/082, `security-requirements.md` (SEC-REQ-05/10), `architecture-applicative.md` (BC-04/M365).
- **Aval** : T-013 (implémentation), T-014 (cadrage seam), R-G6R-04 (levée conditionnée).
- Matrice : chaîner R-G6R-04 → conception → **cette revue** → implémentation → tests → levée.
