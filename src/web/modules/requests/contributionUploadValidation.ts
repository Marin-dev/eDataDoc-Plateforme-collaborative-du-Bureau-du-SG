// BC-03 — US-032 (R-AUDIT-05) : pré-validation CLIENT (UX) des pièces jointes d'une contribution.
//
// IMPORTANT (sécurité) : ce contrôle est une COMMODITÉ D'UX (retour immédiat, brouillon conservé). L'AUTORITÉ
// reste 100 % SERVEUR : type MIME + extension + taille + antimalware sont revérifiés AVANT stockage par
// IAttachmentScanner (SEC-REQ-20, AB-07) et peuvent rejeter un fichier que le client aurait laissé passer.
// Le client ne stocke rien et ne décide rien : il n'évite qu'un aller-retour évident.
//
// Distinct de documentsUploadValidation.ts (US-042, upload du DOCUMENT FINAL par le pivot P03) : ici il
// s'agit des PIÈCES JOINTES bureautiques d'une contribution Department (P04), d'où des formats différents.

/** Extensions bureautiques acceptées pour une pièce jointe de contribution (miroir serveur, MVP). */
export const ACCEPTED_CONTRIBUTION_EXTENSIONS = ['.pdf', '.docx', '.xlsx', '.pptx'] as const;

/** Attribut `accept` pour l'`<input type="file">`. */
export const CONTRIBUTION_ACCEPT_ATTRIBUTE = ACCEPTED_CONTRIBUTION_EXTENSIONS.join(',');

/** Plafond de taille par pièce jointe (miroir serveur MVP : 25 Mo). */
export const MAX_CONTRIBUTION_SIZE_BYTES = 25 * 1024 * 1024;

export type ContributionUploadPreCheck =
  | { ok: true; extension: string; contentType: string }
  | { ok: false; reason: 'type' | 'size' | 'empty'; message: string };

function extensionOf(filename: string): string {
  const dot = filename.lastIndexOf('.');
  return dot >= 0 ? filename.slice(dot).toLowerCase() : '';
}

function toMegabytes(bytes: number): number {
  return Math.round(bytes / (1024 * 1024));
}

/** Type MIME logique déduit de l'extension (le serveur revérifie le vrai type). */
export function contributionContentType(extension: string): string {
  switch (extension.toLowerCase()) {
    case '.pdf':
      return 'application/pdf';
    case '.docx':
      return 'application/vnd.openxmlformats-officedocument.wordprocessingml.document';
    case '.xlsx':
      return 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet';
    case '.pptx':
      return 'application/vnd.openxmlformats-officedocument.presentationml.presentation';
    default:
      return 'application/octet-stream';
  }
}

/**
 * Pré-valide un fichier choisi avant l'appel serveur. Messages FR clairs et actionnables (US-032), sans
 * jargon technique. Ne bloque jamais un fichier valide ; le serveur reste souverain. Le brouillon de saisie
 * du contributeur n'est jamais perdu quand un fichier est refusé.
 */
export function precheckContributionUpload(
  file: { name: string; size: number } | null | undefined,
): ContributionUploadPreCheck {
  if (!file || !file.name.trim()) {
    return { ok: false, reason: 'empty', message: 'Aucun fichier sélectionné.' };
  }

  const extension = extensionOf(file.name);
  if (!(ACCEPTED_CONTRIBUTION_EXTENSIONS as readonly string[]).includes(extension)) {
    return {
      ok: false,
      reason: 'type',
      message: `Format non autorisé. Formats acceptés : ${ACCEPTED_CONTRIBUTION_EXTENSIONS.join(', ')}.`,
    };
  }

  if (file.size > MAX_CONTRIBUTION_SIZE_BYTES) {
    return {
      ok: false,
      reason: 'size',
      message: `Fichier trop volumineux. Taille maximale : ${toMegabytes(MAX_CONTRIBUTION_SIZE_BYTES)} Mo.`,
    };
  }

  return { ok: true, extension, contentType: contributionContentType(extension) };
}
