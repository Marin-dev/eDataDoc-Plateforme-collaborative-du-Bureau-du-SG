import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';

// Connexion SIMULÉE par profil (US-001) — pas d'IdP réel au MVP (G0 q3).
// GARDE-FOU mode simulé (US-093) : l'app affiche en permanence une bannière « MODE SIMULÉ »
// pour qu'aucun utilisateur ne confonde ce contexte de démonstration avec une authentification réelle.
//
// IMPORTANT (sécurité) : ce sélecteur est une commodité d'UI. L'identité et TOUTES les décisions
// d'autorisation restent CÔTÉ SERVEUR (session/cookie httpOnly). Les clients API n'envoient jamais
// d'identité ni de portée. Pour la démo locale, le profil choisi est aussi exposé au back éventuel
// via un cookie NON httpOnly `x-sim-profile` (le back peut l'ignorer sans casser l'affichage).

export type PersonaCode = 'P01' | 'P02' | 'P03' | 'P04' | 'P05' | 'P06' | 'P07';

export interface Persona {
  code: PersonaCode;
  /** Libellé FR affiché. */
  label: string;
  /** Rôle canonique (EN) — aligné sur le domaine. */
  role: string;
  short: string;
}

export const PERSONAS: Persona[] = [
  { code: 'P03', label: 'Advisor / DSG', role: 'Orchestrator (DataDoc pivot)', short: 'DSG' },
  { code: 'P05', label: 'Support Staff / Coordinateur', role: 'Office Coordinator', short: 'Support' },
  { code: 'P04', label: 'Contributeur Department', role: 'Department Contributor', short: 'Dept.' },
  { code: 'P02', label: 'Management SG', role: 'SG Management (sign-off)', short: 'SGM' },
  { code: 'P06', label: 'Staff Mission / Protocol / RH / Finance', role: 'Specialised Logistics', short: 'Logistique' },
  { code: 'P01', label: 'Secrétaire Général', role: 'Secretary General (mobile)', short: 'SG' },
  { code: 'P07', label: 'Administrateur eDataDoc', role: 'Platform Administrator', short: 'Admin' },
];

const STORAGE_KEY = 'edatadoc.simProfile';

interface ProfileContextValue {
  persona: Persona;
  setPersona: (code: PersonaCode) => void;
}

const ProfileContext = createContext<ProfileContextValue | null>(null);

function readInitial(): Persona {
  const stored = typeof window !== 'undefined' ? window.localStorage.getItem(STORAGE_KEY) : null;
  return PERSONAS.find((p) => p.code === stored) ?? PERSONAS[0];
}

/** Rôles « DataDoc » (pilote BC-03) : créer/piloter/renvoyer/annuler/suivre — P03 DSG, P05 Support. */
export function isDataDocRole(code: PersonaCode): boolean {
  return code === 'P03' || code === 'P05';
}

/** Rôle contributeur Department (P04) : compléter/soumettre/déclarer « no inputs ». */
export function isContributorRole(code: PersonaCode): boolean {
  return code === 'P04';
}

/** Rôle Support/Coordinator (P05) : enregistrer une invitation (US-011). */
export function isSupportRole(code: PersonaCode): boolean {
  return code === 'P05';
}

/** Rôle décideur d'engagement (P02 — SGM) : Approve/Decline (US-012). */
export function isDeciderRole(code: PersonaCode): boolean {
  return code === 'P02';
}

/** Rôle Administrateur eDataDoc (P07) : administration des accès (US-090..093). Le serveur reste l'autorité. */
export function isAdminRole(code: PersonaCode): boolean {
  return code === 'P07';
}

/**
 * Habilitation à LIRE le Journal d'audit (US-004). ADR-022 : au MVP, audit = admin = P07 — le prédicat
 * est dédié (et non couplé en dur à `isAdminRole`) pour rester lisible si un rôle « auditeur » distinct
 * apparaît post-MVP. Ne remplace jamais la garde serveur (US-003/403) : c'est un durcissement de moindre
 * privilège de la couche UI (item de nav masqué, pas grisé — R-ACC-06 / R5).
 */
export function canReadAuditTrail(code: PersonaCode): boolean {
  return isAdminRole(code);
}

export function ProfileProvider({ children }: { children: ReactNode }) {
  const [persona, setPersonaState] = useState<Persona>(readInitial);

  // Propage l'identité simulée au back dès le premier rendu (cookie NON httpOnly lu par le host en
  // NonProduction — HostRequestsProfileResolver). Sans effet côté serveur si le cookie est ignoré.
  useEffect(() => {
    document.cookie = `x-sim-profile=${persona.code}; path=/; SameSite=Lax`;
  }, [persona.code]);

  const value = useMemo<ProfileContextValue>(
    () => ({
      persona,
      setPersona: (code: PersonaCode) => {
        const next = PERSONAS.find((p) => p.code === code);
        if (!next) return;
        setPersonaState(next);
        window.localStorage.setItem(STORAGE_KEY, code);
        // Cookie dev NON httpOnly : le back local peut le lire pour simuler l'identité. Ignoré = sans effet.
        document.cookie = `x-sim-profile=${code}; path=/; SameSite=Lax`;
      },
    }),
    [persona],
  );

  return <ProfileContext.Provider value={value}>{children}</ProfileContext.Provider>;
}

export function useProfile(): ProfileContextValue {
  const ctx = useContext(ProfileContext);
  if (!ctx) throw new Error('useProfile doit être utilisé dans un ProfileProvider');
  return ctx;
}
