// BC-03 · US-030 — Écran « Créer une demande d'inputs » (Create Input Request).
//
// REFONTE UI (ADR-024, patron du pilote MissionWorkspace) : plus aucun @fluentui/react-components —
// l'écran ASSEMBLE la FONDATION reskinnée (Field/Input/Textarea/Select, EmptyState/ErrorState/
// PermissionDeniedState, StatusBadge) + les classes de la couche partagée (`.form .field .dircheck
// .formfoot .card`) et des utilitaires Tailwind là où la maquette diverge. Cible visuelle :
// livrables/02-ui/prototypes/creer-demande-input.html.
//
// Point d'entrée du Parcours 2 (DataDoc P03/P05). LOGIQUE et CÂBLAGE conservés : requestsApi.createRequest.
// Invariant R-INP-01 protégé côté front (champs obligatoires + ≥1 Direction + échéance future) EN PLUS
// de la garde serveur (source de vérité). Anti RUX1 : un échec d'envoi NE VIDE JAMAIS la saisie.
// Couverture d'états (R2) : Vide (formulaire guidé) / Erreur (validation champ + envoi récupérable) /
// Succès (accusé + redirection) / Permission refusée (rôle non DataDoc — R5, formulaire non rendu, AR).
// A11y (R3) : aria-required, erreurs liées au champ, région live, libellés FR + canonique EN en aria.

import { useMemo, useRef, useState } from 'react';
import { Field, Input, Select, Textarea } from '../../src/foundation';
import type { CreateInputRequestPayload, InputRequestDraftPayload, RequestsApi } from './requestsApi';
import type { ConfidentialityCode } from './requestsLabels';
import { classificationOptions, knownDepartments, requestsEntityLabels } from './requestsLabels';

type ViewState = 'form' | 'submitting' | 'success' | 'error' | 'unavailable' | 'forbidden';

// US-030 (R-AUDIT-09) — Défauts INTELLIGENTS pré-remplis à l'ouverture (AC Gherkin :61-64). Ils réduisent
// l'effort de saisie pour un briefing du bureau du SG ; entièrement modifiables. Le contexte de mission ne
// change pas ces valeurs au MVP (aucune source de contexte enrichi), mais l'état Vide n'est jamais nu.
const SMART_DEFAULTS = {
  audience: 'Secrétaire Général',
  typeOfSpeech: 'Note de briefing',
  length: '2 pages',
} as const;

/** Normalise pour une recherche de Direction tolérante à la casse et aux accents. */
function normalizeDept(text: string): string {
  return text.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();
}

export interface CreateInputRequestProps {
  api: RequestsApi;
  /** Rôle habilité à créer une demande (DataDoc P03/P05). Faux => état permission refusée (R5). */
  canCreate: boolean;
  /** Mission de rattachement (optionnelle : une demande peut être cadrée hors contexte mission). */
  missionId?: string;
  /** IM2 — Déclenché par le bouton « Voir le suivi des demandes » de l'écran de succès (jamais au succès
   *  automatiquement, pour laisser l'accusé visible). Doit router vers le suivi des demandes. */
  onCreated?: (requestId: string) => void;
  onExit?: () => void;
}

interface FieldError {
  field: string;
  message: string;
}

const todayIso = () => new Date().toISOString().slice(0, 10);

const IconSend = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M22 2L11 13M22 2l-7 20-4-9-9-4z" /></svg>
);
const IconCheck = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true"><path d="M20 6L9 17l-5-5" /></svg>
);

