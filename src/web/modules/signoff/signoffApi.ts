// BC-05 — Client du Sign-off (US-050/051/052). La session (cookie httpOnly) porte l'identité
// serveur ; aucune identité ni horodatage n'est envoyé par le client (AB-09). La garde d'accès et
// les invariants (R-SGN-01..04) sont appliqués côté serveur — l'UI ne fait que refléter l'état et
// conditionner l'affichage (masquage réel des actions non autorisées, R5).

export type SignOffStateCode = 'Requested' | 'InReview' | 'Approved' | 'ChangesRequested' | 'Rejected';
export type VerdictCode = 'Approve' | 'RequestChanges' | 'Reject';

export interface ApprovalDecisionView {
  approverId: string;
  approverRole: string;
  stepIndex: number;
  verdictCode: VerdictCode;
  targetVersion: string;
  decidedAt: string; // ISO 8601, horodatage serveur (SEC-REQ-17)
  comment?: string | null;
}

export interface SignOffView {
  signOffId: string;
  targetId: string;
  targetKind: string;
  version: string;
  missionId: string;
  stateCode: SignOffStateCode;
  currentStep: number;
  depth: number;
  confidentialityCode: string;
  decisions: ApprovalDecisionView[];
  /** Le serveur indique si le contexte courant est l'approbateur habilité de l'étape courante. */
  canDecideCurrentStep: boolean;
  /**
   * US-054 (R-AUDIT-06) : le serveur indique si le contexte courant (pivot P03 habilité) peut DEMANDER un
   * nouveau Sign-off pour la nouvelle version — seulement après ChangesRequested/Rejected (R-SGN-03).
   */
  canRequestNewSignOff?: boolean;
}

export type SignOffResult =
  | { kind: 'ok'; signOff: SignOffView }
  | { kind: 'forbidden' } // 403 — aucun contenu révélé (non-divulgation)
  | { kind: 'conflict'; message: string } // 409 — version obsolète / motif manquant
  | { kind: 'error'; status?: number };

/**
 * US-055 — item de l'inbox « Mes approbations » (sign-off en attente de MA décision). Le serveur ne
 * renvoie QUE ce que l'approbateur courant a le droit de décider (garde CanDecide, SEC-REQ-05) ; un
 * non-approbateur reçoit une liste vide (jamais un refus révélateur). Aucun contenu documentaire : ces
 * champs servent uniquement à router vers le SignOffPanel de la cible et à afficher « Étape k/n ».
 */
export interface PendingApproval {
  signOffId: string;
  targetId: string;
  version: string;
  missionId: string;
  currentStep: number;
  depth: number;
  confidentialityCode: string;
}

export type PendingApprovalsResult =
  | { kind: 'ok'; items: PendingApproval[] }
  | { kind: 'error'; status?: number };

export interface DecisionInput {
  signOffId: string;
  verdict: VerdictCode;
  comment?: string;
  /** Version affichée côté client — garde anti-conflit (R-SGN-01/03) vérifiée serveur. */
  expectedVersion: string;
}

async function readResult(response: Response): Promise<SignOffResult> {
  if (response.status === 403) return { kind: 'forbidden' };
  if (response.status === 409) {
    const body = (await response.json().catch(() => ({}))) as { message?: string };
    return { kind: 'conflict', message: body.message ?? 'Conflit de version ou motif manquant.' };
  }
  if (!response.ok) return { kind: 'error', status: response.status };
  const signOff = (await response.json()) as SignOffView;
  return { kind: 'ok', signOff };
}

/**
 * US-055 — liste les sign-offs en attente de la décision du profil courant (inbox « Mes approbations »).
 * Le cloisonnement est CÔTÉ SERVEUR : un rôle non-approbateur reçoit `[]` (200), jamais un 403 révélateur.
 * Aucune identité n'est envoyée par le client (résolue serveur depuis la session — AB-09).
 */
export async function listPendingApprovals(signal?: AbortSignal): Promise<PendingApprovalsResult> {
  try {
    const response = await fetch('/api/v1/signoffs/pending', {
      method: 'GET',
      credentials: 'same-origin',
      headers: { Accept: 'application/json' },
      signal,
    });
    if (!response.ok) return { kind: 'error', status: response.status };
    const items = (await response.json()) as PendingApproval[];
    return { kind: 'ok', items };
  } catch {
    return { kind: 'error' };
  }
}

/** Charge l'état du Sign-off d'une cible (FinalDoc/Package) versionnée. */
export async function fetchSignOff(signOffId: string, signal?: AbortSignal): Promise<SignOffResult> {
  try {
    const response = await fetch(`/api/v1/signoffs/${encodeURIComponent(signOffId)}`, {
      method: 'GET',
      credentials: 'same-origin',
      headers: { Accept: 'application/json' },
      signal,
    });
    return await readResult(response);
  } catch {
    return { kind: 'error' };
  }
}

/**
 * US-054 (R-AUDIT-06) — demande un NOUVEAU Sign-off pour la nouvelle version faisant foi, après un renvoi
 * ou un rejet (R-SGN-03 : aucune approbation reportée). Le serveur (pivot P03 habilité) crée le Sign-off
 * réel sur la version courante. 409 « conflict » = aucune nouvelle version encore soumise (état Vide) ;
 * 403 = non habilité. Aucune identité/horodatage n'est envoyé par le client (AB-09).
 */
export async function requestNewSignOff(signOffId: string, signal?: AbortSignal): Promise<SignOffResult> {
  try {
    const response = await fetch(`/api/v1/signoffs/${encodeURIComponent(signOffId)}/new-version`, {
      method: 'POST',
      credentials: 'same-origin',
      headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
      signal,
    });
    return await readResult(response);
  } catch {
    return { kind: 'error' };
  }
}

/** US-051 — soumet une décision (approve/requestChanges/reject). Motif obligatoire côté serveur pour renvoi/rejet. */
export async function submitDecision(input: DecisionInput, signal?: AbortSignal): Promise<SignOffResult> {
  try {
    const response = await fetch(`/api/v1/signoffs/${encodeURIComponent(input.signOffId)}/decisions`, {
      method: 'POST',
      credentials: 'same-origin',
      headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
      body: JSON.stringify({
        verdict: input.verdict,
        comment: input.comment,
        expectedVersion: input.expectedVersion,
      }),
      signal,
    });
    return await readResult(response);
  } catch {
    return { kind: 'error' };
  }
}
