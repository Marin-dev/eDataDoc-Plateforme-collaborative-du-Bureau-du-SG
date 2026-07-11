# Product

## Register

product

## Platform

web

## Users

Le bureau du Secrétaire Général (SG) d'AMN_Partners et son écosystème. Les utilisateurs
centraux sont les **SG Advisors / DSG** (P03) qui orchestrent la préparation et la
consolidation des packages de mission — ils passent le plus de temps dans l'outil, en
production comme en consultation. Autour d'eux : le **support staff / office coordinators**
(P05) qui suivent demandes, décisions et calendriers ; les **contributeurs des Departments**
(P04) dont le canal principal est la soumission d'inputs (templates Word) plutôt qu'un
environnement de travail ; le **management SG** (P02) en validation ponctuelle ; les
**staff logistique / protocole / RH / finance** (P06) surtout pour le stockage des livrables
finaux ; les **administrateurs** (P07) pour droits et configuration. Le SG lui-même (P01)
ne saisit pas dans l'outil mais consomme les contenus finaux, à jour et mobiles.

Le contexte d'usage est un travail institutionnel sous contrainte de temps et de
confidentialité : missions et événements de haut niveau, documents de briefing sensibles,
cloisonnement strict par mission et par Department.

## Product Purpose

eDataDoc est le bureau électronique du SG. Il industrialise deux choses : le cycle de vie
des missions et événements du SG (des invitations à l'archivage), et la production
collaborative des documents de briefing (discours, briefing notes, talking points) entre le
Cabinet et les Departments. Il remplace un existant éclaté entre e-mail, Excel, Teams et
Outlook par un parcours unique : événement calendrier → workspace de mission → demandes
d'inputs → drafts et consolidation → sign-off → archivage et réutilisation.

Le succès se mesure à la disparition du suivi manuel : moins de trafic e-mail, un input
attendu clairement guidé, une planification centralisée, et une mémoire organisationnelle
réutilisable. Le critère directeur arbitré au cadrage est la **simplicité** : couvrir tous
les pain points avec le workflow le plus simple possible.

## Positioning

Le seul espace où un événement du SG, sa préparation collaborative, sa validation et sa
mémoire vivent de bout en bout sans jamais quitter l'outil ni la donnée l'organisation.

## Brand Personality

Modernité maîtrisée. Contemporain, soigné et fluide, mais jamais « startup » ni marketing :
l'interface modernise le registre institutionnel sans le trahir. Le sérieux vient de la
précision — états, versions et décisions lisibles et auditables — pas du décor. L'outil doit
inspirer confiance et disparaître dans la tâche : sobriété assumée, densité maîtrisée,
craft dans l'exécution plutôt que dans l'effet.

## Anti-references

- **SaaS générique / « slop » IA** : grilles de cartes identiques répétées, eyebrows en
  majuscules tracées au-dessus de chaque section, dégradés décoratifs, template hero-metric,
  gradient text. Familier n'est pas générique : on veut la fluidité des meilleurs outils,
  pas leur uniformité interchangeable.
- **Intranet vieillissant** : tableaux gris denses sans hiérarchie, typographie plate,
  aucun état de chargement/vide/erreur soigné. C'est précisément l'existant à remplacer.

## Design Principles

- **La simplicité est la fonctionnalité.** Chemin nominal court, divulgation progressive,
  un seul geste par écran quand c'est possible. Arbitrage de cadrage : le workflow le plus
  simple qui couvre le pain point gagne.
- **La précision rassure.** Statut, version faisant foi, décision, cloisonnement : toujours
  explicites, jamais ambigus. La crédibilité se construit sur la traçabilité, pas le décor.
- **Cloisonnement d'abord.** Ce qui est hors périmètre/non autorisé n'est pas rendu (pas
  grisé) ; aucune fuite d'existence de contenu confidentiel. La confidentialité est une
  contrainte de conception, pas une couche ajoutée.
- **Cohérence sur toute la surface.** Même vocabulaire de composants d'écran en écran ;
  le délice se réserve à des moments, pas à chaque page. La familiarité gagnée est le but.
- **La donnée ne sort jamais.** Aperçus in-app, autorisation décidée côté serveur : le
  design ne crée aucune affordance qui suggérerait une sortie de donnée.

## Accessibility & Inclusion

Le socle projet est **WCAG 2.1 AA** (règle `ui-frontend-quality.md` R3, non négociable) :
contraste AA (4.5:1 texte, 3:1 grand texte / composants), jamais la couleur seule (statut
toujours doublé d'un libellé/icône), opérabilité clavier complète avec focus visible
`:focus-visible` ≥2px, patterns ARIA corrects (tablist, live regions), skip link, `lang`
défini, cibles tactiles ≥44px, et respect de `prefers-reduced-motion`. Convention bilingue :
libellé FR affiché, terme canonique EN en tooltip/`aria-label`.
