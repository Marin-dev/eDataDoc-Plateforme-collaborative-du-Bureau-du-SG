# US-092 : Configurer la profondeur du workflow de sign-off

**Epic**: EPIC-09 — Administration, Acces & Publication
**Feature**: F09.1 — Administration des acces
**Persona**: P07 — Admin
**Bounded Context**: BC-05 — Sign-off & Approval / BC-08 — Access & Confidentiality
**Aggregate(s) touchés**: SignOff (config), AccessProfile
**Priorité**: Should
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Full-stack

## User Story
En tant qu'Admin, je veux configurer la profondeur du workflow de Sign-off (multi-etapes, 1..N), afin d'adapter le nombre d'approbations requises par type de document ou de mission, tout en gardant le workflow le plus simple possible par defaut.

## Contexte
Le workflow le plus simple possible est vise : le DEFAUT est mono-etape (une seule approbation avant transmission). Un preset DSG -> SGM est disponible pour les cas a deux etapes. La profondeur est parametrable par type de document / mission. Le systeme ne doit JAMAIS autoriser 0 etape : au moins une approbation est requise avant toute transmission. Les regles de routage dynamiques complexes sont post-MVP.

## Invariants / règles métier
- R-SGN-04 : la profondeur du Sign-off est configurable de 1 a N etapes.
- Defaut = mono-etape ; preset DSG -> SGM disponible.
- Contrainte forte : minimum 1 etape d'approbation ; une configuration a 0 etape est interdite.
- Seul un Access Profile de Role Admin (P07) peut modifier la configuration de Sign-off.

## Exigences non fonctionnelles
- Etats couverts : Chargement, Vide, Erreur (avec retry), Succes.
- Accessibilite AA ; libelles FR, entites EN (Sign-off, Access Profile, Mission Report).
- La configuration s'applique par type de document / mission de facon lisible.

## Exigences sécurité
- **Autorisation** : seule P07 configure la profondeur du Sign-off ; refus par defaut pour tout autre role.
- **Validation** : profondeur validee cote serveur (entier >= 1) ; refus de toute config a 0 etape.
- **Journalisation / audit** : tout changement de configuration de Sign-off est journalise (auteur, horodatage, avant/apres).
- **Classification** : C0..C3 respectee ; la config peut renforcer l'approbation sur les documents sensibles mais ne la reduit jamais en dessous de 1.
- **Abuse case** : un non-admin qui tente de modifier la config Sign-off est refuse et journalise.

## Découpage Back / Front
- **Back** : configuration serveur de la profondeur du Sign-off par type de document / mission (1..N, R-SGN-04), reservee au Role Admin P07, refus par defaut ; defaut mono-etape et preset DSG -> SGM (2 etapes ordonnees) ; validation stricte (entier >= 1, refus de toute config a 0 etape ; la config ne reduit jamais l'approbation en dessous de 1) ; conservation de la config precedente valide en cas de rejet ; journalisation avant/apres de tout changement et des tentatives non-admin refusees.
- **Front** : ecran `02-ui/ecrans/administration-acces.md` ; etats **Chargement**, **Vide**, **Erreur** (avec retry), **Permission refusee** (ecran d'administration reserve a P07 : sortie proposee, sans divulgation de la config de Sign-off), plus **Succes**. Composants `02-ui/ui-kit/` (selecteur de profondeur, application du preset, formulaire par type de document/mission, etats vides/erreur).

## Critères d'acceptation
Préfixer chaque scénario par `[serveur]` ou `[front]` pour rendre visible la couche testée.
```gherkin
Scenario: [serveur] Configuration mono-etape par defaut
Given je suis authentifie en Admin (P07)
When je consulte la configuration de Sign-off d'un type de document sans reglage specifique
Then la profondeur affichee est mono-etape (1)

Scenario: [serveur] Configuration multi-etapes avec preset
Given je suis Admin (P07)
When j'applique le preset DSG -> SGM a un type de mission
Then la profondeur enregistree est de 2 etapes dans cet ordre
And le changement est journalise (avant/apres)

Scenario: [serveur] Interdiction de 0 etape (invariant)
Given je suis Admin (P07)
When je tente d'enregistrer une profondeur de Sign-off egale a 0
Then l'enregistrement est refuse avec un message clair
And la configuration precedente (>= 1) reste en vigueur

Scenario: [serveur] Non-admin refuse (abuse)
Given je suis authentifie avec un Access Profile NON Admin
When je tente de modifier la configuration de Sign-off
Then l'action est refusee et journalisee

Scenario: [front] Etat Erreur avec retry
Given le service de configuration est indisponible
When j'ouvre la configuration de Sign-off
Then un etat Erreur s'affiche avec une action de reessai
```

## Note de périmètre MVP — surface front sign-off (arbitrage @po, T-012, 2026-07-04)
La recette G6R (`09-feedback/recette-acceptation.md` §4, Lane F, réserve (b)) relève un écart entre
la profondeur **« 1..N »** annoncée par R-SGN-04 et la surface **front** livrée, qui n'offre que
**2 presets** (défaut mono-étape + preset DSG → SGM à 2 étapes).

**Arbitrage @po (non bloquant préversion)** : pour le MVP / la préversion de feedback, la surface
front **défaut mono-étape + preset DSG → SGM (2 étapes)** est **suffisante et conforme** au critère
directeur K10 (« workflow le plus simple possible ») et à la priorité **Should** de cette US. Le
**moteur back reste bien 1..N** (R-SGN-04, invariant ≥ 1 étape) : aucune régression fonctionnelle,
seule la surface de configuration est volontairement bornée aux 2 cas réels observés (~20 Departments,
volumétrie moyenne). Un **éditeur de profondeur arbitraire 1..N côté front** (composition libre
d'étapes ordonnées par type de document/mission) est **post-MVP** : à ouvrir seulement si un besoin
métier d'une profondeur ≥ 3 est constaté pendant la préversion. Suivi : **R-G6R-08** (low, @po).

## Hors périmètre
- Regles de routage dynamiques complexes (conditions, branchements) — post-MVP.
- Delegation / substitution d'approbateur automatique (post-MVP).
- **Éditeur front de profondeur arbitraire 1..N** (au-delà du défaut mono-étape et du preset DSG → SGM à 2 étapes) — post-MVP (voir Note de périmètre MVP ci-dessus).

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/ecrans/administration-acces.md
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-05, BC-08) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-05)
