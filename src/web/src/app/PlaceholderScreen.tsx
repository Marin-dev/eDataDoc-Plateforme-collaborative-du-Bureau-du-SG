import { EmptyState } from '../foundation';
import { navigate } from './router';

// Écran d'attente / « introuvable » — reconstruit sur la FONDATION partagée (ADR-024) : plus AUCUN
// @fluentui/react-components. Il assemble `.pagehead` + le composant `EmptyState` (index.css `.empty`),
// donc il ne recrée aucun composant partagé et n'introduit aucun CSS ad hoc. Conforme R2/R4 : jamais un
// cul-de-sac — un libellé clair + une action de sortie vers un écran existant. Depuis la refonte UI, les
// 22 écrans sont câblés sur des composants réels ; ce fallback ne sert plus qu'à la route « introuvable ».
export interface PlaceholderScreenProps {
  title: string;
  usRefs: string;
  note: string;
  backLabel?: string;
  backPath?: string;
}

export function PlaceholderScreen({ title, usRefs, note, backLabel = 'Retour au tableau de bord', backPath = '/' }: PlaceholderScreenProps) {
  return (
    <section aria-labelledby="placeholder-title" lang="fr">
      <div className="pagehead">
        <h1 id="placeholder-title">{title}</h1>
      </div>
      <div className="card">
        <EmptyState
          title="Écran non disponible"
          description={
            <>
              Le lien demandé ({usRefs}) n’aboutit pas. {note}
            </>
          }
          action={{ label: backLabel, onClick: () => navigate(backPath) }}
        />
      </div>
    </section>
  );
}
