// BC-01 · US-011 — Écran « Enregistrer une invitation » (Register Engagement Invitation).
//
// REFONTE UI (ADR-024) : reconstruit en assemblant la FONDATION partagée (Field/Input/Select de Form.tsx,
// PermissionDeniedState/ErrorState de States.tsx) + les classes sémantiques d'index.css (.formcard .formbody
// .field .fieldrow .formfoot .btn …) + utilitaires Tailwind là où la maquette diverge. Plus AUCUN
// @fluentui/react-components. Cible visuelle : livrables/02-ui/prototypes/enregistrer-invitation.html.
//
// LOGIQUE ET CÂBLAGE CONSERVÉS : validation des champs requis (message lié via aria, focus 1er invalide,
// soumission bloquée si invalide), invariant R-ENG-01 (fin >= début) protégé côté front EN PLUS de la garde
// serveur (source de vérité), câblage engagementApi.register, payload RegisterEngagementInput inchangé.
// EngagementType/confidentialité = ensembles FERMÉS (Select). Anti-perte de saisie : un échec d'envoi NE VIDE
// JAMAIS le formulaire. Couverture d'états (R2) : Vide/saisie / Erreur (validation + envoi récupérable) /
// Succès (accusé + enchaînement, zéro cul-de-sac) / Accès refusé (rôle non P05 — R5, formulaire NON rendu).
// A11y (R3) : aria-required, erreurs liées au champ (aria-describedby via Field), région live, libellés FR +
// canonique EN en aria. Convention UI : un seul mot d'entité exposé = « Mission » ; « Engagement » en aria.

import { useMemo, useRef, useState } from 'react';
import {
  ErrorState,
  Field,
  Input,
  PermissionDeniedState,
  Select,
} from '../../src/foundation';
import type { EngagementApi, RegisterEngagementInput } from './engagementApi';
import type { ConfidentialityCode, EngagementTypeCode } from './planningLabels';
import { confidentialityOptions, engagementTypeOptions, planningEntityLabels } from './planningLabels';

type ViewState = 'form' | 'submitting' | 'success' | 'error' | 'unavailable' | 'forbidden';

export interface RegisterInvitationProps {
  api: EngagementApi;
  /** Rôle habilité à enregistrer une invitation (Support/Coordinator P05). Faux => permission refusée (R5). */
  canRegister: boolean;
  /** Ouverture de l'engagement créé (vers l'écran de décision). */
  onRegistered?: (engagementId: string) => void;
  onExit?: () => void;
}

interface FieldError {
  field: string;
  message: string;
}

