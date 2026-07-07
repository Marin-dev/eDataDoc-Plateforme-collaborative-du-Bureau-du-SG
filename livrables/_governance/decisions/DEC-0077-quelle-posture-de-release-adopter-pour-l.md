# DEC-0077 : Quelle posture de release adopter pour le MVP eDataDoc ?

**Statut**: Décidé — **partiellement re-arbitré par [DEC-0081](DEC-0081-posture-de-mise-en-service-apres-remediation-code.md)** (2026-07-03)
**Soulevé par**: @devops + @release-judge
**Décidé par**: Chef de projet
**Date**: 2026-07-02T19:37:01.742Z
**Phase**: G7

> **Mise à jour 2026-07-03 (DEC-0081).** Le refus de la Voie B (préversion interne) posé ici
> valait tant que **rien n'était corrigé** et qu'**aucun risque résiduel n'était accepté**. La
> remédiation code étant désormais **terminée et vérifiée** (R-G5-01, R-G5-06 levés ; host
> déployable), le sponsor **autorise une préversion NON-PRODUCTION bornée** — voir **DEC-0081**.
> Le **blocage de la production** décidé ici **reste en vigueur** jusqu'à Entra ID + provisioning
> cloud + re-passage G7 PASS.

## Contexte

La verification (G6) est verte sur le comportement implemente (66 tests / 0 echec, revue AppSec 24 US / 0 FAIL), mais trois choses manquent avant une vraie mise en service : (1) corriger l'encodage anti-XSS en sortie (R-G5-01) ; (2) corriger l'autorisation 'mission' qui laisse actuellement passer par defaut au lieu de refuser (R-G5-06) ; (3) monter le host applicatif reel et brancher les briques Azure SQL, M365/SharePoint, antivirus et journal d'audit. Aucune donnee sensible reelle ne doit etre traitee tant que ces briques ne sont pas branchees. La question est : que veut faire le sponsor maintenant ?

## Décision

Bloquer la production jusqu'a remediation (recommande) — **Voie A**.

## Conséquences

- Gate **G7 = FAIL décidé** (« remédiation d'abord ») ; ce n'est plus un FAIL en attente d'arbitrage.
- La voie B (préversion interne bornée en **PASS_WITH_RISK**, auth simulée, sans données réelles C2/C3) est
  **explicitement déclinée** : le sponsor n'accepte aucun risque résiduel à ce stade.
- **Aucune mise en service** (production **ou** préversion) n'est autorisée tant que le backlog de remédiation
  n'est pas levé et le gate G7 re-passé.
- Backlog de remédiation, condition de re-passage :
  - **R-G5-01** — encodage de sortie anti-XSS prouvé (owner **@developpeur**).
  - **R-G5-06** — suppression du comportement *fail-open* de l'autorisation mission (owner **@architecte-technique**).
  - **R-G5-04 + chaîne CI/CD** — host applicatif déployable, adaptateurs réels (Azure SQL, M365/Graph,
    antimalware, sinks d'audit, `ISystemEnvironment`), runner CI, IaC Bicep, barrière anti-prod A-SIM
    (owner **@devops / @developpeur**).
- **@release-judge + @devops** re-passeront le gate G7 après remédiation (viser PASS).

## Impacted Agents

@developpeur, @architecte-technique, @devops, @release-judge, @sponsor.
