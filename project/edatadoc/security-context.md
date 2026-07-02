# Contexte securite - eDataDoc

**Agent**: @project-bootstrapper
**Date**: 2026-07-01
**Statut**: Cadrage securite arbitre (G0) ; threat model detaille -> @security-architect (G3)

## Decisions de cadrage securite (G0 — reponses humaines 2026-07-01)

- **Confinement des donnees (q8)** : **aucune donnee ne sort** de la plateforme /
  SharePoint / M365. Pas d'exfiltration vers des services externes. C'est une contrainte
  forte de residence et de non-divulgation, coherente avec l'hebergement Azure.
- **Authentification (q3)** : authentification et regles de connexion requises a terme ;
  au **MVP**, **connexion simulee par profil** (selection de persona, pas d'IdP reel).
  L'auth reelle (IdP, coherent Azure/M365) sera introduite apres le MVP.
- **Recherche & IA (q8)** : la recherche MVP est **locale et legere** (non-IA), sans envoi
  de contenu a un service d'IA externe. Une recherche IA pourra arriver en **phase 2**, sous
  reserve d'une politique d'usage IA validee (classification avant traitement, pas de sortie
  de donnees).
- **Sign-off (q7)** : la validation etant integree a la plateforme, la **tracabilite des
  approbations** (qui approuve, quand, quelle version) devient une exigence de securite/audit.

## Sensibilite du domaine

eDataDoc traite des contenus a sensibilite variable, potentiellement elevee : agenda et
missions du Secretaire General, discours et positions officielles, notes de briefing,
donnees RH et Finance, protocole et interactions externes. Le domaine (bureau d'un
Secretaire General, missions, protocole) suggere un contexte institutionnel/diplomatique
ou la confidentialite et la tracabilite sont critiques. Le regime de conformite exact et la
residence des donnees ne sont PAS precises dans les sources et doivent etre confirmes.

## Classification des donnees (seed, a valider)

| Categorie | Sensibilite initiale | Element |
|---|---|---|
| Calendrier public DataDoc | Interne large | Evenements d'interet pour le staff |
| Calendrier confidentiel DataDoc | Confidentiel | Reserve SGE/DataDoc, permissions specifiques |
| Discours / talking points / briefings | Confidentiel a restreint | Contenus strategiques avant publication |
| Donnees RH / Finance de mission | Fortement confidentiel | Exigences fortes de controle d'acces (P06) |
| Mission / protocole / interactions externes | Confidentiel | Coordination avec parties externes |
| Mission reports non publies | Restreint (admins) | Deviennent org-wide apres publication manuelle |
| Archives / Knowledge Centre | Interne | Contraintes legales de partage public a confirmer |

## Modele d'acces existant (a refondre)

- Permissions decrites comme « quite messy ».
- Un groupe SharePoint par Department donnant acces au General Collaboration site.
- AD Distribution Lists ajoutees aux groupes pour gestion par Department.
- Partage custom de workspaces/documents specifiques par l'eDataDoc Admin.
- Departments ne voient que les documents qui leur sont assignes.
- Publication/depublication des mission reports reservee aux admins DataDoc.

## Exigences securite exprimees (criteres, non arbitrees)

- Data safety, permissions, standards de chiffrement, access management.
- Logging des evenements data / auditabilite.
- Prevention du shadow IT.
- Stabilite fournisseur, assessment de risque digital, disponibilite 24/7.
- Sensibilisation a l'usage de l'IA (tokens, donnees envoyees a l'IA).

## Risques de securite identifies des l'intake

| Risque | Description | Piste de mitigation |
|---|---|---|
| Shadow IT | WhatsApp/e-mail personnels pour decisions urgentes ; non trace, hors controle | Canaux traces et integres ; capture structuree des decisions |
| Dispersion des versions | Documents finaux disperses (e-mail, Teams, WhatsApp) ; risque de fuite et d'usage de mauvaise version | Source unique de verite, versioning, controle du « final » |
| Permissions incoherentes | Modele complexe et heterogene ; risque d'acces excessif ou insuffisant | Refonte du modele d'acces (RBAC/least privilege) |
| Donnees RH/Finance | Confidentialite forte non garantie par l'existant fragmente | Cloisonnement, classification, controle d'acces fin |
| Auditabilite partielle | Suivi manuel hors plateforme ; tracabilite incomplete des decisions | Journalisation, statut/historique de bout en bout |
| IA / fuite de donnees | Usage Copilot/IA sur contenus sensibles | Politique d'usage IA, classification avant traitement IA |

## Modele de menace minimal (a completer par @security-architect)

Pour chaque feature/integration majeure, capturer :

| Asset | Acteur | Frontiere de confiance | Menace | Mitigation | Risque residuel |
|---|---|---|---|---|---|

## Renvois

- Definition des exigences securite, classification et threat model -> @security-architect (G3).
- Residence des donnees : **confinee a la plateforme / SharePoint / M365 sur Azure**
  (arbitre en G0). Le regime de conformite **fin** (referentiel applicable, retention,
  chiffrement au repos/en transit) reste a preciser par @security-architect (G3).
- Modele d'auth cible (IdP reel post-MVP) et gestion des roles -> @security-architect +
  @architecte-technique (G3). Le MVP fonctionne en connexion simulee par profil.
- Politique d'usage IA (prealable a la recherche IA de phase 2) -> @security-architect (G3).
- Safety des agents (prompt injection, tool use, fuite de donnees dans prompts/livrables) ->
  @agent-security-guard.
