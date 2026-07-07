// BC-04 — US-042 : « Uploader manuellement un Final Document » (origin = Uploaded, R-FIN-03).
//
// REFONTE UI (ADR-024, lane BC-04/BC-05) : reconstruit en Tailwind + DaisyUI (thème « edatadoc »). Il
// n'utilise PLUS @fluentui/react-components : il assemble la couche FONDATION (Field/Input, StatusBadge,
// SourceOfTruthBadge) + des utilitaires Tailwind. La LOGIQUE et le CÂBLAGE sont conservés.
//
// Alternative à l'assemblage (US-041) quand le document a été produit hors plateforme (Word, etc.).
// Assemblé DANS l'écran de consolidation (composant monté, pas isolé). États complets (R2) : idle /
// pré-vérification locale / upload en cours / succès / erreur (Réessayer) / permission refusée (neutre).
//
// Sécurité (R5) : AUCUNE décision côté client. La pré-validation (type/taille) n'est qu'un retour UX ; le
// serveur revérifie type MIME + extension + plafond + ANTIMALWARE AVANT tout stockage (SEC-REQ-20, AB-07)
// et reste souverain. Un refus (403) est neutre (non-divulgation). La confidentialité (C2/C3) est DÉCLARÉE
// par l'utilisateur ; le back applique l'habilitation (SEC-REQ-07) sur le Department propriétaire si C3.
// A11y (R3) : input fichier étiqueté, focus visible, statut annoncé (role="status"), jamais la couleur seule.
// Bilingue (R4) : libellés FR affichés + terme canonique EN en aria-label/title.

import { useRef, useState } from 'react';
import { Field, Input, StatusBadge } from '../../src/foundation';
import type {
  DocumentsApi,
  FinalDocumentReceiptView,
  UploadFinalDocumentPayload,
} from './documentsApi';
import { confidentialityLabel, type ConfidentialityCode, type DocumentTypeCode, type GroupingCode } from './documentsLabels';
import { documentsIssue, type DocumentsIssueView } from './documentsMessages';
import {
  ACCEPT_ATTRIBUTE,
  MAX_SIZE_LABEL,
  contentTypeForExtension,
  precheckUpload,
  type UploadPreCheck,
} from './documentsUploadValidation';
import { SourceOfTruthBadge } from './SourceOfTruthBadge';

type UploadState = 'idle' | 'uploading' | 'done' | 'error';

const IconUpload = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M12 15V3M8 7l4-4 4 4M4 15v4a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-4" /></svg>
);
const IconSubmit = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M5 12h14M13 6l6 6-6 6" /></svg>
);

export interface UploadFinalDocumentProps {
  api: DocumentsApi;
  missionId: string;
  /** Type/regroupement courants de l'écran de consolidation (cohérence de la clé Source of Truth). */
  documentType: DocumentTypeCode;
  grouping: GroupingCode;
  /** Après soumission au sign-off : navigation vers l'écran d'approbation (écran 13). */
  onSubmittedForSignOff?: (finalDocId: string) => void;
}

interface PickedFile {
  name: string;
  size: number;
  extension: string;
}