export function CreateInputRequest({ api, canCreate, missionId, onCreated, onExit }: CreateInputRequestProps) {
  const [title, setTitle] = useState('');
  const [deliverables, setDeliverables] = useState('');
  const [topic, setTopic] = useState('');
  // Défauts intelligents pré-remplis (US-030) — état Vide guidé, jamais des champs nus.
  const [audience, setAudience] = useState<string>(SMART_DEFAULTS.audience);
  const [typeOfSpeech, setTypeOfSpeech] = useState<string>(SMART_DEFAULTS.typeOfSpeech);
  const [length, setLength] = useState<string>(SMART_DEFAULTS.length);
  const [comments, setComments] = useState('');
  const [sendBy, setSendBy] = useState('');
  const [classification, setClassification] = useState<ConfidentialityCode>('PublicInternal');
  const [departments, setDepartments] = useState<string[]>([]);
  // US-030 : recherche/filtre du sélecteur de Directions (~20 directions à terme).
  const [deptQuery, setDeptQuery] = useState('');

  const [state, setState] = useState<ViewState>('form');
  const [fieldError, setFieldError] = useState<FieldError | null>(null);
  const [createdRequestId, setCreatedRequestId] = useState<string | null>(null);
  // US-030 : accusé « brouillon enregistré » (région live), sans quitter le formulaire.
  const [draftNotice, setDraftNotice] = useState<string | null>(null);
  const [savingDraft, setSavingDraft] = useState(false);
  const titleRef = useRef<HTMLInputElement>(null);

  const toggleDepartment = (code: string, checked: boolean) =>
    setDepartments((prev) => (checked ? [...new Set([...prev, code])] : prev.filter((c) => c !== code)));

  // Directions filtrées par la recherche ; les Directions DÉJÀ sélectionnées restent toujours visibles.
  const visibleDepartments = useMemo(() => {
    const q = normalizeDept(deptQuery.trim());
    if (q.length === 0) return knownDepartments;
    return knownDepartments.filter(
      (d) => departments.includes(d.code) || normalizeDept(`${d.fr} ${d.en} ${d.code}`).includes(q),
    );
  }, [deptQuery, departments]);

  // R-INP-01 : « Envoyer » actif seulement si les obligatoires sont satisfaits et l'échéance future.
  const isFuture = sendBy.length > 0 && sendBy > todayIso();
  const canSubmit = useMemo(
    () =>
      title.trim().length > 0 &&
      deliverables.trim().length > 0 &&
      topic.trim().length > 0 &&
      departments.length >= 1 &&
      isFuture,
    [title, deliverables, topic, departments, isFuture],
  );

  const submit = async () => {
    setFieldError(null);

    // Validation champ par champ (message non technique), focus sur le 1er champ invalide (R3).
    if (title.trim().length === 0) {
      setFieldError({ field: 'Title', message: 'Renseignez le titre de la demande.' });
      titleRef.current?.focus();
      return;
    }
    if (deliverables.trim().length === 0) {
      setFieldError({ field: 'Deliverables', message: 'Renseignez le(s) livrable(s) attendu(s).' });
      return;
    }
    if (topic.trim().length === 0) {
      setFieldError({ field: 'Topic', message: 'Renseignez le sujet de la demande.' });
      return;
    }
    if (departments.length === 0) {
      setFieldError({ field: 'TargetDepartments', message: 'Choisissez au moins une Direction destinataire.' });
      return;
    }
    if (!isFuture) {
      setFieldError({ field: 'SendBy', message: "L'échéance doit être une date future." });
      return;
    }

    const payload: CreateInputRequestPayload = {
      missionId,
      title: title.trim(),
      deliverables: deliverables.trim(),
      topic: topic.trim(),
      audience: audience.trim() || undefined,
      typeOfSpeech: typeOfSpeech.trim() || undefined,
      length: length.trim() || undefined,
      comments: comments.trim() || undefined,
      targetDepartmentCodes: departments,
      // Échéance en fin de journée locale, transmise en ISO 8601 (le serveur reste la garde « future »).
      sendBy: new Date(`${sendBy}T23:59:59`).toISOString(),
      classification,
    };

    setState('submitting');
    const result = await api.createRequest(payload);
    switch (result.kind) {
      case 'ok':
        // IM2 : on NE navigue PAS ici. L'accusé « Demande envoyée à {N} Direction(s) » doit rester
        // VISIBLE et lu par l'utilisateur ; ce sont les boutons de l'écran de succès (« Voir le suivi
        // des demandes » → onCreated ; « Terminer » → onExit) qui pilotent la navigation ensuite.
        setCreatedRequestId(result.value.requestId);
        setState('success');
        return;
      case 'invalid':
        setFieldError({ field: result.field ?? '(global)', message: result.message ?? 'Saisie invalide.' });
        setState('form');
        return;
      case 'forbidden':
        setState('forbidden');
        return;
      case 'conflict':
        setFieldError({ field: '(global)', message: result.message ?? 'Conflit lors de la création.' });
        setState('form');
        return;
      case 'unavailable':
        setState('unavailable');
        return;
      default:
        setState('error');
    }
  };

  // US-030 (R-AUDIT-09) — Enregistrer comme BROUILLON : persiste la saisie SANS émettre. Un brouillon peut
  // être incomplet (aucune validation R-INP-01) ; les champs vides sont OMIS du corps. On reste sur le
  // formulaire avec un accusé (zéro cul-de-sac). La garde DataDoc reste appliquée côté serveur.
  const saveDraft = async () => {
    setDraftNotice(null);
    setFieldError(null);
    const payload: InputRequestDraftPayload = {
      missionId,
      title: title.trim() || undefined,
      deliverables: deliverables.trim() || undefined,
      topic: topic.trim() || undefined,
      audience: audience.trim() || undefined,
      typeOfSpeech: typeOfSpeech.trim() || undefined,
      length: length.trim() || undefined,
      comments: comments.trim() || undefined,
      targetDepartmentCodes: departments,
      sendBy: sendBy ? new Date(`${sendBy}T23:59:59`).toISOString() : undefined,
      classification,
    };
    setSavingDraft(true);
    const result = await api.saveInputRequestDraft(payload);
    setSavingDraft(false);
    switch (result.kind) {
      case 'ok':
        setDraftNotice(`Brouillon enregistré (réf. ${result.value.draftRef}). Vous pourrez le compléter et l’envoyer plus tard.`);
        return;
      case 'forbidden':
        setState('forbidden');
        return;
      case 'unavailable':
        setState('unavailable');
        return;
      default:
        setFieldError({ field: '(global)', message: 'L’enregistrement du brouillon a échoué. Vous pouvez réessayer.' });
    }
  };

  // R5 — rôle non habilité : le formulaire n'est PAS rendu (aucune fuite), sortie proposée (AR).
  if (!canCreate) {
    return (
      <section aria-labelledby="create-req-title" lang="fr">
        <h1 id="create-req-title" className="visually-hidden">Créer une demande d’inputs</h1>
        <div className="card denied" role="status" style={{ maxWidth: 520, margin: '24px auto' }}>
          <span className="ill" aria-hidden="true">⦸</span>
          <h4>Action non disponible</h4>
          <p>
            La création de demandes d’inputs est réservée aux profils DataDoc (P03/P05). Votre profil n’est
            pas habilité — le serveur reste l’autorité.
          </p>
          {onExit ? (
            <button type="button" className="btn" onClick={onExit}>Revenir à l’espace mission</button>
          ) : null}
        </div>
      </section>
    );
  }

  if (state === 'success') {
    return (
      <section aria-labelledby="create-req-title" lang="fr">
        <h1 id="create-req-title" className="visually-hidden">Créer une demande d’inputs</h1>
        <div className="card empty" role="status" aria-live="polite" style={{ maxWidth: 560, margin: '24px auto' }}>
          <span className="ill" aria-hidden="true" style={{ borderColor: 'var(--success)', color: 'var(--success)' }}>{IconCheck}</span>
          <h4>Demande envoyée à {departments.length} Direction{departments.length > 1 ? 's' : ''}</h4>
          <p>
            Un document draft a été créé pour chaque Direction ciblée (statut « En attente ») et une
            notification plateforme a été émise.
            {createdRequestId ? ` Référence : ${createdRequestId}.` : ''}
          </p>
          <div style={{ display: 'flex', gap: 10, justifyContent: 'center', flexWrap: 'wrap' }}>
            {onCreated && createdRequestId ? (
              <button type="button" className="btn primary" onClick={() => onCreated(createdRequestId)}>
                Voir le suivi des demandes
              </button>
            ) : null}
            {onExit ? (
              <button type="button" className="btn" onClick={onExit}>Terminer</button>
            ) : null}
          </div>
        </div>
      </section>
    );
  }

  const submitting = state === 'submitting';
  const err = (f: string) => (fieldError?.field === f ? fieldError.message : undefined);
  const selectedDepts = knownDepartments.filter((d) => departments.includes(d.code));

  return (
    <section aria-labelledby="create-req-title" lang="fr">
      <div className="crumb">
        <a href="#/request-centre">Collaboration</a> › <a href="#/suivi-demandes">Suivi des demandes</a> › Nouvelle demande d’input
      </div>

      <div className="pagehead pagehead-row">
        <div>
          <h1 id="create-req-title" title={requestsEntityLabels.inputRequest.en}>
            Créer une demande d’inputs
          </h1>
          <p className="sub">
            {missionId ? <>Mission <b>{missionId}</b> · </> : null}
            Cadrez la demande et ciblez les Directions destinataires.
          </p>
        </div>
      </div>

      {/* Région live : annonce l'envoi / la sauvegarde en cours aux lecteurs d'écran (R3). */}
      <div role="status" aria-live="polite" aria-busy={submitting || savingDraft} className="visually-hidden">
        {submitting ? 'Envoi de la demande…' : savingDraft ? 'Enregistrement du brouillon…' : ''}
      </div>

      {/* Accusé « brouillon enregistré » (US-030) — reste sur le formulaire, zéro cul-de-sac. */}
      {draftNotice ? (
        <div role="status" aria-live="polite" className="mb-3">
          <div
            className="flex items-center justify-between gap-3"
            style={{ padding: '10px 16px', background: 'var(--success-bg)', color: 'var(--success)', borderRadius: 'var(--radius-m)' }}
          >
            <span>{draftNotice}</span>
            <button type="button" className="btn ghost" onClick={() => setDraftNotice(null)}>Fermer</button>
          </div>
        </div>
      ) : null}

      <div className="grid gap-6 items-start md:grid-cols-[1.55fr_1fr]">
        {/* --- Formulaire guidé --- */}
        <form
          className="card"
          onSubmit={(e) => {
            e.preventDefault();
            void submit();
          }}
          style={{ display: 'flex', flexDirection: 'column', gap: 'var(--sp-l)' }}
        >
          <Field label={<span title="Title">Titre</span>} required error={err('Title')}>
            {({ controlId, describedBy }) => (
              // Input natif (et non la primitive fondation) pour porter le ref de focus-sur-erreur (R3).
              <input
                className="input"
                id={controlId}
                ref={titleRef}
                value={title}
                disabled={submitting}
                onChange={(e) => setTitle(e.target.value)}
                aria-label="Titre (canonical: Title)"
                aria-required="true"
                aria-describedby={describedBy}
                placeholder="Ex. Note de synthèse trimestrielle Q3"
              />
            )}
          </Field>

          <Field label={<span title="Deliverables">Livrables</span>} required error={err('Deliverables')}>
            {({ controlId, describedBy }) => (
              <Input
                id={controlId}
                value={deliverables}
                disabled={submitting}
                onChange={(e) => setDeliverables(e.target.value)}
                aria-label="Livrables (canonical: Deliverables)"
                aria-required="true"
                aria-describedby={describedBy}
              />
            )}
          </Field>

          <Field label={<span title="Topic">Sujet</span>} required error={err('Topic')}>
            {({ controlId, describedBy }) => (
              <Input
                id={controlId}
                value={topic}
                disabled={submitting}
                onChange={(e) => setTopic(e.target.value)}
                aria-label="Sujet (canonical: Topic)"
                aria-required="true"
                aria-describedby={describedBy}
              />
            )}
          </Field>

          <div className="fieldrow" style={{ gridTemplateColumns: '1fr 1fr 1fr' }}>
            <Field label="Auditoire">
              {({ controlId }) => (
                <Input id={controlId} value={audience} disabled={submitting} onChange={(e) => setAudience(e.target.value)} aria-label="Auditoire (canonical: Audience)" />
              )}
            </Field>
            <Field label="Type d’intervention">
              {({ controlId }) => (
                <Input id={controlId} value={typeOfSpeech} disabled={submitting} onChange={(e) => setTypeOfSpeech(e.target.value)} aria-label="Type d’intervention (canonical: Type of speech)" />
              )}
            </Field>
            <Field label="Longueur">
              {({ controlId }) => (
                <Input id={controlId} value={length} disabled={submitting} onChange={(e) => setLength(e.target.value)} aria-label="Longueur (canonical: Length)" />
              )}
            </Field>
          </div>

          <Field
            label={<span title="Send by">Échéance (à rendre pour)</span>}
            required
            hint="La date doit être future."
            error={err('SendBy') ?? (sendBy && !isFuture ? 'L’échéance doit être une date future.' : undefined)}
          >
            {({ controlId, describedBy }) => (
              <Input
                id={controlId}
                type="date"
                value={sendBy}
                min={todayIso()}
                disabled={submitting}
                onChange={(e) => setSendBy(e.target.value)}
                aria-label="Échéance (canonical: Send by) — doit être future"
                aria-required="true"
                aria-describedby={describedBy}
              />
            )}
          </Field>

          <Field label="Niveau de confidentialité">
            {({ controlId }) => (
              <Select
                id={controlId}
                value={classification}
                disabled={submitting}
                onChange={(e) => setClassification(e.target.value as ConfidentialityCode)}
                aria-label="Niveau de confidentialité (canonical: Confidentiality level)"
              >
                {classificationOptions.map((o) => (
                  <option key={o.code} value={o.code}>{o.fr}</option>
                ))}
              </Select>
            )}
          </Field>

          {/* Ciblage des Directions — au moins une (R-INP-01) ; 1 draft créé par Direction (R-INP-02). */}
          <div className={err('TargetDepartments') ? 'field invalid' : 'field'}>
            <label id="dirs-label" title="Departments">
              Directions destinataires <span className="req" aria-hidden="true">*</span>
            </label>
            <p className="hint" id="dirs-hint">
              Sélectionnez au moins une Direction (Department). Un document draft sera créé pour chacune.
            </p>
            {/* US-030 : recherche/filtre des Directions (≈20 à terme). Le filtre est une commodité de saisie. */}
            <div className="mb-2.5" style={{ maxWidth: 320 }}>
              <Input
                type="search"
                value={deptQuery}
                disabled={submitting}
                placeholder="Filtrer les Directions…"
                onChange={(e) => setDeptQuery(e.target.value)}
                aria-label="Rechercher une Direction (Department) à cibler"
              />
            </div>
            <div
              role="group"
              aria-labelledby="dirs-label"
              aria-describedby="dirs-hint dept-count"
              className="grid gap-2.5"
              style={{ gridTemplateColumns: 'repeat(auto-fill, minmax(190px, 1fr))' }}
            >
              {visibleDepartments.length === 0 ? (
                <p className="hint" role="status" style={{ gridColumn: '1 / -1', fontStyle: 'italic' }}>
                  Aucune Direction ne correspond à « {deptQuery} ».
                </p>
              ) : null}
              {visibleDepartments.map((d) => {
                const checked = departments.includes(d.code);
                return (
                  <label
                    key={d.code}
                    className="flex cursor-pointer items-center gap-2.5 rounded-m border p-2.5 text-[13px]"
                    style={{
                      borderColor: checked ? 'var(--brand)' : 'var(--stroke)',
                      background: checked ? 'var(--subtle)' : 'var(--bg)',
                      color: checked ? 'var(--brand)' : 'inherit',
                      fontWeight: checked ? 600 : 400,
                    }}
                  >
                    <input
                      type="checkbox"
                      disabled={submitting}
                      checked={checked}
                      onChange={(e) => toggleDepartment(d.code, e.target.checked)}
                      aria-label={`${d.fr} (canonical: ${d.en})`}
                      style={{ width: 16, height: 16, accentColor: 'var(--brand)', flex: '0 0 16px' }}
                    />
                    <span>{d.fr} <span className="v" style={{ fontSize: 11 }}>{d.en}</span></span>
                  </label>
                );
              })}
            </div>
            <p className="selcount hint" id="dept-count" role="status">
              {departments.length === 0
                ? 'Aucune Direction sélectionnée.'
                : `${departments.length} Direction${departments.length > 1 ? 's' : ''} sélectionnée${departments.length > 1 ? 's' : ''}.`}
            </p>
            {err('TargetDepartments') ? (
              <span className="err" role="alert"><span aria-hidden="true">⚠ </span>{err('TargetDepartments')}</span>
            ) : null}
          </div>

          <Field label="Commentaires">
            {({ controlId }) => (
              <Textarea id={controlId} value={comments} disabled={submitting} onChange={(e) => setComments(e.target.value)} aria-label="Commentaires (canonical: Comments)" />
            )}
          </Field>

          {fieldError?.field === '(global)' ? (
            <div className="errorstate !py-4 !text-left" role="alert" style={{ padding: '12px 16px' }}>
              <p className="!mb-0 text-danger">{fieldError.message}</p>
            </div>
          ) : null}

          {state === 'error' || state === 'unavailable' ? (
            <div className="errorstate !text-left" role="alert" style={{ padding: 16, border: '1px solid var(--danger)', borderRadius: 'var(--radius-m)', background: 'var(--danger-bg)' }}>
              <b style={{ color: 'var(--danger)' }}>
                {state === 'unavailable' ? 'Service momentanément indisponible.' : 'L’envoi a échoué.'}
              </b>{' '}
              Vos informations sont conservées. Vous pouvez réessayer.
              <div style={{ marginTop: 10 }}>
                <button type="button" className="btn danger" onClick={() => void submit()}>Réessayer</button>
              </div>
            </div>
          ) : null}

          {state === 'forbidden' ? (
            <div className="errorstate !py-4 !text-left" role="alert" style={{ padding: '12px 16px' }}>
              <p className="!mb-0 text-danger">
                Création refusée : vous n’êtes pas autorisé. Aucune demande n’a été créée.
              </p>
            </div>
          ) : null}

          <div className="formfoot" style={{ margin: '4px -20px -18px', borderRadius: '0 0 var(--radius-l) var(--radius-l)' }}>
            {onExit ? (
              <button type="button" className="btn ghost" disabled={submitting || savingDraft} onClick={onExit}>Annuler</button>
            ) : null}
            {/* US-030 : « Enregistrer comme brouillon » — persiste sans émettre (aucune validation requise). */}
            <button type="button" className="btn" disabled={submitting || savingDraft} onClick={() => void saveDraft()}>
              {savingDraft ? 'Enregistrement…' : 'Enregistrer comme brouillon'}
            </button>
            <button type="submit" className="btn primary" disabled={submitting || savingDraft || !canSubmit}>
              {IconSend}Envoyer la demande
            </button>
          </div>
        </form>

        {/* --- Carte d'aperçu live (maquette) --- */}
        <aside
          className="card"
          aria-label="Aperçu de la demande et de la notification"
          style={{ position: 'sticky', top: 16, padding: 0, overflow: 'hidden' }}
        >
          <div style={{ background: 'var(--brand)', color: '#fff', padding: '12px 16px', fontWeight: 600 }}>Aperçu de la demande</div>
          <div style={{ padding: '18px 20px', display: 'flex', flexDirection: 'column', gap: 16 }}>
            <PreviewField label="Sujet" value={topic.trim() || undefined} fallback="Non renseigné" />
            <div>
              <div className="pl hint" style={{ textTransform: 'uppercase', letterSpacing: '.04em', fontWeight: 600 }}>Directions sollicitées</div>
              {selectedDepts.length === 0 ? (
                <span className="hint" style={{ fontStyle: 'italic' }}>Aucune sélection</span>
              ) : (
                <ul className="chips" style={{ listStyle: 'none', margin: '4px 0 0', padding: 0 }}>
                  {selectedDepts.map((d) => (
                    <li key={d.code} className="chip">{d.fr}</li>
                  ))}
                </ul>
              )}
            </div>
            <div className="grid grid-cols-2 gap-3.5">
              <PreviewField label="Échéance" value={sendBy ? new Date(sendBy).toLocaleDateString('fr-FR') : undefined} fallback="—" />
              <PreviewField label="Livrables" value={deliverables.trim() || undefined} fallback="Standard" />
            </div>
            <div className="flex items-start gap-2 rounded-m p-3 text-xs" style={{ background: 'var(--info-bg)', color: 'var(--info)' }} role="note">
              <span aria-hidden="true">ℹ</span>
              <span>Une notification <b>plateforme</b> sera émise vers chaque Direction ciblée (pas d’e-mail au MVP).</span>
            </div>
          </div>
        </aside>
      </div>
    </section>
  );
}

function PreviewField({ label, value, fallback }: { label: string; value?: string; fallback: string }) {
  return (
    <div>
      <div className="pl hint" style={{ textTransform: 'uppercase', letterSpacing: '.04em', fontWeight: 600 }}>{label}</div>
      <div className={value ? 'text-ink' : 'hint'} style={value ? undefined : { fontStyle: 'italic' }}>
        {value ?? fallback}
      </div>
    </div>
  );
}
