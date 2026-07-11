import type { ReactNode } from 'react';

// DataTable + Pager — mapping 1:1 avec les styles `table`/`thead th(.num)`/`tbody td` et `.pager`
// de ui-kit.css. En-têtes `th` réels ; colonnes numériques alignées à droite (tabular-nums).

export interface Column<Row> {
  key: string;
  header: ReactNode;
  /** Colonne numérique : aligne à droite (`.num`). */
  numeric?: boolean;
  render: (row: Row) => ReactNode;
}

export interface DataTableProps<Row> {
  columns: Array<Column<Row>>;
  rows: Row[];
  rowKey: (row: Row, index: number) => string;
  /** Légende accessible du tableau (obligatoire pour l'a11y). */
  caption: string;
  /** Masquer visuellement la légende tout en la gardant pour les lecteurs d'écran. */
  hideCaption?: boolean;
}

export function DataTable<Row>({ columns, rows, rowKey, caption, hideCaption = true }: DataTableProps<Row>) {
  return (
    <table>
      <caption className={hideCaption ? 'visually-hidden' : undefined}>{caption}</caption>
      <thead>
        <tr>
          {columns.map((c) => (
            <th key={c.key} scope="col" className={c.numeric ? 'num' : undefined}>
              {c.header}
            </th>
          ))}
        </tr>
      </thead>
      <tbody>
        {rows.map((row, i) => (
          <tr key={rowKey(row, i)}>
            {columns.map((c) => (
              <td key={c.key} className={c.numeric ? 'num' : undefined}>
                {c.render(row)}
              </td>
            ))}
          </tr>
        ))}
      </tbody>
    </table>
  );
}

export interface PagerProps {
  page: number;
  pageCount: number;
  onPage: (page: number) => void;
  /** Libellé accessible de la navigation de pagination. */
  label?: string;
}

// Pagination — `.pager`. `aria-current="page"` sur la page active ; précédent/suivant bornés.
export function Pager({ page, pageCount, onPage, label = 'Pagination' }: PagerProps) {
  if (pageCount <= 1) return null;
  const pages = Array.from({ length: pageCount }, (_, i) => i + 1);
  return (
    <nav className="pager" aria-label={label}>
      <button type="button" onClick={() => onPage(page - 1)} disabled={page <= 1} aria-label="Page précédente">
        ‹
      </button>
      {pages.map((p) => (
        <button
          key={p}
          type="button"
          onClick={() => onPage(p)}
          aria-current={p === page ? 'page' : undefined}
          aria-label={`Page ${p}`}
        >
          {p}
        </button>
      ))}
      <button type="button" onClick={() => onPage(page + 1)} disabled={page >= pageCount} aria-label="Page suivante">
        ›
      </button>
    </nav>
  );
}
