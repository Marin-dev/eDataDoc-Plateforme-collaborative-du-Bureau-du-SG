import {
  useId,
  useState,
  type ChangeEvent,
  type InputHTMLAttributes,
  type ReactNode,
  type SelectHTMLAttributes,
  type TextareaHTMLAttributes,
} from 'react';

// Primitives de formulaire — mapping 1:1 avec ui-kit.css (`.field .input .textarea .select .switch
// .chips .chip .dropzone`). R3 : label VISIBLE (jamais placeholder seul) ; erreurs liées via
// aria-describedby ; requis marqué (`.req`) ET `aria-required`.

// ---- Field (enveloppe label + hint + erreur) --------------------------------
export interface FieldProps {
  label: ReactNode;
  required?: boolean;
  hint?: ReactNode;
  /** Message d'erreur — bascule le champ en état invalide et le lie au contrôle. */
  error?: ReactNode;
  /** Reçoit l'id du contrôle + l'id de description à câbler (aria-describedby / id). */
  children: (ids: { controlId: string; describedBy?: string }) => ReactNode;
}

export function Field({ label, required, hint, error, children }: FieldProps) {
  const controlId = useId();
  const hintId = useId();
  const errId = useId();
  const describedBy = [hint ? hintId : null, error ? errId : null].filter(Boolean).join(' ') || undefined;
  return (
    <div className={error ? 'field invalid' : 'field'}>
      <label htmlFor={controlId}>
        {label}
        {required ? <span className="req" aria-hidden="true"> *</span> : null}
      </label>
      {children({ controlId, describedBy })}
      {hint ? <span className="hint" id={hintId}>{hint}</span> : null}
      {error ? (
        <span className="err" id={errId} role="alert">
          <span aria-hidden="true">⚠ </span>
          {error}
        </span>
      ) : null}
    </div>
  );
}

// ---- Contrôles --------------------------------------------------------------
export function Input(props: InputHTMLAttributes<HTMLInputElement>) {
  return <input {...props} className={`input ${props.className ?? ''}`.trim()} />;
}

export function Textarea(props: TextareaHTMLAttributes<HTMLTextAreaElement>) {
  return <textarea {...props} className={`textarea ${props.className ?? ''}`.trim()} />;
}

export function Select(props: SelectHTMLAttributes<HTMLSelectElement>) {
  return <select {...props} className={`select ${props.className ?? ''}`.trim()} />;
}

// ---- Switch (toggle) --------------------------------------------------------
export interface SwitchProps {
  checked: boolean;
  onChange: (checked: boolean) => void;
  label: ReactNode;
  disabled?: boolean;
}

export function Switch({ checked, onChange, label, disabled }: SwitchProps) {
  return (
    <label className="switch">
      <input
        type="checkbox"
        role="switch"
        checked={checked}
        disabled={disabled}
        onChange={(e: ChangeEvent<HTMLInputElement>) => onChange(e.target.checked)}
      />
      <span className="track" aria-hidden="true" />
      <span>{label}</span>
    </label>
  );
}

// ---- Chips (multi-select supprimable au clavier) ----------------------------
export interface ChipItem {
  id: string;
  label: string;
}

export interface ChipsProps {
  items: ChipItem[];
  onRemove?: (id: string) => void;
  /** Libellé accessible du groupe de chips. */
  label?: string;
}

export function Chips({ items, onRemove, label = 'Sélection' }: ChipsProps) {
  return (
    <ul className="chips" aria-label={label} style={{ listStyle: 'none', margin: 0, padding: 0 }}>
      {items.map((it) => (
        <li key={it.id} className="chip">
          {it.label}
          {onRemove ? (
            <button type="button" onClick={() => onRemove(it.id)} aria-label={`Retirer ${it.label}`}>
              ×
            </button>
          ) : null}
        </li>
      ))}
    </ul>
  );
}

// ---- Dropzone (upload) ------------------------------------------------------
// O5 (P04/P05) : GLISSER-DÉPOSER natif + repli CLIC conservé. La zone gère elle-même l'état de survol
// (`.dropzone.drag`) et est opérable au CLAVIER (Enter/Espace ouvre le sélecteur de fichiers). A11y (R3) :
// `role="button"` + `tabIndex=0` + `aria-label`, focus visible hérité de `.dropzone`. `prefers-reduced-motion`
// est honoré par la CSS de la couche partagée. Aucune décision d'accès/validation ici (le back scanne).
export interface DropzoneProps {
  onFiles: (files: FileList) => void;
  label: ReactNode;
  accept?: string;
  multiple?: boolean;
  /** Surcharge EXTERNE de l'état de survol (optionnelle) ; sinon l'état est géré en interne. */
  dragging?: boolean;
  disabled?: boolean;
  /** Libellé accessible de la zone (défaut : « Zone de dépôt de fichiers »). */
  ariaLabel?: string;
  /** Id de description à câbler (aria-describedby) — hint/erreur du Field parent. */
  describedBy?: string;
}

export function Dropzone({ onFiles, label, accept, multiple, dragging, disabled, ariaLabel, describedBy }: DropzoneProps) {
  const inputId = useId();
  const [internalDrag, setInternalDrag] = useState(false);
  // L'état de survol effectif : surcharge externe si fournie, sinon état interne (glisser natif).
  const isDragging = dragging ?? internalDrag;

  const openPicker = () => {
    if (disabled) return;
    document.getElementById(inputId)?.click();
  };

  return (
    <div
      className={isDragging ? 'dropzone drag' : 'dropzone'}
      role="button"
      tabIndex={disabled ? -1 : 0}
      aria-label={ariaLabel ?? 'Zone de dépôt de fichiers — déposez des fichiers ou activez pour parcourir'}
      aria-describedby={describedBy}
      aria-disabled={disabled || undefined}
      onDragOver={(e) => { if (disabled) return; e.preventDefault(); setInternalDrag(true); }}
      onDragLeave={() => setInternalDrag(false)}
      onDrop={(e) => {
        if (disabled) return;
        e.preventDefault();
        setInternalDrag(false);
        if (e.dataTransfer.files && e.dataTransfer.files.length > 0) onFiles(e.dataTransfer.files);
      }}
      onKeyDown={(e) => {
        if (e.key === 'Enter' || e.key === ' ') {
          e.preventDefault();
          openPicker();
        }
      }}
    >
      <label htmlFor={inputId}>{label}</label>
      <input
        id={inputId}
        type="file"
        accept={accept}
        multiple={multiple}
        disabled={disabled}
        style={{ display: 'block', margin: '10px auto 0' }}
        onChange={(e) => {
          if (e.target.files && e.target.files.length > 0) onFiles(e.target.files);
          // Réinitialise pour permettre de re-sélectionner le même fichier (repli clic conservé).
          e.target.value = '';
        }}
      />
    </div>
  );
}
