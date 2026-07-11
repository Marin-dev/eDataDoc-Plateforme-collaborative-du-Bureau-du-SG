// BC-04 — Mapping des issues serveur (ApiResult) vers un message UX FR clair, SANS jargon interne.
//
// Le front NE décide RIEN : il REND l'issue calculée serveur. `forbidden`/`notfound` sont volontairement
// INDISTINGUABLES (non-divulgation d'existence hors périmètre, R-ACC-02/04) → même message neutre.
// Ce module est pur (aucun React) pour être testé en isolation (preuve L3/contrat exécutée).

import type { ApiResult } from './documentsApi';

export interface DocumentsIssueView {
  /** Intention d'affichage : `error` (récupérable, propose Réessayer) vs `denied` (refus neutre, pas de retry). */
  intent: 'error' | 'denied';
  title: string;
  message: string;
  /** Un « Réessayer » est-il pertinent ? (jamais pour un refus/validation). */
  retryable: boolean;
}

/** Traduit une issue (tout `ApiResult` non-`ok`) en message affichable. Défaut sûr = erreur générique. */
export function documentsIssue(result: Exclude<ApiResult<unknown>, { kind: 'ok' }>): DocumentsIssueView {
  switch (result.kind) {
    case 'forbidden':
    case 'notfound':
      // Neutre : ne révèle jamais l'existence d'une mission/document hors périmètre.
      return {
        intent: 'denied',
        title: 'Accès non autorisé',
        message: "Cette mission n'est pas accessible avec votre profil.",
        retryable: false,
      };
    case 'invalid':
      return {
        intent: 'error',
        title: 'Fichier refusé',
        message:
          result.message ??
          'Fichier refusé : format non autorisé, taille dépassée ou fichier non conforme.',
        retryable: false,
      };
    case 'conflict':
      return {
        intent: 'error',
        title: 'Action impossible en l’état',
        message: result.message ?? 'Une version plus récente ou figée empêche cette action.',
        retryable: false,
      };
    case 'unavailable':
      return {
        intent: 'error',
        title: 'Service indisponible',
        message: 'Le service est momentanément indisponible. Votre sélection est conservée.',
        retryable: true,
      };
    case 'error':
    default:
      return {
        intent: 'error',
        title: 'Une erreur est survenue',
        message: 'Impossible de terminer l’opération. Votre sélection est conservée.',
        retryable: true,
      };
  }
}
