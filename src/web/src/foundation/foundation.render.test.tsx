import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import type { ReactElement } from 'react';
import {
  Chips,
  ConfidentialityBanner,
  DataTable,
  Dialog,
  Dropzone,
  EmptyState,
  ErrorState,
  Field,
  Input,
  Pager,
  PermissionDeniedState,
  ProfileSwitcher,
  Skeleton,
  StatusBadge,
  Stepper,
  Switch,
  Tabs,
} from './index';

// Preuve L3/UI (niveau A, SSR) de la Vague 0 : chaque composant fondation MONTE réellement et produit
// le markup mappé 1:1 sur ui-kit.css (classes, rôles ARIA, garde-fous a11y R2/R3/R5).
const noop = () => undefined;
function html(node: ReactElement): string {
  return renderToStaticMarkup(node);
}

describe('Foundation — badges & bandeaux', () => {
  it('StatusBadge : classe de ton + terme EN en title (jamais couleur seule)', () => {
    const out = html(<StatusBadge tone="warning" en="AwaitingSignOff">En attente</StatusBadge>);
    expect(out).toContain('class="badge b-warning"');
    expect(out).toContain('title="AwaitingSignOff"');
    expect(out).toContain('En attente');
  });

  it('ConfidentialityBanner : rendu role=status pour Confidentiel, masqué pour Public (R5)', () => {
    const conf = html(<ConfidentialityBanner level="confidential" />);
    expect(conf).toContain('class="confbar"');
    expect(conf).toContain('role="status"');
    expect(html(<ConfidentialityBanner level="highly" />)).toContain('confbar high');
    expect(html(<ConfidentialityBanner level="public" />)).toBe('');
  });
  // US-043 (R-AUDIT-07) : le badge « faisant foi » est désormais STATE-AWARE et vit dans
  // modules/documents/SourceOfTruthBadge (testé par les écrans qui le consomment). La fondation ne
  // porte plus de marqueur state-blind divergent.
});

describe('Foundation — 4 états transverses (zéro cul-de-sac)', () => {
  it('Skeleton : région live aria-busy', () => {
    const out = html(<Skeleton lines={2} />);
    expect(out).toContain('aria-busy="true"');
    expect(out).toContain('class="skeleton line"');
  });

  it('EmptyState : classe .empty + action de sortie', () => {
    const out = html(<EmptyState title="Rien ici" action={{ label: 'Créer', onClick: noop }} />);
    expect(out).toContain('class="empty"');
    expect(out).toContain('Créer');
  });

  it('ErrorState : role=alert + action de reprise', () => {
    const out = html(<ErrorState title="Échec" action={{ label: 'Réessayer', onClick: noop }} />);
    expect(out).toContain('class="errorstate"');
    expect(out).toContain('role="alert"');
    expect(out).toContain('Réessayer');
  });

  it('PermissionDeniedState : message neutre .denied + sortie (R5, pas de fuite)', () => {
    const out = html(<PermissionDeniedState action={{ label: 'Retour', onClick: noop }} />);
    expect(out).toContain('class="denied"');
    expect(out).toContain('Retour');
  });
});

describe('Foundation — données', () => {
  it('DataTable : th scope=col, colonne numérique alignée, légende accessible', () => {
    const out = html(
      <DataTable
        caption="Demandes"
        rows={[{ id: 'r1', n: 3 }]}
        rowKey={(r) => r.id}
        columns={[
          { key: 'id', header: 'ID', render: (r) => r.id },
          { key: 'n', header: 'Nb', numeric: true, render: (r) => r.n },
        ]}
      />,
    );
    expect(out).toContain('scope="col"');
    expect(out).toContain('class="num"');
    expect(out).toContain('Demandes');
  });

  it('Pager : aria-current sur la page active, bornes désactivées', () => {
    const out = html(<Pager page={1} pageCount={3} onPage={noop} />);
    expect(out).toContain('class="pager"');
    expect(out).toContain('aria-current="page"');
    expect(out).toContain('disabled');
  });
});

describe('Foundation — formulaire', () => {
  it('Field + Input : label lié, état invalide + erreur role=alert', () => {
    const out = html(
      <Field label="Titre" required error="Requis">
        {({ controlId, describedBy }) => <Input id={controlId} aria-describedby={describedBy} />}
      </Field>,
    );
    expect(out).toContain('class="field invalid"');
    expect(out).toContain('class="input"');
    expect(out).toContain('role="alert"');
    expect(out).toContain('aria-describedby');
  });

  it('Switch : role=switch', () => {
    const out = html(<Switch checked onChange={noop} label="Actif" />);
    expect(out).toContain('role="switch"');
    expect(out).toContain('class="switch"');
  });

  it('Chips : chip supprimable au clavier (bouton nommé)', () => {
    const out = html(<Chips items={[{ id: 'a', label: 'Finance' }]} onRemove={noop} />);
    expect(out).toContain('class="chip"');
    expect(out).toContain('aria-label="Retirer Finance"');
  });

  it('Dropzone : input file dans .dropzone', () => {
    const out = html(<Dropzone onFiles={noop} label="Déposer" accept=".pdf" />);
    expect(out).toContain('class="dropzone"');
    expect(out).toContain('type="file"');
  });
});

describe('Foundation — onglets, dialog, stepper, profil', () => {
  it('Tabs : ARIA tablist/tab/tabpanel, 1er sélectionné, autres masqués', () => {
    const out = html(
      <Tabs
        label="Sections"
        tabs={[
          { id: 'a', label: 'Aperçu', en: 'Overview', panel: <p>A</p> },
          { id: 'b', label: 'Détails', panel: <p>B</p> },
        ]}
      />,
    );
    expect(out).toContain('role="tablist"');
    expect(out).toContain('role="tab"');
    expect(out).toContain('role="tabpanel"');
    expect(out).toContain('aria-selected="true"');
    expect(out).toContain('hidden'); // panel non sélectionné
  });

  it('Dialog : role=dialog aria-modal quand ouvert, rien quand fermé', () => {
    const open = html(
      <Dialog open onClose={noop} title="Confirmer">
        corps
      </Dialog>,
    );
    expect(open).toContain('role="dialog"');
    expect(open).toContain('aria-modal="true"');
    expect(open).toContain('Confirmer');
    expect(
      html(
        <Dialog open={false} onClose={noop} title="X">
          y
        </Dialog>,
      ),
    ).toBe('');
  });

  it('Stepper : étape courante annoncée aria-current=step + doublon texte (pas couleur seule)', () => {
    const out = html(
      <Stepper
        label="Cycle"
        steps={[
          { label: 'Créée', state: 'done' },
          { label: 'En cours', state: 'current' },
          { label: 'Livrée', state: 'todo' },
        ]}
      />,
    );
    expect(out).toContain('class="tl"');
    expect(out).toContain('aria-current="step"');
    expect(out).toContain('en cours');
  });

  it('ProfileSwitcher : bouton .profile avec menu ARIA (fermé au repos)', () => {
    const out = html(
      <ProfileSwitcher
        currentCode="P03"
        onSelect={noop}
        options={[
          { code: 'P03', label: 'Advisor / DSG', role: 'Orchestrator', short: 'DSG' },
          { code: 'P07', label: 'Administrateur', role: 'Platform Administrator', short: 'Admin' },
        ]}
      />,
    );
    expect(out).toContain('class="profile"');
    expect(out).toContain('aria-haspopup="menu"');
    expect(out).toContain('aria-expanded="false"');
    // US-001 (R-AUDIT-08) : terme canonique EN présent dans l'aria-label (convention bilingue R4).
    expect(out).toContain('Access Profile');
  });
});
