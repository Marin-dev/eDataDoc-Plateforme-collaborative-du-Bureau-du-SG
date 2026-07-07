// F6 · Écran Administration des accès (US-090 profils & rôles, US-091 cloisonnement & confidentialité,
// US-092 profondeur de sign-off, US-093 garde-fou mode simulé).
// Réf. spec UI : livrables/02-ui/ecrans/administration-acces.md ; cible visuelle :
// livrables/02-ui/prototypes/administration-acces.html.
//
// REFONTE UI (ADR-024) : reskin en Tailwind + fondation eDataDoc — PLUS de @fluentui/react-components.
// L'écran assemble la FONDATION reskinnée (Skeleton, EmptyState, ErrorState, PermissionDeniedState,
// StatusBadge, Tabs (ARIA), DataTable, Field/Input/Select/Switch/Chips) + les classes globales d'index.css
// (`.card .btn .crumb .pagehead-row .sectionhead .actions .field .empty .errorstate .denied` …) + des
// utilitaires Tailwind à tokens là où la maquette diverge. AUCUN CSS ad hoc, aucun composant fondation recréé.
//
// Écran RÉSERVÉ P07 (R-ACC-06) : l'item de nav n'est pas rendu ailleurs (AppShell) ET, en défense en
// profondeur, cet écran affiche « Permission refusée » NEUTRE pour tout non-admin — aucune donnée
// d'administration n'est chargée ni divulguée. La garde reste CÔTÉ SERVEUR : les API renvoient 403 neutre
// à un non-P07 ; le front ne prend AUCUNE décision d'autorisation.
//
// Quatre onglets (patron ARIA tablist fondation, navigation flèches ←/→ Home/End) :
//   1. Profils & rôles (US-090) — matrice Rôle × Périmètre consultable + création en moindre privilège.
//   2. Cloisonnement & confidentialité (US-091) — ACL applicative (source de vérité) + habilitation C3.
//   3. Profondeur de sign-off (US-092) — profondeur effective par type de document (défaut mono-étape, min 1).
//   4. Garde-fou mode simulé (US-093) — statut fail-closed du mode simulé + environnement résolu.
//
// Couverture d'états (R2) : Chargement (skeleton) / Vide (guidant) / Succès (accusés live-region) /
// Erreur (reprise) / Permission refusée. A11y (R3) : libellés FR + canonique EN (R4, title/aria-label),
// focus visible, régions live role="status", badges JAMAIS couleur seule (icône + libellé).

import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import {
  ErrorState,
  Field,
  Input,
  PermissionDeniedState,
  Select,
  Skeleton,
  StatusBadge,
  Switch,
  Tabs,
  type TabItem,
} from '../../src/foundation';
import type {
  AccessProfileView,
  AccessReferenceView,
  AdminApi,
  ConfidentialityEntitlementView,
  SignOffDepthView,
  SimulatedModeStatusView,
} from './adminApi';
import {
  adminEntityLabels,
  confidentialityLabel,
  roleLabel,
  shortRoleLabel,
  signOffPresetLabels,
  signOffScopeOptions,
  type SignOffPresetCode,
} from './adminLabels';

export type AdminTabKey = 'profiles' | 'confidentiality' | 'signoff' | 'guardrail';

/** Données chargées par le container et passées au corps pur (testable en SSR). */
export interface AdminBundle {
  profiles: AccessProfileView[];
  reference: AccessReferenceView;
  entitlements: ConfidentialityEntitlementView[];
  guardrail: SimulatedModeStatusView | null;
  depths: SignOffDepthView[];
}

type Phase = 'loading' | 'ready' | 'forbidden' | 'error';

export interface AdministrationWorkspaceProps {
  api: AdminApi;
  /** Rôle P07 dérivé du profil (R5) : commodité d'affichage ; le serveur reste l'autorité. */
  isAdmin: boolean;
  onExit?: () => void;
  /** Navigation SPA vers l'écran autonome « Journal d'audit » (/audit, US-004 — source de vérité unique). */
  onOpenAudit?: () => void;
}

const IconAudit = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
    <path d="M4 6h16M4 12h16M4 18h10" />
  </svg>
);

