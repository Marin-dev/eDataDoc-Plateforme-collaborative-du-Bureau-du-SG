# US-004 : Journal d'audit append-only des evenements significatifs

**Epic**: EPIC-00 — Socle, Acces simule & Transverses
**Feature**: F00.3 — Audit & Notifications transverses
**Persona**: Systeme (consomme par P07 — Admin / audit)
**Bounded Context**: BC-10 — Audit & Traceability
**Aggregate(s) touchés**: Audit Trail (log immuable)
**Priorité**: Must
**Statut**: Prête
**Complexité estimée**: M
**Portée technique**: Back-only

## User Story
En tant que systeme, je veux enregistrer les evenements significatifs dans un journal d'audit append-only, en lecture seule, afin que P07/audit puisse retracer qui a fait quoi et quand sans possibilite de falsification.

## Contexte
Le composant AuditTrail (libelle FR "Journal d'audit", canonique EN `Audit Trail` en tooltip/aria-label) enregistre de maniere immuable les evenements significatifs : changements de statut de mission, approbations (qui / quand / version), publications et depublications. Le journal est en lecture seule cote consommateur (P07). Chaque entree est horodatee par une source serveur de confiance.

## Invariants / règles métier
- R-AUD-01 : chaque evenement significatif produit exactement une entree d'audit, append-only.
- R-MIS-05 : les transitions de statut de mission et les approbations sont tracees avec l'acteur, l'horodatage et la version concernee.
- Le journal est append-only : aucune modification ni suppression d'entree existante n'est possible.
- Retention : les entrees d'audit sont conservees 3 ans (DEC-0022) ; toute purge en fin de retention est elle-meme tracee.

## Exigences non fonctionnelles
- Aucune perte d'evenement d'audit : mecanisme outbox + idempotence garantissant qu'un evenement significatif est journalise exactement une fois, meme en cas de rejeu.
- Lecture du journal filtree par droits (P07/audit), avec etats **Chargement** (skeleton), **Vide** (guidant) et **Erreur** (reprise) cote composant AuditTrail.
- Accessibilite : composant AuditTrail lisible au clavier, libelles FR + canonique EN en aria-label.

## Exigences sécurité
- **Autorisation attendue** : la lecture du journal est reservee aux roles habilites (P07/audit) via la garde serveur (US-003). Aucun role ne peut ecrire directement ni modifier le journal.
- **Validation des entrees** : les evenements journalises proviennent de sources internes de confiance ; les champs (acteur, type, version, cible) sont valides avant ecriture.
- **Journalisation/audit** : le journal EST le work product ; il ne doit contenir que des metadonnees d'evenement, pas de contenu documentaire.
- **Manipulation selon classification** : SEC-REQ-18 — aucun secret ni contenu C3 n'est stocke dans les entrees d'audit (uniquement references/metadonnees non sensibles).
- **SEC-REQ-15** : append-only — toute tentative de modification ou suppression d'une entree est refusee/impossible.
- **SEC-REQ-17** : horodatage par source serveur de confiance, non falsifiable par le client.
- **Abuse cases** :
  - AB-11 : tentative de modification ou suppression d'une entree d'audit existante -> impossible/refusee.
  - AB-09 : tentative de falsifier l'horodatage ou l'identite de l'approbateur -> impossible (valeurs serveur de confiance).

## Découpage Back / Front
- **Back** : enregistrer chaque evenement significatif en une entree d'audit append-only, exactement une fois (R-AUD-01, outbox + idempotence) ; tracer transitions de statut de mission et approbations avec acteur, horodatage serveur et version (R-MIS-05) ; interdire toute modification/suppression d'entree existante (SEC-REQ-15) ; horodatage et identite de l'acteur determines par une source serveur de confiance, non falsifiables (SEC-REQ-17) ; ne stocker que des metadonnees/references non sensibles, aucun secret ni contenu C3 (SEC-REQ-18) ; reserver la lecture du journal aux roles habilites via la garde serveur (US-003), refus 403 sans reveler le contenu ; retention 3 ans (DEC-0022).
- **Front** : N/A (Back-only). Le composant AuditTrail (`02-ui/design-system.md`) est un composant de consultation dont les etats sont couverts par sa propre US de rendu ; cette US porte la production append-only et la garde de lecture cote serveur, sans ecran interactif dedie.

## Critères d'acceptation
```gherkin
Scenario: [serveur] Evenement significatif journalise (append-only)
Given une mission passe d'un statut a un autre (R-MIS-05)
When la transition est validee cote serveur
Then une entree d'audit est ajoutee au journal (append-only)
And l'entree contient l'acteur, l'horodatage serveur, le type d'evenement et la version concernee

Scenario: [serveur] Approbation tracee (qui / quand / version)
Given P02 approuve une version d'un document
When l'approbation est enregistree
Then le journal d'audit contient une entree avec l'approbateur, l'horodatage serveur et la version approuvee

Scenario: [serveur] Publication / depublication tracee
Given un document est publie puis depublie
When chaque action est validee
Then deux entrees d'audit distinctes sont ajoutees (publication, depublication)

Scenario negatif AB-11: [serveur] Modification/suppression impossible
Given une entree d'audit existe
When une tentative de modification ou de suppression de cette entree est faite
Then l'operation est refusee/impossible (SEC-REQ-15)
And l'entree d'origine reste intacte

Scenario negatif AB-09: [serveur] Horodatage/approbateur non falsifiables
Given un client tente de fournir un horodatage ou un approbateur arbitraire
When l'entree est ecrite
Then l'horodatage et l'identite de l'acteur sont determines par le serveur de confiance (SEC-REQ-17)
And les valeurs fournies par le client sont ignorees

Scenario negatif: [serveur] Pas de secret ni contenu C3 dans le journal
Given un evenement concerne un document C3
When l'entree d'audit est ecrite
Then l'entree ne contient aucun contenu C3 ni secret (SEC-REQ-18)
And seules des metadonnees/references non sensibles sont stockees

Scenario: [serveur] Aucune perte d'evenement (outbox + idempotence)
Given un evenement significatif est emis puis rejoue
When l'ecriture au journal est traitee
Then l'evenement figure exactement une fois dans le journal
And aucun evenement significatif n'est perdu

Scenario: [serveur] Etat Vide du composant AuditTrail
Given aucun evenement n'a encore ete journalise dans le perimetre consulte
When P07 ouvre le composant AuditTrail
Then un etat Vide guidant est affiche (pas de cul-de-sac)

Scenario: [serveur] Etat Permission refusee sur lecture du journal
Given je ne suis pas habilite a lire le journal d'audit
When je tente d'y acceder
Then l'acces est refuse (403) sans reveler le contenu du journal
```

## Hors périmètre
- Export SIEM / export externe des logs — aucune sortie de donnees hors plateforme (G0 q8).
- Tableaux de bord d'analyse d'audit avances.
- Alerting temps reel sur evenements d'audit.

## Liens
- Vision: livrables/01-vision/perimetre-mvp.md
- Journey: livrables/02-ux/user-journeys.md
- Wireframe: livrables/02-ux/wireframes.md
- UI: livrables/02-ui/design-system.md (composant AuditTrail)
- Architecture: livrables/03-architecture-metier/domain-model.md (BC-10 Audit & Traceability) ; livrables/04-architecture-technique/exigences-non-fonctionnelles.md
- Security: livrables/10-security/security-requirements.md (SEC-REQ-15 append-only ; SEC-REQ-17 horodatage serveur ; SEC-REQ-18 pas de secret/C3 dans logs ; retention DEC-0022)
