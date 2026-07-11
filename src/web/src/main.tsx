import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
// COUCHE UI — désormais bâtie dans le paquet front (Tailwind + DaisyUI, ADR-024). Plus AUCUN import
// CSS cross-repo (../../../livrables/...). Ordre imposé : tokens (variables :root, copie locale de la
// source de vérité livrables/02-ui/ui-kit/tokens.css) PUIS l'entrée Tailwind (base/components/utilities
// + fondation eDataDoc). Le thème DaisyUI « edatadoc » est activé via data-theme sur <html>.
import './theme/tokens.css';
import './index.css';
import App from './App';

const container = document.getElementById('root');
if (!container) throw new Error('Élément racine #root introuvable');

createRoot(container).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