export function AdministrationWorkspace({ api, isAdmin, onExit, onOpenAudit }: AdministrationWorkspaceProps) {
  const [phase, setPhase] = useState<Phase>('loading');
  const [bundle, setBundle] = useState<AdminBundle | null>(null);
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setPhase('loading');

    const [profilesRes, referenceRes, entitlementsRes, guardrailRes, ...depthRes] = await Promise.all([
      api.listProfiles(controller.signal),
      api.getReference(controller.signal),
      api.listConfidentiality(controller.signal),
      api.getSimulatedModeStatus(controller.signal),
      ...signOffScopeOptions.map((s) => api.getSignOffDepth(s.key, controller.signal)),
    ]);
    if (controller.signal.aborted) return;

    // La liste des profils porte la garde d'admin : un 403 = permission refusée sur tout l'écran (non-divulgation).
    if (profilesRes.kind === 'forbidden' || referenceRes.kind === 'forbidden') {
      setPhase('forbidden');
      return;
    }
    if (profilesRes.kind !== 'ok' || referenceRes.kind !== 'ok') {
      setPhase('error');
      return;
    }

    setBundle({
      profiles: profilesRes.value,
      reference: referenceRes.value,
      entitlements: entitlementsRes.kind === 'ok' ? entitlementsRes.value : [],
      guardrail: guardrailRes.kind === 'ok' ? guardrailRes.value : null,
      depths: depthRes.filter((r) => r.kind === 'ok').map((r) => (r as { value: SignOffDepthView }).value),
    });
    setPhase('ready');
  }, [api]);

  useEffect(() => {
    if (!isAdmin) return;
    void load();
    return () => abortRef.current?.abort();
  }, [isAdmin, load]);

  return (
    <section aria-labelledby="admin-title" lang="fr">
      <div className="crumb">
        <a href="#/accueil">Gouvernance</a> › {adminEntityLabels.administration.fr}
      </div>

      <div className="pagehead-row">
        <div>
          <h1 id="admin-title" className="m-0 text-[26px] font-semibold text-brand">
            {adminEntityLabels.administration.fr}{' '}
            <span className="text-[15px] font-normal text-ink-soft" title={adminEntityLabels.administration.en}>
              · {adminEntityLabels.administration.en}
            </span>
          </h1>
          <p className="sub mt-1 max-w-[68ch]">
            Poste d’administration <b>réservé à l’Administrateur eDataDoc (P07)</b> et <b>entièrement audité</b> —
            chaque action émet une entrée du Journal d’audit, consulté sur un écran dédié.
          </p>
        </div>

        {/* Affordance transverse (ADR-021 / T-011) : le Journal d'audit est un ÉCRAN AUTONOME (/audit, US-004),
            pas une vue embarquée. Rendu comme une VRAIE ancre href="/audit" (SSR) ; onClick = navigation SPA si
            fournie (preventDefault + onOpenAudit). Présent dans le header quel que soit l'état. */}
        <div className="actions">
          <a
            className="btn"
            href="/audit"
            aria-label="Consulter le Journal d’audit (Audit Trail) — écran dédié"
            onClick={(event) => {
              if (onOpenAudit) {
                event.preventDefault();
                onOpenAudit();
              }
            }}
          >
            {IconAudit}Consulter le Journal d’audit ▸
          </a>
        </div>
      </div>

      {/* Permission refusée (R-ACC-06) : aucune donnée d'administration chargée ni exposée hors P07. */}
      {!isAdmin && <PermissionDeniedPanel onExit={onExit} />}

      {isAdmin && phase === 'loading' && (
        <div className="pt-4" aria-label="Chargement de l’administration des accès">
          <Skeleton lines={1} variant="row" label="Chargement de l’administration des accès" />
          <div className="card mt-4">
            <Skeleton lines={4} />
          </div>
        </div>
      )}

      {isAdmin && phase === 'forbidden' && <PermissionDeniedPanel onExit={onExit} />}

      {isAdmin && phase === 'error' && (
        <div className="pt-4">
          <ErrorState
            title="Impossible de charger l’administration"
            description="Une erreur est survenue. Vous pouvez réessayer."
            action={{ label: 'Réessayer', onClick: () => void load() }}
          />
        </div>
      )}

      {isAdmin && phase === 'ready' && bundle && <AdminBody api={api} bundle={bundle} onExit={onExit} />}
    </section>
  );
}