export function UploadFinalDocument({
  api,
  missionId,
  documentType,
  grouping,
  onSubmittedForSignOff,
}: UploadFinalDocumentProps) {
  const [file, setFile] = useState<PickedFile | null>(null);
  const [precheck, setPrecheck] = useState<UploadPreCheck | null>(null);
  const [classification, setClassification] = useState<ConfidentialityCode>('Confidential');
  const [ownerDept, setOwnerDept] = useState('');
  const [state, setState] = useState<UploadState>('idle');
  const [issue, setIssue] = useState<DocumentsIssueView | null>(null);
  const [receipt, setReceipt] = useState<FinalDocumentReceiptView | null>(null);
  const inputRef = useRef<HTMLInputElement | null>(null);

  const onPick = (chosen: { name: string; size: number } | null) => {
    setIssue(null);
    setReceipt(null);
    setState('idle');
    const result = precheckUpload(chosen);
    setPrecheck(result);
    setFile(result.ok && chosen ? { name: chosen.name, size: chosen.size, extension: result.extension } : null);
  };

  const canUpload = precheck?.ok === true && state !== 'uploading'
    && (classification !== 'HighlyConfidential' || ownerDept.trim() !== '');

  const upload = async () => {
    if (!file || precheck?.ok !== true) return;
    setState('uploading');
    setIssue(null);

    const payload: UploadFinalDocumentPayload = {
      missionId,
      documentType,
      grouping,
      classification,
      ownerDepartmentCode: classification === 'HighlyConfidential' ? ownerDept.trim() : undefined,
      // Référence logique du contenu (le back scanne type/taille/antimalware AVANT stockage). Le contenu
      // binaire réel transitera par un canal multipart dédié quand la couche d'upload back sera exposée.
      file: {
        filename: file.name,
        contentType: contentTypeForExtension(file.extension),
        sizeBytes: file.size,
        contentRef: `upload://${file.name}`,
      },
    };

    const result = await api.upload(payload);
    if (result.kind === 'ok') {
      setReceipt(result.value);
      setState('done');
    } else {
      setIssue(documentsIssue(result));
      setState('error'); // fichier choisi conservé pour un Réessayer immédiat
    }
  };

  const submitForSignOff = async () => {
    if (!receipt) return;
    const result = await api.submitForSignOff(receipt.finalDocId, receipt.versionId);
    // Ouvre le panneau sur l'identité du Sign-off RÉEL renvoyée par le serveur (T-006-F1), pas le finalDocId.
    if (result.kind === 'ok') onSubmittedForSignOff?.(result.value.signOffId ?? receipt.finalDocId);
  };

  const conf = confidentialityLabel(classification);
  const fileError = precheck && precheck.ok === false && precheck.reason !== 'empty' ? precheck.message : undefined;

  return (
    <section aria-labelledby="upload-title" lang="fr" className="mt-6">
      <div className="card">
        <h2 id="upload-title" className="m-0 text-[15px] font-semibold text-ink">
          Importer un document final <span className="font-normal text-ink-soft">· Upload final document</span>
        </h2>
        <p className="mt-1 text-ink-soft">
          Alternative à l'assemblage : importez un document produit hors plateforme.
        </p>
        {/* US-042 (R-AUDIT-09) : formats acceptés ET taille max annoncés EN AMONT (avant toute action),
            sourcés des constantes de validation (aucune valeur magique dupliquée). */}
        <p className="mt-1 text-xs text-ink-soft">
          Formats acceptés : {ACCEPT_ATTRIBUTE} · Taille maximale : {MAX_SIZE_LABEL}
        </p>

        <div className="mt-3">
          <Field label="Fichier à importer" error={fileError}>
            {({ controlId, describedBy }) => (
              <input
                ref={inputRef}
                id={controlId}
                aria-describedby={describedBy}
                type="file"
                accept={ACCEPT_ATTRIBUTE}
                aria-label="Choisir un fichier à importer (Choose a file to upload)"
                onChange={(e) => onPick(e.target.files?.[0] ?? null)}
              />
            )}
          </Field>
        </div>

        {file && (
          <p role="status" className="mt-1 text-ink-soft">Fichier sélectionné : {file.name}</p>
        )}

        <fieldset className="mt-4 m-0 border-0 p-0">
          <legend className="mb-1.5 text-[11px] font-semibold text-ink">Confidentialité déclarée / Declared confidentiality</legend>
          <div className="flex flex-col gap-1.5">
            <label className="flex items-center gap-2">
              <input
                type="radio"
                name="declared-confidentiality"
                className="accent-brand"
                value="Confidential"
                checked={classification === 'Confidential'}
                onChange={() => setClassification('Confidential')}
              />
              <span>Confidentiel (C2, par défaut)</span>
            </label>
            <label className="flex items-center gap-2">
              <input
                type="radio"
                name="declared-confidentiality"
                className="accent-brand"
                value="HighlyConfidential"
                checked={classification === 'HighlyConfidential'}
                onChange={() => setClassification('HighlyConfidential')}
              />
              <span>Fortement confidentiel (C3)</span>
            </label>
          </div>
          {conf.tone !== 'none' && (
            <div className="mt-2">
              <StatusBadge tone={classification === 'HighlyConfidential' ? 'danger' : 'conf'} en={conf.en}>
                {conf.fr}
              </StatusBadge>
            </div>
          )}
        </fieldset>

        {classification === 'HighlyConfidential' && (
          <div className="mt-3 max-w-[320px]">
            <Field label="Direction propriétaire (obligatoire pour C3)" required>
              {({ controlId }) => (
                <Input
                  id={controlId}
                  value={ownerDept}
                  onChange={(e) => setOwnerDept(e.target.value)}
                  aria-label="Direction propriétaire du contenu fortement confidentiel"
                />
              )}
            </Field>
          </div>
        )}

        <div className="mt-4">
          <button type="button" className="btn primary" disabled={!canUpload} onClick={() => void upload()}>
            {IconUpload}Importer le document / Upload
          </button>
        </div>

        {state === 'uploading' && (
          <div role="status" aria-live="polite" aria-busy="true" className="mt-3 text-ink-soft">
            Import et contrôle du fichier en cours…
          </div>
        )}

        {state === 'error' && issue && (
          <div role="alert" className="errorstate mt-3 !py-4 !text-left" style={{ padding: '12px 16px' }}>
            <h4 className="!mb-1">{issue.title}</h4>
            <p className="!mb-3">{issue.message}</p>
            {issue.retryable && (
              <button type="button" className="btn" onClick={() => void upload()}>Réessayer</button>
            )}
          </div>
        )}

        {state === 'done' && receipt && (
          <div role="status" aria-live="polite" className="mt-3">
            <p className="mb-2 font-semibold text-ink">Document final importé.</p>
            <SourceOfTruthBadge
              state={receipt.isCurrentSourceOfTruth ? 'PendingApproval' : 'Superseded'}
              ordinal={receipt.ordinal}
            />
            <div className="mt-3">
              <button type="button" className="btn primary" onClick={() => void submitForSignOff()}>
                {IconSubmit}Soumettre au sign-off / Submit for sign-off
              </button>
            </div>
          </div>
        )}
      </div>
    </section>
  );
}
