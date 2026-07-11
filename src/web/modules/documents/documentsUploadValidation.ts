// BC-04 — US-042 : pré-validation CLIENT (UX) de l'upload manuel d'un Final Document.
//
// IMPORTANT (sécurité) : ce contrôle est une COMMODITÉ D'UX pour donner un retour immédiat. L'autorité
// reste 100% SERVEUR : type MIME + extension + plafond de taille + antimalware sont revérifiés AVANT tout
// stockage (SEC-REQ-20, AB-07) et peuvent rejeter un fichier que le client aurait laissé passer. Le client
// ne stocke rien et ne décide rien : il n'évite qu'un aller-retour évident (mauvaise extension / trop gros).
//
// Les bornes ci-dessous MIROITENT la politique de conformité du back MVP (ConformanceFinalDocumentScanner :
// extensions .docx/.doc/.pdf, plafond 50 Mo). Elles ne la remplacent pas.

/** Extensions autorisées (miroir serveur, MVP). */
export const ACCEPTED_EXTENSIONS = ['.docx', '.doc', '.pdf'] as const;

/** Attribut `accept` pour l'`<input type="file">` (aligné sur ACCEPTED_EXTENSIONS). */
export const ACCEPT_ATTRIBUTE = ACCEPTED_EXTENSIONS.join(',');

/** Plafond de taille (miroir serveur MVP : 50 Mo). */
export const MAX_SIZE_BYTES = 50 * 1024 * 1024;

/**
 * Libellé humain du plafond de taille (ex. « 50 Mo »), DÉRIVÉ de MAX_SIZE_BYTES — SOURCE UNIQUE.
 * Affiché EN AMONT dans la zone d'upload (US-042 NFR l.26 : « taille max définie ») ET réutilisé dans le
 * message d'erreur de dépassement : aucune valeur magique dupliquée entre l'annonce et la validation.
 */
export const MAX_SIZE_LABEL = `${toMegabytes(MAX_SIZE_BYTES)} Mo`;

export type UploadPreCheck =
  | { ok: true; extension: string }
  | { ok: false; reason: 'type' | 'size' | 'empty'; message: string };

function extensionOf(filename: string): string {
  const dot = filename.lastIndexOf('.');
  return dot >= 0 ? filename.slice(dot).toLowerCase() : '';
}

/** Mo lisibles pour un message sans jargon (ex. « 50 Mo »). */
function toMegabytes(bytes: number): number {
  return Math.round(bytes / (1024 * 1024));
}

/**
 * Pré-valide un fichier choisi avant l'appel serveur. Messages FR clairs et actionnables (US-042),
 * SANS jargon technique interne. Ne bloque jamais un fichier valide ; le serveur reste souverain.
 */
export function precheckUpload(file: { name: string; size: number } | null | undefined): UploadPreCheck {
  if (!file || !file.name.trim()) {
    return { ok: false, reason: 'empty', message: 'Aucun fichier sélectionné.' };
  }

  const extension = extensionOf(file.name);
  if (!(ACCEPTED_EXTENSIONS as readonly string[]).includes(extension)) {
    return {
      ok: false,
      reason: 'type',
      message: `Format non autorisé. Formats acceptés : ${ACCEPTED_EXTENSIONS.join(', ')}.`,
    };
  }

  if (file.size > MAX_SIZE_BYTES) {
    return {
      ok: false,
      reason: 'size',
      message: `Fichier trop volumineux. Taille maximale : ${MAX_SIZE_LABEL}.`,
    };
  }

  return { ok: true, extension };
}

/** Type MIME logique déduit de l'extension (le serveur revérifie le vrai type). */
export function contentTypeForExtension(extension: string): string {
  switch (extension.toLowerCase()) {
    case '.pdf':
      return 'application/pdf';
    case '.docx':
      return 'application/vnd.openxmlformats-officedocument.wordprocessingml.document';
    case '.doc':
      return 'application/msword';
    default:
      return 'application/octet-stream';
  }
}