/** Permission refusée NEUTRE (R-ACC-06) : sortie proposée, aucune donnée d'administration exposée. */
function PermissionDeniedPanel({ onExit }: { onExit?: () => void }) {
  return (
    <div className="pt-4">
      <PermissionDeniedState
        title="Accès réservé à l’administration"
        description="Votre profil n’a pas accès à l’administration des accès (réservée à l’Administrateur eDataDoc, P07). Aucune information supplémentaire n’est exposée."
        action={{ label: 'Revenir à l’accueil', onClick: () => onExit?.() }}
      />
    </div>
  );
}

export interface AdminBodyProps {
  api: AdminApi;
  bundle: AdminBundle;
  onExit?: () => void;
  /** Onglet initial — utile aux preuves L3/SSR. */
  initialTab?: AdminTabKey;
}

export function AdminBody({ api, bundle, onExit, initialTab = 'profiles' }: AdminBodyProps) {
  const tabs: TabItem[] = [
    {
      id: 'profiles',
      label: 'Profils & rôles',
      en: 'Access & Roles',
      panel: <ProfilesTab api={api} initialProfiles={bundle.profiles} reference={bundle.reference} />,
    },
    {
      id: 'confidentiality',
      label: 'Cloisonnement & confidentialité',
      en: 'Confidentiality',
      panel: (
        <ConfidentialityTab api={api} initialEntitlements={bundle.entitlements} reference={bundle.reference} />
      ),
    },
    {
      id: 'signoff',
      label: 'Profondeur de sign-off',
      en: 'Sign-off depth',
      panel: <SignOffDepthTab api={api} initialDepths={bundle.depths} />,
    },
    {
      id: 'guardrail',
      label: 'Garde-fou mode simulé',
      en: 'Simulated mode',
      panel: <GuardrailTab api={api} initialStatus={bundle.guardrail} />,
    },
  ];

  return (
    <>
      <Tabs label="Sections de l’administration" tabs={tabs} defaultTabId={initialTab} />
      {onExit && (
        <div className="pt-2">
          <button type="button" className="btn ghost" onClick={onExit}>
            ← Revenir à l’accueil
          </button>
        </div>
      )}
    </>
  );
}

