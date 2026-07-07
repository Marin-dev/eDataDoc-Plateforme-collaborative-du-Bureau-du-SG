# Écran : Recherche & Knowledge Centre — SCINDÉ (Superseded)

**Agent**: @ui-designer
**Status**: **Superseded** — ce spec combiné est remplacé.

## Renvoi

Suite à `design-brief-export.md` §1.2 (dédoublonnage : séparation nette Recherche / Knowledge
Centre, correction du libellé combiné trompeur `D2`), cet écran unique est **scindé en deux
capacités distinctes** :

- **Recherche** (BC-07, `/recherche`, find-one-thing) → `ecrans/recherche.md`
  · prototype `prototypes/recherche.html`.
- **Knowledge Centre** (BC-06, `/knowledge-centre`, browse-the-memory) → `ecrans/knowledge-centre.md`
  · prototype `prototypes/knowledge-centre.html`.

Le libellé « Recherche & Knowledge Centre » n'apparaît plus dans l'UI. Ne pas réutiliser ce
document pour de nouveaux développements : se référer aux deux specs ci-dessus.

## Ponts entre les deux (rappel §1.2)

- Le champ de recherche global de la TopBar alimente **toujours** `/recherche`.
- Un résultat de recherche de type report/référence propose « Ouvrir dans le Knowledge Centre ».
- Le Knowledge Centre expose un bouton « Rechercher » qui passe la main à `/recherche`
  (catégorie pré-filtrée).
