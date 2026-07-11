# DEC-0081 : Posture de mise en service après remédiation code terminée

**Statut**: Décidé (amende / re-arbitre partiellement DEC-0077)
**Soulevé par**: @devops + @release-judge (routé au @sponsor, `d1`)
**Décidé par**: @sponsor (valide la proposition humaine)
**Date**: 2026-07-03
**Phase**: G7

## Contexte

DEC-0077 (2026-07-02, Voie A) avait **bloqué toute mise en service** — production **et**
préversion — parce que, à cette date, **rien n'était corrigé** et le sponsor n'acceptait
**aucun risque résiduel**.

La situation a matériellement changé (preuve : `G7-release-decision.md`,
`release-judge-report.md`, 2026-07-02) :

- **R-G5-01** (échappement anti-injection au sink) — **LEVÉ et vérifié** (ADR-013).
- **R-G5-06** (autorisation mission *fail-open*) — **LEVÉ et vérifié** (DEC-0079, fail-closed).
- **R-G5-04** — **host déployable `src/Host/EDataDoc.Api` monté**, démarre, valide son graphe DI,
  câble les adaptateurs de sécurité transverses réels (`ISystemEnvironment` fail-closed + barrière
  **A-SIM**, sink d'audit append-only unique, autorisation mission fail-closed).
- Preuve d'exécution ré-obtenue par @release-judge : build Release **0/0**, **82/82** tests PASS,
  host en écoute (`/health`).
- Chaîne CI/CD, IaC Bicep et barrière anti-prod A-SIM **provisionnées**.

Reliquat, non-code : (a) **provisioning cloud réel** (Azure SQL, stockage Graph/M365, Defender)
qui exige un tenant Azure/M365 indisponible aux agents — opération @devops ; (b) **Entra ID**
(post-MVP) sans lequel la barrière A-SIM confine par conception l'auth simulée au **non-production**,
rendant une production structurellement impossible avant cette brique.

## Décision

**Ouvrir une préversion interne NON-PRODUCTION** (proposition humaine **validée**).

@devops provisionne un environnement Azure **non-production** et y déploie l'application afin de
recueillir du feedback terrain tôt. Ceci **re-arbitre** le refus de la Voie B posé dans DEC-0077,
strictement **borné au non-production**. La **production reste bloquée** jusqu'à Entra ID +
provisioning cloud complet + re-passage G7 en PASS.

### Garde-fous du sponsor (conditions de la préversion)

1. **Non-production uniquement** : aucune donnée réelle confidentielle **C2/C3**. Uniquement des
   données synthétiques / de test. La barrière **A-SIM** doit rester active (auth simulée interdite
   hors non-production).
2. **Périmètre complet, pas un pilote partiel** : la préversion sert à valider les 46 US en
   conditions proches du réel et à collecter du feedback ; elle ne coupe pas le périmètre MVP
   (cf. `perimetre-mvp.md`). Ce n'est pas une mise en production intermédiaire.
3. **Audience interne bornée** : bureau du SG + un échantillon de Departments contributeurs, pour
   du feedback usage/vocabulaire/friction (boucle vers @po et @ux).
4. **Statut de gate** : préversion = **PASS_WITH_RISK borné au non-production** ; **propriétaire du
   risque résiduel = @sponsor**. La **production** reste **FAIL** tant qu'Entra ID n'a pas remplacé
   l'auth simulée et que G7 n'est pas re-passé PASS.
5. **Entra ID reste post-MVP** (option « prioriser Entra ID » **non retenue**) : conforme à
   `perimetre-mvp.md`. Recommandation : **planifier** le chantier Entra ID dès maintenant pour que
   le feedback de la préversion informe la préparation production, sans en anticiper la réalisation.

## Alternatives considérées

- **Maintenir le blocage total** — écartée : le motif de DEC-0077 (rien de corrigé, aucun risque
  accepté) n'existe plus ; retarderait tout retour terrain sans réduire un risque désormais borné.
- **Prioriser Entra ID maintenant** — écartée : contredit la doctrine MVP (Entra ID post-MVP,
  `perimetre-mvp.md`), coût/délai supplémentaires ; une préversion non-prod débloque le feedback
  sans ce chantier.

## Conséquences

- Une mise en service **non-production** est désormais **autorisée** (contrairement à DEC-0077),
  sous les garde-fous ci-dessus.
- @devops : provisionner l'environnement Azure **non-prod** (exécuter l'IaC Bicep, secrets/Key
  Vault, app registration Graph `Sites.Selected`, Azure SQL + migration `audit`, Safe Attachments
  DEC-0053), renseigner `00-contexte/infrastructure-locale.md`, puis **re-passer G7** avec
  @release-judge (viser **PASS_WITH_RISK non-prod**).
- @release-judge + @devops : mettre à jour le gate G7 en conséquence (le sponsor ne modifie pas le
  gate — least-privilege).
- @po / @ux : organiser la collecte de feedback de la préversion (boucle 09-feedback).
- La **production** reste bloquée : condition de PASS prod = Entra ID + provisioning complet + G7 PASS.

## Impacted Agents

@devops, @release-judge, @po, @ux, @architecte-technique, @security-architect, @sponsor.
