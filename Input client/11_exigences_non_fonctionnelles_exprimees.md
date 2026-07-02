# Exigences non fonctionnelles exprimees

## Performance

Les workspaces SharePoint sont decrits comme fortement customises, avec une creation pouvant depasser 2 minutes et echouer dans environ 20 % des cas. Ce constat est associe a une opportunite de performance optimisation. [SRC-003 | p. 20]

## Disponibilite et continuite

Les criteres de selection mentionnent la disponibilite 24/7 et les mecanismes de prevention du downtime. [SRC-001 | slide 6]

## Securite, confidentialite, permissions

Les criteres exprimes couvrent data safety, permissions, standards de chiffrement, access management et logging d'evenements data. [SRC-001 | slide 6]

Les activites HR/Finance et certaines activites mission/protocol ont des exigences fortes de confidentialite et d'access control. [SRC-010 | slide 8]

## Tracabilite et auditabilite

Les besoins exprimes incluent status tracking, historique et traceabilite des requests et decisions. [SRC-010 | slide 7]

Les workflows existants utilisent des statuts `pending`, `submitted`, `cancelled by DataDoc`, `cancelled by Department` selon objets ; la synchronisation entre draft document, Input Received et Request Centre est a verifier. [SRC-003 | p. 18]

## Usabilite et adoption

Les criteres d'adoption mentionnent une interface intuitive pour eviter la dependance a une personne `know-it-all`, des formations utilisateur, la mobilite UX pour consulter des contenus finalises et la sensibilisation a l'usage IA. [SRC-001 | slide 8]

Les besoins de P05 incluent une interface simple et efficace avec drag & drop, stockage/retrieval rapide et recherche fiable. [SRC-010 | slide 7]

## Scalabilite et couts

Les criteres financiers demandent de regarder cout de prototype, run fees, infrastructure, licences, couts de tokens IA, couts de scaling, formation et implementation. [SRC-001 | slide 5]

Les criteres technologiques mentionnent complexite de l'architecture cible et scalability, sans definir l'architecture cible. [SRC-001 | slide 4]
