// BC-06 · O4 — Sous-onglet « Annuaires » du Knowledge Centre. Deux répertoires filtrables : Contacts et
// Hôtels (consultation cloisonnée pour tous les habilités) + gestion réservée P05/P07 (R5 : action masquée
// sinon, la garde reste SERVEUR). Réf. spec : livrables/02-ui/ecrans/knowledge-centre-datadoc-wall.md.
//
// Couverture d'états (R2) : Chargement / Vide (sortie : bascule d'annuaire / retrait du filtre) / Succès /
// Erreur (reprise). Cloisonnement (R-ACC-04) CÔTÉ SERVEUR : une entrée hors périmètre n'existe pas dans la
// réponse (données personnelles des Contacts — RGPD). Filtre léger LOCAL non-IA. Badges jamais couleur seule (R3).

import { useCallback, useEffect, useRef, useState } from 'react';
import {
  DataTable,
  Dialog,
  EmptyState,
  ErrorState,
  Field,
  Input,
  Select,
  Skeleton,
  StatusBadge,
  Textarea,
  type Column,
} from '../../src/foundation';
import type {
  DirectoryEntryKindCode,
  DirectoryEntryView,
  DirectoryView,
  KnowledgeCentreApi,
  UpsertDirectoryPayload,
} from './knowledgeCentreApi';
import { directoryFieldLabels, directoryKindLabel } from './knowledgeCentreLabels';
import { confidentialityLabel, type ConfidentialityCode } from './knowledgeLabels';

type Phase = 'loading' | 'ready' | 'error';

export interface DirectoryPanelProps {
  api: KnowledgeCentreApi;
  /** O4 : gestion réservée P05/P07 (R5). Le serveur reste l'autorité — ceci ne conditionne que le RENDU. */
  canManage: boolean;
}

const CONFIDENTIALITY_OPTIONS: ConfidentialityCode[] = ['PublicInternal', 'Confidential', 'HighlyConfidential'];

function ConfBadge({ code }: { code: ConfidentialityCode }) {
  const conf = confidentialityLabel(code);
  if (conf.tone === 'none') return <span className="text-xs text-ink-soft">{conf.fr}</span>;
  return (
    <span aria-label={`Confidentialité : ${conf.fr} (${conf.en})`}>
      <StatusBadge tone={conf.tone === 'highly' ? 'danger' : 'conf'} en={conf.en}>
        <span aria-hidden="true">🔒 </span>
        {conf.fr}
      </StatusBadge>
    </span>
  );
}

