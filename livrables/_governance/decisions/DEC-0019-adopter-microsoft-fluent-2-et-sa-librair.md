# DEC-0019 : Adopter Microsoft Fluent 2 (et sa librairie) comme socle du design system ?

**Statut**: Décidé
**Soulevé par**: @ui-designer
**Décidé par**: Chef de projet
**Date**: 2026-07-02T08:14:06.875Z
**Phase**: G2

## Contexte

Le cadrage (G0) impose une plateforme connectee a Microsoft 365 / SharePoint sur Azure, et les utilisateurs vivent deja dans M365 (Outlook, Teams, SharePoint). Aligner l'interface eDataDoc sur le langage visuel Microsoft Fluent 2 reduit la courbe d'apprentissage, garantit une coherence visuelle avec l'ecosysteme, et fournit des composants accessibles prets a l'emploi (calendrier, formulaires, tableaux, badges). L'alternative est un design system 100% sur-mesure (plus de liberte de marque, mais plus couteux a construire et a maintenir, et moins familier). Ma recommandation : adopter Fluent 2 comme fondation et le personnaliser par des tokens de marque. Cette decision conditionne les tokens, les composants et le handoff developpeur. La librairie concrete (React) sera confirmee par @architecte-technique en G3 ; j'anticipe ici l'orientation visuelle. Rien n'est installe tant que ce n'est pas autorise.

## Décision

Autoriser (Fluent 2 comme socle)
