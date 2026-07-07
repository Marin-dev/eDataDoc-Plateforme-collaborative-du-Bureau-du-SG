# DEC-0081 : Posture de mise en service maintenant que la remédiation code est terminée

**Statut**: Décidé
**Soulevé par**: @devops + @release-judge
**Décidé par**: Sponsor
**Date**: 2026-07-03T07:03:57.273Z
**Phase**: G7

## Contexte

Au moment de votre décision précédente (bloquer toute mise en service jusqu'à remédiation), rien n'était corrigé. Aujourd'hui, toute la partie logicielle de la remédiation est faite et vérifiée : les 2 défauts de sécurité sont corrigés, l'application déployable existe, démarre et passe tous les tests, la CI/CD et l'infrastructure sont prêtes. Il reste (a) à provisionner les vraies ressources cloud Microsoft (base de données, stockage documentaire, antivirus) — cela demande un accès à un tenant Azure/M365 réel que les agents n'ont pas, c'est une opération @devops ; (b) pour une mise en PRODUCTION ouverte, la connexion réelle Entra ID (prévue après le MVP) — tant qu'elle n'existe pas, une barrière de sécurité empêche par conception le mode de connexion simulé de tourner en production, donc l'application ne peut techniquement aller qu'en non-production. Comment voulez-vous avancer ?

## Décision

VALIDÉ : ouvrir une préversion interne NON-PRODUCTION (proposition humaine approuvée). @devops provisionne un environnement Azure non-production et y déploie l'application pour recueillir du feedback tôt, sous 5 garde-fous du sponsor : (1) non-production uniquement — aucune donnée réelle C2/C3, uniquement des données synthétiques, barrière A-SIM maintenue active ; (2) périmètre complet des 46 US, ce n'est PAS un pilote partiel ni une mise en production intermédiaire ; (3) audience interne bornée (bureau du SG + échantillon de Departments) avec boucle de feedback vers @po/@ux ; (4) gate = PASS_WITH_RISK borné au non-production, risque résiduel possédé par @sponsor ; (5) Entra ID reste post-MVP (option 'prioriser Entra ID' écartée) — le planifier dès maintenant mais ne pas l'anticiper. La PRODUCTION reste bloquée jusqu'à Entra ID + provisioning cloud complet + re-passage G7 en PASS. Actions : @devops exécute l'IaC Bicep en non-prod (secrets/Key Vault, app registration Graph Sites.Selected, Azure SQL + migration audit, Safe Attachments DEC-0053), renseigne 00-contexte/infrastructure-locale.md, puis re-passe G7 avec @release-judge en visant PASS_WITH_RISK non-prod. Le sponsor ne modifie pas le gate lui-même (least-privilege).

## Justification

La proposition est correcte et alignée sur mes livrables. DEC-0077 (Voie A) avait refusé la préversion parce que RIEN n'était corrigé et qu'AUCUN risque n'était accepté ; ce motif a disparu : R-G5-01 et R-G5-06 sont levés et vérifiés (ADR-013, DEC-0079), le host déployable existe et démarre, la CI/CD/IaC/A-SIM sont prêtes (voir G7-release-decision.md et release-judge-report.md, build 0/0, 82/82 tests). Une préversion non-prod sans données réelles C2/C3 rend le risque résiduel borné et acceptable. Elle est compatible avec la contrainte de perimetre-mvp.md ('périmètre complet avant release, pas de pilote partiel') car le périmètre reste complet et rien ne va en production. Garder Entra ID en post-MVP respecte DEC-0001/perimetre-mvp (auth simulée au MVP, IdP réel post-MVP). Décision structurante consignée en DEC-0081, amendant partiellement DEC-0077. — Livrables mis à jour : livrables/_governance/decisions/DEC-0081-posture-de-mise-en-service-apres-remediation-code.md, livrables/_governance/decisions/DEC-0077-quelle-posture-de-release-adopter-pour-l.md, livrables/01-vision/perimetre-mvp.md, livrables/00-contexte/journaux/journal-sponsor.md, livrables/CHANGELOG-actions-agents.md