// ================================================================================================
//  ONGLET 1 — Profils & rôles (US-090)
// ================================================================================================
export function ProfilesTab({
  api,
  initialProfiles,
  reference,
}: {
  api: AdminApi;
  initialProfiles: AccessProfileView[];
  reference: AccessReferenceView;
}) {
  const [profiles, setProfiles] = useState<AccessProfileView[]>(initialProfiles);
  const [profileId, setProfileId] = useState('');
  const [role, setRole] = useState(reference.roles[0] ?? '');
  const [allDepartments, setAllDepartments] = useState(false);
  const [departments, setDepartments] = useState<string[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const toggleDept = (code: string, checked: boolean) =>
    setDepartments((prev) => (checked ? [...new Set([...prev, code])] : prev.filter((c) => c !== code)));

  const submit = async () => {
    setError(null);
    setNotice(null);
    if (profileId.trim().length === 0) {
      setError('Saisissez un identifiant de profil.');
      return;
    }
    setBusy(true);
    const result = await api.upsertProfile({
      profileId: profileId.trim(),
      role,
      allDepartments,
      departments: allDepartments ? [] : departments,
    });
    setBusy(false);
    switch (result.kind) {
      case 'ok': {
        setNotice(result.value.message);
        // Reflète localement le profil enregistré (création ou mise à jour) sans recharger.
        const saved: AccessProfileView = { profileId: profileId.trim(), role, allDepartments, departments: allDepartments ? [] : departments };
        setProfiles((prev) => [saved, ...prev.filter((p) => p.profileId !== saved.profileId)].sort((a, b) => a.profileId.localeCompare(b.profileId)));
        setProfileId('');
        setDepartments([]);
        setAllDepartments(false);
        break;
      }
      case 'invalid':
        setError(result.message ?? 'Enregistrement rejeté : modèle incohérent (rôle ou périmètre).');
        break;
      case 'forbidden':
        setError('Action réservée à l’Administrateur eDataDoc (P07).');
        break;
      default:
        setError('L’enregistrement a échoué. Votre saisie est conservée, réessayez.');
    }
  };

  return (
    <section aria-labelledby="profiles-title">
      <div className="sectionhead">
        <h2 id="profiles-title" title={adminEntityLabels.accessProfile.en}>
          Profils &amp; rôles <span className="font-normal text-ink-soft">· moindre privilège</span>
        </h2>
      </div>
      <p className="-mt-2 mb-3 text-[13px] text-ink-soft">
        Modèle lisible Rôle × Périmètre — refus par défaut, aucune portée élargie implicite (R-ACC-06).
      </p>

      {notice && (
        <div role="status" aria-live="polite" className="mb-3">
          <StatusBadge tone="success">✓ {notice}</StatusBadge>
        </div>
      )}

      <ProfileMatrix profiles={profiles} />

      <div className="mt-5 flex flex-col gap-3">
        <h3 className="m-0 text-[15px] font-semibold text-ink">Créer ou mettre à jour un profil</h3>
        <div className="flex flex-wrap gap-3">
          <div className="min-w-[220px] flex-1">
            <Field label="Identifiant de profil" required>
              {({ controlId, describedBy }) => (
                <Input
                  id={controlId}
                  aria-describedby={describedBy}
                  aria-label="Identifiant du profil d’accès (Access Profile ID)"
                  value={profileId}
                  disabled={busy}
                  onChange={(e) => setProfileId(e.target.value)}
                />
              )}
            </Field>
          </div>
          <div className="min-w-[220px] flex-1">
            <Field label={`${adminEntityLabels.role.fr} (Role)`}>
              {({ controlId, describedBy }) => (
                <Select
                  id={controlId}
                  aria-describedby={describedBy}
                  aria-label="Rôle du profil (Role)"
                  value={role}
                  disabled={busy}
                  onChange={(e) => setRole(e.target.value)}
                >
                  {reference.roles.map((r) => (
                    <option key={r} value={r}>
                      {roleLabel(r).fr}
                    </option>
                  ))}
                </Select>
              )}
            </Field>
          </div>
        </div>

        <Field label={`${adminEntityLabels.permissionScope.fr} (Permission Scope)`}>
          {() => (
            <Switch
              checked={allDepartments}
              disabled={busy}
              onChange={(checked) => setAllDepartments(checked)}
              label={
                allDepartments
                  ? 'Toutes les Directions (rôle transverse)'
                  : 'Directions spécifiques (moindre privilège)'
              }
            />
          )}
        </Field>

        {!allDepartments && (
          <fieldset className="rounded-m border border-stroke p-3">
            <legend className="text-[11px] text-ink-soft" title="Departments">
              Directions habilitées (au moins une — R-ACC-06)
            </legend>
            <div className="flex flex-wrap gap-3">
              {reference.departments.map((code) => (
                <Switch
                  key={code}
                  checked={departments.includes(code)}
                  disabled={busy}
                  onChange={(checked) => toggleDept(code, checked)}
                  label={code}
                />
              ))}
            </div>
          </fieldset>
        )}

        {error && (
          <div role="alert" className="errorstate !py-3 !text-left">
            <p className="!mb-0 text-danger">{error}</p>
          </div>
        )}

        <div>
          <button type="button" className="btn primary" disabled={busy} onClick={() => void submit()}>
            Enregistrer le profil
          </button>
        </div>
      </div>
    </section>
  );
}

/** Matrice consultable Rôle × Périmètre (US-090 : « matrice Role x action consultable »). Pure — testable SSR. */
export function ProfileMatrix({ profiles }: { profiles: AccessProfileView[] }) {
  if (profiles.length === 0) {
    return (
      <div className="card">
        <EmptyInline
          title="Aucun profil d’accès défini"
          description="Créez le premier Access Profile ci-dessous pour établir le modèle de moindre privilège."
        />
      </div>
    );
  }
  return (
    <div className="card !p-1.5">
      <table>
        <caption className="visually-hidden">Matrice Profil × Rôle × Périmètre</caption>
        <thead>
          <tr>
            <th scope="col">Access Profile</th>
            <th scope="col">Rôle</th>
            <th scope="col">Périmètre (Permission Scope)</th>
          </tr>
        </thead>
        <tbody>
          {profiles.map((p) => {
            const r = roleLabel(p.role);
            return (
              <tr key={p.profileId}>
                <td>
                  <code>{p.profileId}</code>
                </td>
                <td>
                  <span title={r.en} aria-label={`${r.fr} (${r.en})`}>
                    {r.fr}
                  </span>
                </td>
                <td>
                  {p.allDepartments ? (
                    <StatusBadge tone="info" en="All Departments">Toutes les Directions</StatusBadge>
                  ) : (
                    <span>{p.departments.join(', ') || '—'}</span>
                  )}
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}

// ================================================================================================
//  ONGLET 2 — Cloisonnement & confidentialité (US-091)
// ================================================================================================
export function ConfidentialityTab({
  api,
  initialEntitlements,
  reference,
}: {
  api: AdminApi;
  initialEntitlements: ConfidentialityEntitlementView[];
  reference: AccessReferenceView;
}) {
  const [entitlements, setEntitlements] = useState<ConfidentialityEntitlementView[]>(initialEntitlements);
  const [role, setRole] = useState(reference.roles[0] ?? '');
  const [department, setDepartment] = useState(reference.departments[0] ?? '');
  const [level, setLevel] = useState(reference.levels[reference.levels.length - 1] ?? '');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const submit = async () => {
    setError(null);
    setNotice(null);
    if (!department) {
      setError('Sélectionnez une Direction.');
      return;
    }
    setBusy(true);
    const result = await api.grantConfidentiality({ role, department, level });
    setBusy(false);
    switch (result.kind) {
      case 'ok': {
        setNotice(result.value.message);
        const added: ConfidentialityEntitlementView = { role, department, level };
        setEntitlements((prev) =>
          prev.some((e) => e.role === role && e.department === department && e.level === level) ? prev : [added, ...prev],
        );
        break;
      }
      case 'invalid':
        setError(result.message ?? 'Habilitation rejetée : cohérence de l’ACL (Direction ou niveau).');
        break;
      case 'forbidden':
        setError('Configuration réservée à l’Administrateur eDataDoc (P07).');
        break;
      default:
        setError('L’enregistrement a échoué. Votre saisie est conservée, réessayez.');
    }
  };

  return (
    <section aria-labelledby="confidentiality-title">
      <div className="sectionhead">
        <h2 id="confidentiality-title" title={adminEntityLabels.confidentialityLevel.en}>
          Cloisonnement &amp; confidentialité <span className="font-normal text-ink-soft">· ACL applicative</span>
        </h2>
      </div>
      <p className="-mt-2 mb-3 text-[13px] text-ink-soft">
        L’ACL applicative est la source de vérité unique (SEC-REQ-32). Les objets C3 (RH / Finance / protocole)
        sont restreints dès le MVP (R-ACC-04) — refus par défaut.
      </p>

      {notice && (
        <div role="status" aria-live="polite" className="mb-3">
          <StatusBadge tone="success">✓ {notice}</StatusBadge>
        </div>
      )}

      <ConfidentialityAcl entitlements={entitlements} />

      <div className="mt-5 flex flex-col gap-3">
        <h3 className="m-0 text-[15px] font-semibold text-ink">Habiliter un rôle à un niveau de confidentialité</h3>
        <div className="flex flex-wrap gap-3">
          <div className="min-w-[200px] flex-1">
            <Field label={`${adminEntityLabels.role.fr} (Role)`}>
              {({ controlId, describedBy }) => (
                <Select
                  id={controlId}
                  aria-describedby={describedBy}
                  aria-label="Rôle à habiliter (Role)"
                  value={role}
                  disabled={busy}
                  onChange={(e) => setRole(e.target.value)}
                >
                  {reference.roles.map((r) => (
                    <option key={r} value={r}>
                      {roleLabel(r).fr}
                    </option>
                  ))}
                </Select>
              )}
            </Field>
          </div>
          <div className="min-w-[200px] flex-1">
            <Field label={`${adminEntityLabels.department.fr} (Department)`}>
              {({ controlId, describedBy }) => (
                <Select
                  id={controlId}
                  aria-describedby={describedBy}
                  aria-label="Direction concernée (Department)"
                  value={department}
                  disabled={busy}
                  onChange={(e) => setDepartment(e.target.value)}
                >
                  {reference.departments.map((code) => (
                    <option key={code} value={code}>
                      {code}
                    </option>
                  ))}
                </Select>
              )}
            </Field>
          </div>
          <div className="min-w-[200px] flex-1">
            <Field label={`${adminEntityLabels.confidentialityLevel.fr} (Level)`}>
              {({ controlId, describedBy }) => (
                <Select
                  id={controlId}
                  aria-describedby={describedBy}
                  aria-label="Niveau de confidentialité (Confidentiality Level)"
                  value={level}
                  disabled={busy}
                  onChange={(e) => setLevel(e.target.value)}
                >
                  {reference.levels.map((l) => (
                    <option key={l} value={l}>
                      {confidentialityLabel(l).fr}
                    </option>
                  ))}
                </Select>
              )}
            </Field>
          </div>
        </div>

        {error && (
          <div role="alert" className="errorstate !py-3 !text-left">
            <p className="!mb-0 text-danger">{error}</p>
          </div>
        )}

        <div>
          <button type="button" className="btn primary" disabled={busy} onClick={() => void submit()}>
            Habiliter (ajouter à l’ACL)
          </button>
        </div>
      </div>
    </section>
  );
}

/**
 * US-091 — Matrice 2D **Direction × Niveau de confidentialité** (spec administration-acces.md l.112 :
 * `ConfidentialityLevel × Role`). Remplace la vue à plat par un vrai tableau (patron `ProfileMatrix`) :
 * lignes = Directions habilitées, colonnes = niveaux (C0/C1 · C2 · C3), cellule = rôles habilités à ce
 * couple. Pure, testable SSR. Le niveau n'est JAMAIS signalé par la couleur seule (⚠ + libellé en en-tête).
 */
export function ConfidentialityAcl({ entitlements }: { entitlements: ConfidentialityEntitlementView[] }) {
  if (entitlements.length === 0) {
    return (
      <div className="card">
        <EmptyInline
          title="Aucune habilitation de confidentialité"
          description="Ajoutez une habilitation ci-dessous pour ouvrir un niveau de confidentialité à un rôle et une Direction."
        />
      </div>
    );
  }

  // Colonnes : niveaux dans l'ordre croissant de sensibilité (source unique = mapping design-system).
  const levelOrder = ['PublicInternal', 'Confidential', 'HighlyConfidential'] as const;
  // Lignes : Directions présentes dans l'ACL (ordre stable alphabétique).
  const departments = [...new Set(entitlements.map((e) => e.department))].sort((a, b) => a.localeCompare(b));

  // Index (Direction, niveau) → rôles habilités (dédupliqués, libellés FR).
  const rolesAt = (department: string, level: string) =>
    [...new Set(entitlements.filter((e) => e.department === department && e.level === level).map((e) => e.role))];

  return (
    <div className="card !p-1.5">
      <table>
        <caption className="visually-hidden">
          Matrice Direction × Niveau de confidentialité (ACL applicative) — rôles habilités par cellule
        </caption>
        <thead>
          <tr>
            <th scope="col">
              <span title="Department">Direction</span>
            </th>
            {levelOrder.map((code) => {
              const lvl = confidentialityLabel(code);
              return (
                <th key={code} scope="col" title={lvl.en}>
                  {lvl.tone === 'highly' && <span aria-hidden="true">⚠ </span>}
                  {lvl.fr}
                </th>
              );
            })}
          </tr>
        </thead>
        <tbody>
          {departments.map((department) => (
            <tr key={department}>
              <th scope="row">{department}</th>
              {levelOrder.map((code) => {
                const roles = rolesAt(department, code);
                const lvl = confidentialityLabel(code);
                return (
                  <td key={code}>
                    {roles.length === 0 ? (
                      <span className="text-ink-soft" aria-label={`Aucune habilitation ${lvl.fr} pour ${department}`}>
                        —
                      </span>
                    ) : (
                      <span className="flex flex-wrap gap-1">
                        {roles.map((role) => {
                          const r = roleLabel(role);
                          return (
                            <StatusBadge
                              key={role}
                              tone={lvl.tone === 'highly' ? 'danger' : lvl.tone === 'confidential' ? 'conf' : 'neutral'}
                              en={r.en}
                            >
                              {r.fr}
                            </StatusBadge>
                          );
                        })}
                      </span>
                    )}
                  </td>
                );
              })}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

// ================================================================================================
//  ONGLET 3 — Profondeur de sign-off (US-092)
// ================================================================================================
export function SignOffDepthTab({ api, initialDepths }: { api: AdminApi; initialDepths: SignOffDepthView[] }) {
  const [depths, setDepths] = useState<Record<string, SignOffDepthView>>(() =>
    Object.fromEntries(initialDepths.map((d) => [d.scopeKey, d])),
  );
  const [busyScope, setBusyScope] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const apply = async (scopeKey: string, preset: SignOffPresetCode) => {
    setError(null);
    setNotice(null);
    setBusyScope(scopeKey);
    const result = await api.configureSignOffDepth({ scopeKey, preset });
    setBusyScope(null);
    switch (result.kind) {
      case 'ok':
        setDepths((prev) => ({ ...prev, [scopeKey]: result.value }));
        setNotice(`Profondeur enregistrée pour « ${scopeKey} » : ${result.value.depth} étape(s).`);
        break;
      case 'invalid':
        setError(result.message ?? 'Configuration refusée (au moins une étape est requise).');
        break;
      case 'forbidden':
        setError('Configuration réservée à l’Administrateur eDataDoc (P07).');
        break;
      default:
        setError('La configuration a échoué. Réessayez.');
    }
  };

  return (
    <section aria-labelledby="signoff-title">
      <div className="sectionhead">
        <h2 id="signoff-title" title={adminEntityLabels.signOff.en}>
          Profondeur du workflow de sign-off <span className="font-normal text-ink-soft">· Sign-off depth</span>
        </h2>
      </div>
      <p className="-mt-2 mb-3 text-[13px] text-ink-soft">
        Le défaut est mono-étape (workflow le plus simple possible). <strong>Au moins une approbation</strong> est
        toujours requise avant transmission — une profondeur de 0 est interdite (R-SGN-04).
      </p>

      {notice && (
        <div role="status" aria-live="polite" className="mb-3">
          <StatusBadge tone="success">✓ {notice}</StatusBadge>
        </div>
      )}
      {error && (
        <div role="alert" className="errorstate !py-3 !text-left mb-3">
          <p className="!mb-0 text-danger">{error}</p>
        </div>
      )}

      <ul className="m-0 mt-3 flex list-none flex-col gap-3 p-0">
        {signOffScopeOptions.map((scope) => {
          const depth = depths[scope.key];
          return (
            <li key={scope.key}>
              <SignOffScopeConfig
                scope={scope}
                depth={depth}
                busy={busyScope === scope.key}
                onApply={(preset) => void apply(scope.key, preset)}
              />
            </li>
          );
        })}
      </ul>
    </section>
  );
}

/** Configuration d'une portée : profondeur effective + presets. Pure (hors handlers) — testable SSR. */
export function SignOffScopeConfig({
  scope,
  depth,
  busy,
  onApply,
}: {
  scope: { key: string; fr: string; en: string };
  depth: SignOffDepthView | undefined;
  busy: boolean;
  onApply: (preset: SignOffPresetCode) => void;
}) {
  const steps = depth?.steps ?? ['P02'];
  const depthValue = depth?.depth ?? 1;
  return (
    <div className="rounded-m border border-stroke p-3">
      <div className="flex flex-wrap items-baseline justify-between gap-3">
        <span className="font-semibold" title={scope.en} aria-label={`${scope.fr} (${scope.en})`}>
          {scope.fr}
        </span>
        <StatusBadge tone="info">
          {depthValue === 1 ? 'Mono-étape (1)' : `${depthValue} étapes`}
        </StatusBadge>
      </div>
      <p className="mt-1.5 mb-0 text-[11px] text-ink-soft">
        Étapes : {steps.map((s) => shortRoleLabel(s).fr).join(' → ')}
      </p>
      <div className="mt-2 flex flex-wrap gap-2">
        {(Object.keys(signOffPresetLabels) as SignOffPresetCode[]).map((preset) => (
          <button
            key={preset}
            type="button"
            className="btn"
            disabled={busy}
            onClick={() => onApply(preset)}
            aria-label={`Appliquer ${signOffPresetLabels[preset].fr} (${signOffPresetLabels[preset].en}) à ${scope.fr}`}
          >
            {signOffPresetLabels[preset].fr}
          </button>
        ))}
      </div>
    </div>
  );
}

// ================================================================================================
//  ONGLET 4 — Garde-fou mode simulé (US-093)
// ================================================================================================
export function GuardrailTab({ api, initialStatus }: { api: AdminApi; initialStatus: SimulatedModeStatusView | null }) {
  const [status, setStatus] = useState<SimulatedModeStatusView | null>(initialStatus);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const refresh = async () => {
    setError(null);
    setBusy(true);
    const result = await api.getSimulatedModeStatus();
    setBusy(false);
    if (result.kind === 'ok') setStatus(result.value);
    else setError('Impossible de rafraîchir le statut du garde-fou. Réessayez.');
  };

  return (
    <section aria-labelledby="guardrail-title">
      <div className="sectionhead">
        <h2 id="guardrail-title" title={adminEntityLabels.simulatedMode.en}>
          Garde-fou du mode simulé <span className="font-normal text-ink-soft">· Simulated mode</span>
        </h2>
      </div>
      <p className="-mt-2 mb-3 text-[13px] text-ink-soft">
        La connexion simulée par profil ne peut être active qu’en environnement <strong>non-production</strong>.
        Comportement <strong>fail-closed</strong> : en cas de doute sur l’environnement, le mode simulé reste
        désactivé (SEC-REQ-02). L’authentification réelle (Entra ID) est livrée post-MVP.
      </p>

      {error && (
        <div role="alert" className="mb-3">
          <ErrorState
            title="Statut indisponible"
            description="Impossible de rafraîchir le statut du garde-fou."
            action={{ label: 'Réessayer', onClick: () => void refresh() }}
          />
        </div>
      )}

      {status ? (
        <GuardrailPanel status={status} />
      ) : (
        !error && (
          <div className="card">
            <EmptyInline
              title="Statut indisponible"
              description="Le statut du garde-fou n’a pas pu être chargé. Vous pouvez le rafraîchir."
            />
          </div>
        )
      )}

      <div className="mt-3">
        <button type="button" className="btn" disabled={busy} onClick={() => void refresh()}>
          Rafraîchir le statut
        </button>
      </div>
    </section>
  );
}

/** Panneau de statut du garde-fou — pure, testable SSR. Statut jamais signalé par la couleur seule (icône + libellé). */
export function GuardrailPanel({ status }: { status: SimulatedModeStatusView }) {
  return (
    <div role="status" aria-live="polite" className="mt-2 flex flex-col gap-2">
      <div className="flex flex-wrap items-center gap-2">
        <StatusBadge tone={status.allowed ? 'success' : 'danger'}>
          <span aria-hidden="true">{status.allowed ? '✓ ' : '⛔ '}</span>
          {status.allowed ? 'Mode simulé autorisé' : 'Mode simulé bloqué'}
        </StatusBadge>
        <StatusBadge tone="info">Environnement : {status.environment}</StatusBadge>
        {status.environmentUnavailable && (
          <StatusBadge tone="warning">
            <span aria-hidden="true">⚠ </span>Environnement indéterminé (fail-closed)
          </StatusBadge>
        )}
      </div>
      <p className={`m-0 text-[13px] ${status.allowed ? 'text-success' : 'text-warning'}`}>{status.message}</p>
    </div>
  );
}

/** État vide/inline guidant réutilisable (patron pilote MissionWorkspace) — jamais un cul-de-sac. */
function EmptyInline({ title, description }: { title: string; description?: ReactNode }) {
  return (
    <div className="py-4 text-center text-ink-soft" role="status">
      <h4 className="m-0 mb-1.5 text-[15px] text-ink">{title}</h4>
      {description ? <p className="m-0">{description}</p> : null}
    </div>
  );
}
