// BC-02 — Onglet « Logistique » de l'espace mission (Logistics), US-022.
//
// PILOTE REFONTE UI (ADR-024) : reconstruit en Tailwind + fondation reskinnée (Field/Input/Select) —
// PLUS de @fluentui/react-components (contrainte « aucun Fluent à l'exécution sur l'écran pilote »).
// L'API, le câblage (attachLogistics) et les garde-fous sont CONSERVÉS.
//
// Rattachement de matériaux (voyage/programme/matériaux/justificatif) avec cloisonnement RH/Finance/
// protocole (R-ACC-04) : le serveur SEUL décide de l'habilitation de domaine et RENVOIE uniquement les
// items visibles — le front n'utilise AUCUN masquage CSS comme garde (R5 : non-rendu, pas grisé). Un
// domaine confidentiel élève la classification à C3 (aperçu affiché à l'utilisateur). Validation upload
// (taille/type) côté serveur : le 422 porte un champ pour un message ciblé sans perte de saisie (R2/R3).
// États couverts : vide (guidant), succès, erreur d'upload (reprise), permission refusée, offline.

import { useState } from 'react';
import { Field, Input, Select, StatusBadge } from '../../src/foundation';
import type { LogisticsItemView, MissionApi } from './missionApi';
import type { LogisticsDomainCode, LogisticsTypeCode } from './missionLabels';
import { confidentialityLabel, logisticsDomainLabel, logisticsDomainLabels, logisticsTypeLabels } from './missionLabels';

export interface MissionLogisticsTabProps {
  api: MissionApi;
  missionId: string;
  /** Items déjà visibles (fournis par l'espace mission, filtrés serveur). */
  items: LogisticsItemView[];
  onAttached?: (item: LogisticsItemView) => void;
}

type Banner = { intent: 'error' | 'warning' | 'success'; title: string; body: string; canRetry?: boolean };

