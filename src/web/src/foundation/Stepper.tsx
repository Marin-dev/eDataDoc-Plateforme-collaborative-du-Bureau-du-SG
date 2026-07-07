// Stepper / Timeline — mapping 1:1 avec `.tl .step(.done/.current)` de ui-kit.css.
// R3 : le statut n'est JAMAIS porté par la seule couleur — l'étape courante est annoncée
// (`aria-current="step"`) et l'état est doublé d'un texte accessible (« terminé / en cours / à venir »).
export type StepState = 'done' | 'current' | 'todo';

export interface Step {
  label: string;
  state: StepState;
}

export interface StepperProps {
  steps: Step[];
  /** Libellé accessible de la liste ordonnée d'étapes. */
  label: string;
}

const STATE_TEXT: Record<StepState, string> = {
  done: 'terminé',
  current: 'en cours',
  todo: 'à venir',
};

export function Stepper({ steps, label }: StepperProps) {
  return (
    <ol className="tl" aria-label={label} style={{ listStyle: 'none', margin: '6px 0 0', padding: 0 }}>
      {steps.map((s, i) => (
        <li
          key={`${i}-${s.label}`}
          className={`step${s.state === 'done' ? ' done' : ''}${s.state === 'current' ? ' current' : ''}`}
          aria-current={s.state === 'current' ? 'step' : undefined}
        >
          <span className="dot" aria-hidden="true" />
          <span className="lb">{s.label}</span>
          <span className="visually-hidden"> — {STATE_TEXT[s.state]}</span>
        </li>
      ))}
    </ol>
  );
}