export function RegisterInvitation({ api, canRegister, onRegistered, onExit }: RegisterInvitationProps) {
  const [title, setTitle] = useState('');
  const [type, setType] = useState<EngagementTypeCode>('Meeting');
  const [country, setCountry] = useState('');
  const [location, setLocation] = useState('');
  const [start, setStart] = useState('');
  const [end, setEnd] = useState('');
  // US-011 (R-AUDIT-08) : défaut FAIL-SAFE = le plus restrictif applicable (C3). Le formulaire ne
  // pré-sélectionne JAMAIS le niveau le moins restrictif ; P05 abaisse consciemment si nécessaire.
  const [confidentiality, setConfidentiality] = useState<ConfidentialityCode>('HighlyConfidential');

  const [state, setState] = useState<ViewState>('form');
  const [fieldError, setFieldError] = useState<FieldError | null>(null);
  const [createdId, setCreatedId] = useState<string | null>(null);
  // La primitive Input de la fondation ne transfère pas de ref (mapping 1:1 CSS) : on cible le contrôle
  // par l'id fourni par Field pour placer le focus sur le premier champ invalide (a11y, R3).
  const titleControlId = useRef<string | null>(null);
  const focusTitle = () => {
    if (typeof document !== 'undefined' && titleControlId.current) {
      document.getElementById(titleControlId.current)?.focus();
    }
  };

  // R-ENG-01 : la fin doit être postérieure ou égale au début (validé aussi côté serveur).
  const datesValid = start.length > 0 && end.length > 0 && end >= start;
  const canSubmit = useMemo(
    () => title.trim().length > 0 && country.trim().length > 0 && location.trim().length > 0 && datesValid,
    [title, country, location, datesValid],
  );

  const submit = async () => {
    setFieldError(null);
    if (title.trim().length === 0) {
      setFieldError({ field: 'Title', message: 'Renseignez l’objet de l’invitation.' });
      focusTitle();
      return;
    }
    if (country.trim().length === 0) {
      setFieldError({ field: 'Country', message: 'Renseignez le pays.' });
      return;
    }
    if (location.trim().length === 0) {
      setFieldError({ field: 'Location', message: 'Renseignez le lieu.' });
      return;
    }
    if (start.length === 0 || end.length === 0) {
      setFieldError({ field: 'DateRange', message: 'Renseignez les dates de début et de fin.' });
      return;
    }
    if (end < start) {
      setFieldError({ field: 'DateRange', message: 'La fin doit être postérieure ou égale au début.' });
      return;
    }

    const payload: RegisterEngagementInput = {
      title: title.trim(),
      type,
      country: country.trim(),
      location: location.trim(),
      start: new Date(`${start}T00:00:00`).toISOString(),
      end: new Date(`${end}T23:59:59`).toISOString(),
      confidentiality,
    };

    setState('submitting');
    const result = await api.register(payload);
    switch (result.kind) {
      case 'ok':
        setCreatedId(result.value.engagementId);
        setState('success');
        return;
      case 'invalid':
        setFieldError({ field: result.field, message: result.message });
        setState('form');
        return;
      case 'forbidden':
        setState('forbidden');
        return;
      case 'unavailable':
        setState('unavailable');
        return;
      default:
        setState('error');
    }
  };

  // R5 — rôle non habilité (≠ P05) : le formulaire n'est PAS rendu (aucune fuite), sortie proposée.
  // Le serveur reste seul juge ; ce masquage front s'ajoute à la garde serveur (R-ACC-02).
  if (!canRegister) {
    return (
      <section aria-labelledby="reg-inv-title" lang="fr">
        <div className="crumb">
          <a href="#/invitations">Invitations &amp; décisions</a> › Enregistrer une invitation
        </div>
        <div className="formcard">
          <div className="formbody">
            <PermissionDeniedState
              title="Enregistrement réservé au profil Support"
              description="Seul le profil Support (P05) peut enregistrer une invitation. Votre profil actuel ne dispose pas de ce droit."
              action={{ label: 'Retour aux invitations', onClick: () => onExit?.() }}
            />
          </div>
        </div>
        <span id="reg-inv-title" className="visually-hidden">
          Enregistrer une invitation — accès non autorisé
        </span>
      </section>
    );
  }

  // Succès (accusé + enchaînement) — zéro cul-de-sac (R2).
  if (state === 'success') {
    return (
      <section aria-labelledby="reg-inv-title" lang="fr">
        <div className="crumb">
          <a href="#/invitations">Invitations &amp; décisions</a> › Enregistrer une invitation
        </div>
        <div className="formcard" role="status" aria-live="polite">
          <div className="formbody items-center text-center">
            <span
              className="flex h-14 w-14 items-center justify-center rounded-full text-[color:var(--success)]"
              style={{ border: '3px solid var(--success)' }}
              aria-hidden="true"
            >
              <svg width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={3}>
                <path d="M20 6 9 17l-5-5" />
              </svg>
            </span>
            <h1 id="reg-inv-title" className="m-0 text-[color:var(--fg)]" style={{ fontSize: 'var(--fs-400)' }}>
              Invitation enregistrée
            </h1>
            <p className="m-0 text-[color:var(--fg2)]">
              La mission est en attente de décision d’engagement (statut « À décider »). Une entrée immuable a été
              ajoutée au journal d’audit.{createdId ? ` Référence : ${createdId}.` : ''}
            </p>
            <div className="mt-1.5 flex flex-wrap justify-center gap-2.5">
              <button type="button" className="btn" onClick={resetForm}>
                Enregistrer une autre invitation
              </button>
              {onRegistered && createdId ? (
                <button type="button" className="btn primary" onClick={() => onRegistered(createdId)}>
                  Aller à la décision d’engagement
                </button>
              ) : null}
              {onExit ? (
                <button type="button" className="btn ghost" onClick={onExit}>
                  Terminer
                </button>
              ) : null}
            </div>
          </div>
        </div>
      </section>
    );
  }

  const submitting = state === 'submitting';
  // #13b — garde-fou d'information (aucun impact sur le cloisonnement ni les droits) : un engagement classé
  // Confidentiel ou Fortement confidentiel disparaîtra de la liste de l'auteur après enregistrement (seuls les
  // profils habilités le verront). On avertit l'utilisateur AVANT qu'il ne s'étonne de sa disparition.
  const confidentialWarning = confidentiality === 'Confidential' || confidentiality === 'HighlyConfidential';
  const err = (f: string) => (fieldError?.field === f ? fieldError.message : undefined);
  const dateErr = err('DateRange') ?? (end && end < start ? 'La fin doit être postérieure ou égale au début.' : undefined);

  function resetForm() {
    setTitle('');
    setType('Meeting');
    setCountry('');
    setLocation('');
    setStart('');
    setEnd('');
    setConfidentiality('HighlyConfidential');
    setFieldError(null);
    setCreatedId(null);
    setState('form');
  }

  return (
    <section aria-labelledby="reg-inv-title" lang="fr">
      <div className="crumb">
        <a href="#/invitations">Invitations &amp; décisions</a> › Enregistrer une invitation
      </div>

      {/* Région live : annonce l'enregistrement en cours aux lecteurs d'écran (R3). */}
      <div role="status" aria-live="polite" aria-busy={submitting} className="visually-hidden">
        {submitting ? 'Enregistrement de l’invitation…' : ''}
      </div>

      <form
        className="formcard"
        noValidate
        onSubmit={(e) => {
          e.preventDefault();
          void submit();
        }}
      >
        <header>
          <div className="flex items-center gap-3.5">
            <span
              className="flex h-10 w-10 flex-none items-center justify-center rounded-[var(--radius-s)] bg-[color:var(--brand)] text-white"
              aria-hidden="true"
            >
              <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
                <path d="M4 4h16v12H8l-4 4zM8 9h8M8 12h5" />
              </svg>
            </span>
            <div>
              <h1
                id="reg-inv-title"
                aria-label={`Enregistrer une invitation (${planningEntityLabels.engagement.en})`}
              >
                Enregistrer une invitation
              </h1>
              <p className="mt-0.5 text-[13px] text-[color:var(--fg2)]">
                Saisissez les détails de l’invitation reçue par le bureau du SG.
              </p>
            </div>
          </div>
        </header>

        <div className="formbody">
          <Field label="Objet" required error={err('Title')} hint="Décrivez brièvement l’objet de l’invitation.">
            {({ controlId, describedBy }) => {
              titleControlId.current = controlId;
              return (
              <Input
                id={controlId}
                value={title}
                disabled={submitting}
                onChange={(e) => setTitle(e.target.value)}
                aria-describedby={describedBy}
                aria-required="true"
                aria-label="Objet de l’invitation (canonical: Title)"
                placeholder="Ex : Sommet de la Coopération Digitale 2023"
              />
              );
            }}
          </Field>

          <Field label="Type de mission" required>
            {({ controlId }) => (
              <Select
                id={controlId}
                value={type}
                disabled={submitting}
                onChange={(e) => setType(e.target.value as EngagementTypeCode)}
                aria-required="true"
                aria-label="Type de mission (canonical: Engagement type)"
              >
                {engagementTypeOptions.map((o) => (
                  <option key={o.code} value={o.code}>
                    {o.fr}
                  </option>
                ))}
              </Select>
            )}
          </Field>

          <div className="fieldrow">
            <Field label="Pays" required error={err('Country')}>
              {({ controlId, describedBy }) => (
                <Input
                  id={controlId}
                  value={country}
                  disabled={submitting}
                  onChange={(e) => setCountry(e.target.value)}
                  aria-describedby={describedBy}
                  aria-required="true"
                  aria-label="Pays (canonical: Country)"
                />
              )}
            </Field>
            <Field label="Lieu" required error={err('Location')}>
              {({ controlId, describedBy }) => (
                <Input
                  id={controlId}
                  value={location}
                  disabled={submitting}
                  onChange={(e) => setLocation(e.target.value)}
                  aria-describedby={describedBy}
                  aria-required="true"
                  aria-label="Lieu (canonical: Location)"
                />
              )}
            </Field>
          </div>

          <div className="fieldrow">
            <Field label="Début" required>
              {({ controlId }) => (
                <Input
                  id={controlId}
                  type="date"
                  value={start}
                  disabled={submitting}
                  onChange={(e) => setStart(e.target.value)}
                  aria-required="true"
                  aria-label="Date de début (canonical: Start date)"
                />
              )}
            </Field>
            <Field
              label="Fin"
              required
              error={dateErr}
              hint="La date de fin doit être postérieure ou égale à la date de début (R-ENG-01)."
            >
              {({ controlId, describedBy }) => (
                <Input
                  id={controlId}
                  type="date"
                  value={end}
                  min={start || undefined}
                  disabled={submitting}
                  onChange={(e) => setEnd(e.target.value)}
                  aria-describedby={describedBy}
                  aria-required="true"
                  aria-label="Date de fin (canonical: End date)"
                />
              )}
            </Field>
          </div>

          <Field
            label="Niveau de confidentialité"
            hint="Le niveau le plus restrictif est pré-sélectionné par sécurité ; abaissez-le seulement si l’invitation peut l’être."
          >
            {({ controlId, describedBy }) => (
              <Select
                id={controlId}
                value={confidentiality}
                disabled={submitting}
                onChange={(e) => setConfidentiality(e.target.value as ConfidentialityCode)}
                aria-describedby={describedBy}
                aria-label="Niveau de confidentialité (canonical: Confidentiality level)"
              >
                {confidentialityOptions.map((o) => (
                  <option key={o.code} value={o.code}>
                    {o.fr}
                  </option>
                ))}
              </Select>
            )}
          </Field>

          {/* #13b — Avertissement de confidentialité (garde-fou d'information UNIQUEMENT ; ne modifie NI le
              cloisonnement NI les droits — la décision d'accès reste serveur). Tonalité warning, tokens partagés.
              role="status" + aria-live pour l'annonce dynamique quand l'utilisateur bascule le niveau (R3). Doublé
              par une icône + un libellé (jamais couleur seule). */}
          {confidentialWarning ? (
            <div
              role="status"
              aria-live="polite"
              className="flex items-start gap-3 rounded-[var(--radius-m)] p-3 text-[13px] leading-normal text-[color:var(--warning)]"
              style={{ background: 'var(--warning-bg)', border: '1px solid var(--warning)' }}
            >
              <svg
                width="18"
                height="18"
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                strokeWidth={2}
                className="mt-px flex-none"
                aria-hidden="true"
              >
                <path d="M12 3 2 20h20L12 3zM12 10v4M12 17h.01" />
              </svg>
              <span>
                <strong className="font-semibold">Engagement confidentiel :</strong> une fois enregistré, cet
                engagement <strong className="font-semibold">n’apparaîtra pas dans votre liste</strong> — seuls les
                profils habilités le verront (cloisonnement institutionnel).
              </span>
            </div>
          ) : null}

          {/* Bandeau info audit (BC-10) — tonalité info, tokens partagés (aucun hex en dur). */}
          <div
            role="note"
            className="flex items-start gap-3 rounded-[var(--radius-m)] p-3 text-[13px] leading-normal text-[color:var(--info)]"
            style={{ background: 'var(--info-bg)', border: '1px solid var(--brand-line-2)' }}
          >
            <svg
              width="18"
              height="18"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth={2}
              className="mt-px flex-none"
              aria-hidden="true"
            >
              <circle cx="12" cy="12" r="9" />
              <path d="M12 8h.01M11 12h1v4h1" />
            </svg>
            <span>
              L’enregistrement crée automatiquement une entrée immuable au journal d’audit institutionnel (BC-10).
            </span>
          </div>

          {/* Erreur d'envoi récupérable — la saisie est CONSERVÉE (anti-perte). */}
          {state === 'error' ? (
            <div role="alert">
              <ErrorState
                title="L’enregistrement a échoué"
                description="Vos informations sont conservées. Vous pouvez réessayer."
                action={{ label: 'Réessayer', onClick: () => void submit() }}
              />
            </div>
          ) : null}

          {state === 'unavailable' ? (
            <div role="alert">
              <ErrorState
                title="Service momentanément indisponible"
                description="Votre saisie est conservée ; réessayez dans un instant."
                action={{ label: 'Réessayer', onClick: () => void submit() }}
              />
            </div>
          ) : null}

          {state === 'forbidden' ? (
            <div role="alert">
              <ErrorState
                title="Enregistrement refusé"
                description="Vous n’êtes pas autorisé à enregistrer cette invitation. Aucune donnée n’a été enregistrée."
                action={{ label: 'Retour aux invitations', onClick: () => onExit?.() }}
              />
            </div>
          ) : null}

          {fieldError?.field === '(global)' ? (
            <p role="alert" className="m-0 text-[color:var(--danger)]">
              {fieldError.message}
            </p>
          ) : null}
        </div>

        <div className="formfoot">
          {onExit ? (
            <button type="button" className="btn ghost" disabled={submitting} onClick={onExit}>
              Annuler
            </button>
          ) : null}
          <button type="submit" className="btn primary" disabled={submitting || !canSubmit}>
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
              <path d="M20 6 9 17l-5-5" />
            </svg>
            {submitting ? 'Enregistrement…' : 'Enregistrer l’invitation'}
          </button>
        </div>
      </form>
    </section>
  );
}