export function DirectoryPanel({ api, canManage }: DirectoryPanelProps) {
  const [kind, setKind] = useState<DirectoryEntryKindCode>('Contact');
  const [filter, setFilter] = useState('');
  const [phase, setPhase] = useState<Phase>('loading');
  const [view, setView] = useState<DirectoryView | null>(null);
  const [editorOpen, setEditorOpen] = useState(false);
  const [receipt, setReceipt] = useState<string | null>(null);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(
    async (targetKind: DirectoryEntryKindCode, term: string) => {
      abortRef.current?.abort();
      const controller = new AbortController();
      abortRef.current = controller;
      setPhase('loading');
      const result = await api.listDirectory(targetKind, term, controller.signal);
      if (controller.signal.aborted) return;
      if (result.kind === 'ok') {
        setView(result.value);
        setPhase('ready');
      } else {
        setPhase('error');
      }
    },
    [api],
  );

  useEffect(() => {
    void load(kind, filter);
    return () => abortRef.current?.abort();
    // Recharge à chaque changement d'annuaire ; le filtre est appliqué localement à la soumission (voir onSubmit).
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [kind]);

  const applyFilter = (e: React.FormEvent) => {
    e.preventDefault();
    void load(kind, filter);
  };

  const contactColumns: Array<Column<DirectoryEntryView>> = [
    { key: 'name', header: directoryFieldLabels.name.fr, render: (r) => r.name },
    { key: 'role', header: directoryFieldLabels.role.fr, render: (r) => r.role ?? '—' },
    { key: 'org', header: directoryFieldLabels.organization.fr, render: (r) => r.organization ?? '—' },
    { key: 'email', header: directoryFieldLabels.email.fr, render: (r) => r.email ?? '—' },
    { key: 'phone', header: directoryFieldLabels.phone.fr, render: (r) => r.phone ?? '—' },
    { key: 'country', header: directoryFieldLabels.country.fr, render: (r) => r.country ?? '—' },
    { key: 'conf', header: 'Confidentialité', render: (r) => <ConfBadge code={r.confidentiality} /> },
  ];

  const hotelColumns: Array<Column<DirectoryEntryView>> = [
    { key: 'name', header: directoryFieldLabels.name.fr, render: (r) => r.name },
    { key: 'city', header: directoryFieldLabels.city.fr, render: (r) => r.city ?? '—' },
    { key: 'country', header: directoryFieldLabels.country.fr, render: (r) => r.country ?? '—' },
    { key: 'phone', header: directoryFieldLabels.phone.fr, render: (r) => r.contactPhone ?? '—' },
    { key: 'notes', header: directoryFieldLabels.notes.fr, render: (r) => r.notes ?? '—' },
    { key: 'conf', header: 'Confidentialité', render: (r) => <ConfBadge code={r.confidentiality} /> },
  ];

  const columns = kind === 'Hotel' ? hotelColumns : contactColumns;

  return (
    <div lang="fr">
      <div className="pagehead-row">
        <div>
          <h2 className="m-0 text-lg font-semibold" title="Directories">
            Annuaires <span className="v text-ink-soft">· Répertoires Contacts &amp; Hôtels</span>
          </h2>
          <p className="m-0 text-sm text-ink-soft">
            Répertoires de référence du Bureau, filtrés selon votre profil d’accès.
          </p>
        </div>
        {/* O4 — Action « Gérer » RENDUE P05/P07 uniquement (masquée sinon, R5). */}
        {canManage && (
          <div className="actions">
            <button type="button" className="btn primary" onClick={() => setEditorOpen(true)} aria-haspopup="dialog">
              {directoryFieldLabels.manage.fr}
            </button>
          </div>
        )}
      </div>

      {/* Bascule de répertoire (segmented) — un seul répertoire visible à la fois (aria-pressed). */}
      <div className="mt-3 inline-flex gap-1 rounded-m border border-stroke-soft p-1" role="group" aria-label="Choix du répertoire">
        {(['Contact', 'Hotel'] as DirectoryEntryKindCode[]).map((k) => {
          const label = directoryKindLabel(k);
          const active = kind === k;
          return (
            <button
              key={k}
              type="button"
              className={`btn ${active ? 'primary' : 'ghost'}`}
              aria-pressed={active}
              title={label.en}
              onClick={() => {
                setKind(k);
                setReceipt(null);
              }}
            >
              {label.fr}
            </button>
          );
        })}
      </div>

      {/* Filtre léger LOCAL non-IA (recherche côté données autorisées). */}
      <form className="mt-3 flex flex-wrap items-end gap-2" onSubmit={applyFilter} role="search">
        <div className="min-w-[240px] flex-1">
          <Field label={`Filtrer ${directoryKindLabel(kind).fr.toLowerCase()}`} hint="Recherche légère (nom, organisation, ville, pays).">
            {({ controlId, describedBy }) => (
              <Input
                id={controlId}
                aria-describedby={describedBy}
                type="search"
                value={filter}
                placeholder="Filtrer…"
                onChange={(e) => setFilter(e.target.value)}
              />
            )}
          </Field>
        </div>
        <div>
          <button type="submit" className="btn">
            Filtrer
          </button>
        </div>
      </form>

      {receipt && (
        <div role="status" aria-live="polite" className="mt-3">
          <div className="rounded-m border border-success bg-success-bg p-3 text-[13px] text-success">
            <strong>Annuaire mis à jour.</strong> {receipt}
          </div>
        </div>
      )}

      <div className="mt-4" role="status" aria-live="polite">
        {phase === 'loading' && (
          <div className="card" aria-busy="true">
            <Skeleton lines={4} variant="row" label="Chargement du répertoire" />
          </div>
        )}

        {phase === 'error' && (
          <div className="card">
            <ErrorState
              title="Annuaire momentanément indisponible"
              description="Une erreur est survenue lors du chargement du répertoire. Vous pouvez réessayer."
              action={{ label: 'Réessayer', onClick: () => void load(kind, filter) }}
            />
          </div>
        )}

        {phase === 'ready' && view && view.isEmpty && (
          <div className="card">
            <EmptyState
              title={`Aucun ${kind === 'Hotel' ? 'hôtel' : 'contact'} dans votre périmètre`}
              description={
                filter.trim().length > 0
                  ? 'Aucun résultat pour ce filtre. Retirez le filtre ou basculez d’annuaire.'
                  : 'Aucune entrée n’est disponible dans votre périmètre pour l’instant.'
              }
              action={
                filter.trim().length > 0
                  ? {
                      label: 'Retirer le filtre',
                      onClick: () => {
                        setFilter('');
                        void load(kind, '');
                      },
                    }
                  : {
                      label: `Voir les ${kind === 'Hotel' ? 'contacts' : 'hôtels'}`,
                      onClick: () => setKind(kind === 'Hotel' ? 'Contact' : 'Hotel'),
                    }
              }
              glyph="📇"
            />
          </div>
        )}
      </div>

      {phase === 'ready' && view && !view.isEmpty && (
        <div className="mt-4 card">
          <DataTable
            columns={columns}
            rows={view.entries}
            rowKey={(r) => r.entryId}
            caption={`Répertoire ${directoryKindLabel(kind).fr}`}
            hideCaption={false}
          />
        </div>
      )}

      {canManage && (
        <DirectoryEditor
          api={api}
          kind={kind}
          open={editorOpen}
          onClose={() => setEditorOpen(false)}
          onSaved={(entry) => {
            setReceipt(`« ${entry.name} » enregistré dans les ${directoryKindLabel(entry.kind).fr.toLowerCase()}.`);
            setEditorOpen(false);
            if (entry.kind === kind) void load(kind, filter);
          }}
        />
      )}
    </div>
  );
}

export interface DirectoryEditorProps {
  api: KnowledgeCentreApi;
  kind: DirectoryEntryKindCode;
  open: boolean;
  onClose: () => void;
  onSaved: (entry: DirectoryEntryView) => void;
}

/** Formulaire léger de gestion d'une entrée d'annuaire (O4) — MODALE accessible. Garde SERVEUR P05/P07. */
export function DirectoryEditor({ api, kind, open, onClose, onSaved }: DirectoryEditorProps) {
  const [name, setName] = useState('');
  const [role, setRole] = useState('');
  const [organization, setOrganization] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [city, setCity] = useState('');
  const [country, setCountry] = useState('');
  const [contactPhone, setContactPhone] = useState('');
  const [notes, setNotes] = useState('');
  const [confidentiality, setConfidentiality] = useState<ConfidentialityCode>('PublicInternal');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const submit = async () => {
    setError(null);
    if (name.trim().length === 0) {
      setError('Le nom est requis.');
      return;
    }
    setBusy(true);
    const payload: UpsertDirectoryPayload =
      kind === 'Contact'
        ? { kind, name: name.trim(), role, organization, email, phone, country, confidentiality }
        : { kind, name: name.trim(), city, country, contactPhone, notes, confidentiality };
    const result = await api.upsertDirectoryEntry(payload);
    setBusy(false);
    switch (result.kind) {
      case 'ok':
        setName('');
        setRole('');
        setOrganization('');
        setEmail('');
        setPhone('');
        setCity('');
        setCountry('');
        setContactPhone('');
        setNotes('');
        onSaved(result.value);
        break;
      case 'invalid':
        setError(result.message ?? 'Entrée invalide.');
        break;
      case 'forbidden':
        setError('Gestion non autorisée : votre profil ne permet pas de gérer l’annuaire.');
        break;
      default:
        setError('L’enregistrement a échoué. Vous pouvez réessayer.');
    }
  };

  const kindLabel = directoryKindLabel(kind).fr;

  return (
    <Dialog
      open={open}
      onClose={onClose}
      title={`Ajouter une entrée · ${kindLabel}`}
      footer={
        <>
          <button type="button" className="btn ghost" onClick={onClose} disabled={busy}>
            Annuler
          </button>
          <button type="button" className="btn primary" onClick={() => void submit()} disabled={busy}>
            Enregistrer
          </button>
        </>
      }
    >
      <div className="flex flex-col gap-3">
        {error && (
          <div className="errorstate !py-3 !text-left" role="alert">
            <p className="!m-0 text-danger">{error}</p>
          </div>
        )}
        <Field label={directoryFieldLabels.name.fr} required>
          {({ controlId, describedBy }) => (
            <Input id={controlId} aria-describedby={describedBy} value={name} disabled={busy} maxLength={200} onChange={(e) => setName(e.target.value)} />
          )}
        </Field>

        {kind === 'Contact' ? (
          <>
            <Field label={directoryFieldLabels.role.fr}>
              {({ controlId }) => <Input id={controlId} value={role} disabled={busy} onChange={(e) => setRole(e.target.value)} />}
            </Field>
            <Field label={directoryFieldLabels.organization.fr}>
              {({ controlId }) => <Input id={controlId} value={organization} disabled={busy} onChange={(e) => setOrganization(e.target.value)} />}
            </Field>
            <Field label={directoryFieldLabels.email.fr}>
              {({ controlId }) => <Input id={controlId} type="email" value={email} disabled={busy} onChange={(e) => setEmail(e.target.value)} />}
            </Field>
            <Field label={directoryFieldLabels.phone.fr}>
              {({ controlId }) => <Input id={controlId} value={phone} disabled={busy} onChange={(e) => setPhone(e.target.value)} />}
            </Field>
            <Field label={directoryFieldLabels.country.fr}>
              {({ controlId }) => <Input id={controlId} value={country} disabled={busy} onChange={(e) => setCountry(e.target.value)} />}
            </Field>
          </>
        ) : (
          <>
            <Field label={directoryFieldLabels.city.fr}>
              {({ controlId }) => <Input id={controlId} value={city} disabled={busy} onChange={(e) => setCity(e.target.value)} />}
            </Field>
            <Field label={directoryFieldLabels.country.fr}>
              {({ controlId }) => <Input id={controlId} value={country} disabled={busy} onChange={(e) => setCountry(e.target.value)} />}
            </Field>
            <Field label={directoryFieldLabels.phone.fr}>
              {({ controlId }) => <Input id={controlId} value={contactPhone} disabled={busy} onChange={(e) => setContactPhone(e.target.value)} />}
            </Field>
            <Field label={directoryFieldLabels.notes.fr} hint="Tarif négocié / référence. Rendu inerte à l’affichage.">
              {({ controlId, describedBy }) => (
                <Textarea id={controlId} aria-describedby={describedBy} value={notes} disabled={busy} rows={3} maxLength={2000} onChange={(e) => setNotes(e.target.value)} />
              )}
            </Field>
          </>
        )}

        <Field label="Confidentialité">
          {({ controlId }) => (
            <Select id={controlId} value={confidentiality} disabled={busy} onChange={(e) => setConfidentiality(e.target.value as ConfidentialityCode)}>
              {CONFIDENTIALITY_OPTIONS.map((c) => (
                <option key={c} value={c}>
                  {confidentialityLabel(c).fr}
                </option>
              ))}
            </Select>
          )}
        </Field>
      </div>
    </Dialog>
  );
}