export function MissionLogisticsTab({ api, missionId, items, onAttached }: MissionLogisticsTabProps) {
  const [type, setType] = useState<LogisticsTypeCode>('Receipt');
  const [domain, setDomain] = useState<LogisticsDomainCode>('General');
  const [label, setLabel] = useState('');
  const [fileName, setFileName] = useState('');
  const [fileSize, setFileSize] = useState(0);
  const [fieldError, setFieldError] = useState<{ field: string; message: string } | null>(null);
  const [banner, setBanner] = useState<Banner | null>(null);
  const [busy, setBusy] = useState(false);

  const domainMeta = logisticsDomainLabel(domain);

  const attach = async () => {
    setFieldError(null);
    setBanner(null);
    setBusy(true);
    const result = await api.attachLogistics({
      missionId,
      type,
      domain,
      label: label.trim(),
      fileName: fileName.trim() || undefined,
      fileSizeBytes: fileName.trim() ? fileSize : undefined,
    });
    setBusy(false);

    switch (result.kind) {
      case 'ok':
        onAttached?.(result.value);
        setLabel('');
        setFileName('');
        setFileSize(0);
        setBanner({ intent: 'success', title: 'Élément rattaché', body: 'Le matériau a été ajouté à la mission.' });
        break;
      case 'invalid':
        setFieldError({ field: result.field, message: result.message });
        break;
      case 'forbidden':
        // Non habilité sur ce domaine (cloisonnement) OU rôle non autorisé : message neutre, pas de fuite.
        setBanner({ intent: 'error', title: 'Action non autorisée', body: "Vous n'êtes pas habilité pour ce domaine." });
        break;
      case 'offline':
        // Dégradé réseau : reprise possible, le bouton Réessayer relance le rattachement à la reconnexion.
        setBanner({ intent: 'warning', title: 'Hors ligne', body: 'Connexion perdue — réessayez à la reconnexion.', canRetry: true });
        break;
      case 'unavailable':
      default:
        setBanner({ intent: "error", title: "Échec de l'ajout", body: 'Stockage indisponible. Réessayez.', canRetry: true });
    }
  };

  return (
    <section aria-labelledby="logistics-title" lang="fr">
      <h2 id="logistics-title" className="mb-3 text-lg font-semibold">
        Logistique <span aria-hidden="true">·</span>{' '}
        <span lang="en" className="text-sm font-normal text-ink-soft" aria-label="canonical term: Logistics">Logistics</span>
      </h2>

      {items.length === 0 ? (
        <div className="empty !py-6" role="status">
          <span className="ill" aria-hidden="true">∅</span>
          <h4>Aucun élément de logistique</h4>
          <p>Ajoutez un premier élément (voyage, programme, justificatif) ci-dessous.</p>
        </div>
      ) : (
        <ul className="dl" aria-label="Éléments de logistique visibles">
          {items.map((item) => {
            const dom = logisticsDomainLabel(item.domain);
            const cls = confidentialityLabel(item.classification);
            return (
              <li key={item.logisticsItemId}>
                <div className="who">
                  <div className="t">{item.label}</div>
                  {item.attachedFileName ? <div className="s">{item.attachedFileName}</div> : null}
                </div>
                <StatusBadge tone="neutral" en={dom.en}>{dom.fr}</StatusBadge>
                {cls.tone !== 'none' ? (
                  <StatusBadge tone={cls.tone === 'highly' ? 'danger' : 'conf'} en={cls.en}>{cls.fr}</StatusBadge>
                ) : null}
              </li>
            );
          })}
        </ul>
      )}

      <form
        className="mt-5 flex max-w-[560px] flex-col gap-4"
        onSubmit={(e) => {
          e.preventDefault();
          void attach();
        }}
      >
        <Field label="Type">
          {({ controlId }) => (
            <Select id={controlId} value={type} disabled={busy} onChange={(e) => setType(e.target.value as LogisticsTypeCode)}>
              {Object.entries(logisticsTypeLabels).map(([code, l]) => (
                <option key={code} value={code}>{l.fr}</option>
              ))}
            </Select>
          )}
        </Field>

        <Field label="Domaine" hint={domainMeta.confidential ? 'Domaine cloisonné — classé Fortement confidentiel (C3).' : undefined}>
          {({ controlId, describedBy }) => (
            <Select id={controlId} aria-describedby={describedBy} value={domain} disabled={busy} onChange={(e) => setDomain(e.target.value as LogisticsDomainCode)}>
              {Object.entries(logisticsDomainLabels).map(([code, l]) => (
                <option key={code} value={code}>{l.fr}</option>
              ))}
            </Select>
          )}
        </Field>

        <Field
          label="Intitulé"
          required
          error={fieldError?.field === 'label' ? fieldError?.message : undefined}
        >
          {({ controlId, describedBy }) => (
            <Input id={controlId} aria-describedby={describedBy} aria-required value={label} disabled={busy} onChange={(e) => setLabel(e.target.value)} />
          )}
        </Field>

        <Field
          label="Justificatif (fichier)"
          hint="Réservations hôtels/vols hors plateforme ; seuls les justificatifs sont rattachés."
          error={fieldError?.field === 'file' ? fieldError?.message : undefined}
        >
          {({ controlId, describedBy }) => (
            <input
              id={controlId}
              aria-describedby={describedBy}
              type="file"
              aria-label="Justificatif (fichier) — attachment"
              disabled={busy}
              onChange={(e) => {
                const f = e.target.files?.[0];
                setFileName(f?.name ?? '');
                setFileSize(f?.size ?? 0);
              }}
            />
          )}
        </Field>

        <div>
          <button type="submit" className="btn primary" disabled={busy}>Rattacher</button>
        </div>
      </form>

      {banner ? (
        <div role="status" aria-live="assertive" className="mt-4">
          <div className={`errorstate !py-4 !text-left`} style={{ padding: '12px 16px' }}>
            <h4 className="!mb-1">{banner.title}</h4>
            <p className="!mb-0">{banner.body}</p>
            {banner.canRetry ? (
              <button type="button" className="btn mt-3" onClick={() => void attach()}>Réessayer</button>
            ) : null}
          </div>
        </div>
      ) : null}
    </section>
  );
}
