# ADR-013 : Encodage anti-injection au sink de sortie (stockage brut/canonique)

## Status

Accepted — supersede **DEC-0045** (neutralisation au stockage vs affichage).

**Agent**: @developpeur
**Date**: 2026-07-02
**Project**: eDataDoc
**Phase**: G7 remédiation (résidu **R-G5-01**, owner @developpeur)
**Inputs used**:
- `livrables/10-security/reviews/US-030-appsec-review.md` (constat R-G5-01)
- `livrables/11-evaluations/G6-appsec-synthesis.md` (R-G5-01 condition de release)
- `livrables/_governance/decisions/DEC-0045-neutralisation-des-textes-libres-au-stoc.md`
- `livrables/10-security/security-requirements.md` (SEC-REQ-19, AB-08)
- `project/edatadoc/stack.md` (front React/Fluent, assemblage Word OpenXML)

## Context

La revue AppSec G6 (R-G5-01) a relevé une divergence : les textes libres étaient
**encodés en entités HTML au STOCKAGE** (`<script>` persisté en `&lt;script&gt;`) dans quatre
modules (Requests, Planning, Knowledge, Mission). Ce n'était pas une faille XSS active (valeur
inerte), mais un **écart de contrat** avec la stratégie de référence, porteur de deux défauts réels :

1. **Double-encodage à l'affichage.** Le front est **React** (aucun `dangerouslySetInnerHTML` dans
   `src/web`). React ré-échappe automatiquement au rendu : une valeur stockée `&lt;script&gt;`
   s'affiche littéralement `&lt;script&gt;`, et un texte légitime `R&D < 100k€` devient `R&amp;D &lt; 100k€`
   à l'écran. Le stockage pré-encodé **casse l'affichage** des contenus légitimes.
2. **Corruption des documents Word.** Le sink d'assemblage est **OpenXML** (XML, pas HTML). Un titre
   stocké `&lt;script&gt;` produit littéralement le texte `&lt;script&gt;` dans le `.docx` généré.

Le contexte d'échappement (HTML, JSON, XML) n'est **connaissable qu'au sink de sortie**, pas au stockage :
encoder au stockage impose un seul contexte (HTML) à tous les sinks, ce qui est incorrect ici.

## Decision

**Le serveur stocke les textes libres BRUTS et CANONIQUES. L'échappement anti-injection est appliqué
au SINK DE SORTIE, selon le contexte de rendu.**

- **Stockage** : valeur brute. Défense en profondeur = bornage de longueur + neutralisation des
  **caractères de contrôle** (C0/C1, hors `\t` `\n` `\r`). **Aucun encodage HTML.**
- **Sink HTML/DOM** : **React** échappe par défaut toute interpolation (`{value}`). Interdiction
  d'utiliser `dangerouslySetInnerHTML` sur du texte utilisateur (règle de revue front).
- **Sink transport JSON** : `System.Text.Json` (encodeur par défaut, HTML-safe) échappe
  `< > & '` en `< > & '` — la charge est inerte même hors navigateur.
- **Sink Word/XML** : `DocumentFormat.OpenXml` échappe le XML des `Run/Text` lors de l'écriture.

Implémentation : `RequestsText`, `PlanningText`, `KnowledgeText` (`KnowledgePrimitives`), `MissionText`
ne produisent plus d'entités HTML ; elles bornent et neutralisent les caractères de contrôle.

## Alternatives Considered

- **Garder l'encodage au stockage + documenter l'écart** (option B de R-G5-01). **Rejetée** :
  avec un front React, stocker du HTML pré-encodé **garantit** le double-encodage à l'affichage
  (React ré-échappe le `&`). L'exigence R-G5-01 « prouver l'encodage de sortie **sans double-encodage** »
  est alors structurellement inatteignable, et le sink Word reste corrompu.
- **Sanitizer HTML type allow-list (ex. HtmlSanitizer)** au stockage. **Rejetée** : introduit une
  dépendance non approuvée, et reste un encodage mono-contexte inadapté au sink OpenXML. Non nécessaire :
  aucun champ n'accepte de HTML riche au MVP (texte simple).

## Consequences

- **Positif** : plus de double-encodage à l'écran ; documents Word fidèles ; recherche sur valeurs
  canoniques ; conformité OWASP « output encoding, contextuel, au sink ». R-G5-01 **levé**.
- **Preuve exécutée** : abuse cases AB-08 réécrits — stockage brut vérifié + **sérialisation
  `System.Text.Json` prouvant l'échappement du transport** (`Us030CreateTests`, `Us011RegisterTests`,
  `Us023MeetingsTests`). `dotnet test EDataDoc.sln -c Release` = **66/66 PASS, 0 échec**.
- **À charge du front** : tout nouvel affichage de texte utilisateur passe par l'échappement React natif ;
  proscrire `dangerouslySetInnerHTML` sur données utilisateur (à vérifier en revue UI/AppSec).
- **Négatif/dette** : un futur besoin de rendu HTML riche exigerait un sanitizer contextuel dédié
  (dépendance à faire approuver) — hors périmètre MVP.

## Impacted Agents

- **@developpeur** (owner) : implémentation des 4 modules + tests de preuve.
- **@appsec-reviewer** : re-vérification de R-G5-01 (preuve de sortie fournie).
- **@ui-designer / @developpeur (front)** : proscription de `dangerouslySetInnerHTML` sur texte utilisateur.
- **@security-architect** : SEC-REQ-19 précisé (échappement au sink de sortie).
- **@release-judge** : R-G5-01 levé → réévaluation G7 (prérequis @developpeur satisfait).
