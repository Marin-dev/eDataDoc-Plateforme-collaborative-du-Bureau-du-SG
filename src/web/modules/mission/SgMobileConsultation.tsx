// BC-02 — Écran « Consultation mobile du SG » (SG mobile consultation), US-060 + US-062.
//
// REFONTE UI (ADR-024, lane V4) : reconstruit à l'identique du pilote « Espace mission » — n'utilise
// PLUS @fluentui/react-components ni la couche ui-kit.css cross-repo. Il ASSEMBLE la FONDATION reskinnée
// (ConfidentialityBanner, StatusBadge, SourceOfTruthBadge, EmptyState/ErrorState/PermissionDenied/
// Skeleton) + des utilitaires Tailwind (thème DaisyUI « edatadoc ») là où la maquette mobile diverge.
// Cible visuelle : livrables/02-ui/prototypes/consultation-mobile-sg.html (mobile-first, colonne unique,
// pas de SideNav desktop, cibles tactiles >= 44px).
//
// LOGIQUE et CÂBLAGE conservés : données prouvées contre le back local (:5000) via missionApi
// (listReadyMissions / openFinalDocument / revalidateAccess). Vue de CONSULTATION SEULE pour le SG (P01) :
// aucune action d'édition/partage. La liste ne contient que les missions dont le package est LIVRÉ +
// faisant foi (le serveur ne renvoie que celles-ci — R-MIS-02 / R-FIN-01 / R-SGN-01) : jamais un brouillon
// présenté comme final. Cloisonnement (R5) garanti serveur : une mission non autorisée n'apparaît jamais
// (pas de fuite d'existence ; un 403/404 est NEUTRE). US-062 (dégradé) : perte réseau -> OfflineBanner clair,
// jamais de cul-de-sac ; la reprise REVÉRIFIE l'autorisation serveur (revalidateAccess) AVANT tout réaffichage.
// États : chargement (skeleton), vide (guidant), succès, erreur récupérable (distincte d'offline), permission
// refusée / introuvable (neutre), offline. A11y (R3) : cibles >= 44px, focus visible, badges libellé + icône
// (jamais couleur seule), régions live polies.

import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import {
  ConfidentialityBanner,
  EmptyState,
  ErrorState,
  PermissionDeniedState,
  ProfileSwitcher,
  Skeleton,
  StatusBadge,
} from '../../src/foundation';
import { PERSONAS, useProfile } from '../../src/app/ProfileContext';
import { navigate } from '../../src/app/router';
import type { FinalDocumentPreview, MissionApi, ReadyMissionView } from './missionApi';
import { missionStatusLabel } from './missionLabels';
// US-043 (R-AUDIT-07) : badge STATE-AWARE unique. Le serveur ne renvoie au SG que des packages LIVRÉS
// faisant foi (R-MIS-02/R-SGN-01) : l'état est donc « SourceOfTruth », rendu par le même composant que
// partout ailleurs (plus de composant « state-blind » divergent — cohérence NFR US-043).
import { SourceOfTruthBadge } from '../documents/SourceOfTruthBadge';

type ListState = 'loading' | 'ready' | 'empty' | 'error' | 'offline';
type DocState = 'idle' | 'loading' | 'shown' | 'notfound' | 'error' | 'offline';

export interface SgMobileConsultationProps {
  api: MissionApi;
}

// Icônes décoratives (aria-hidden) — chevron, retour, hors-ligne.
const IconChevron = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5} aria-hidden="true" className="h-4 w-4">
    <path d="M9 18l6-6-6-6" />
  </svg>
);
const IconBack = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true" className="h-5 w-5">
    <path d="M19 12H5M12 19l-7-7 7-7" />
  </svg>
);
const IconOffline = (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true" className="mt-0.5 h-4 w-4 flex-none">
    <path d="M1 1l22 22M16.7 11.3a6 6 0 0 0-8.4 0M5 9a10 10 0 0 1 4-2.4M19 9a10 10 0 0 0-4-2.4M12 20h.01" />
  </svg>
);

/** Colonne mobile centrée (variante repliée de l'AppShell — pas de SideNav). Cible maquette : 520px. */
function MobileColumn({ children }: { children: ReactNode }) {
  return <div className="mx-auto flex min-h-screen max-w-[520px] flex-col bg-canvas">{children}</div>;
}

/** Barre supérieure mobile (topbar réduite, sans recherche globale ni centre de notifications — RUX6). */
function MobileTopBar() {
  // Connexion SIMULÉE (US-093) : le sélecteur de profil doit rester atteignable DEPUIS cette vue plein
  // écran (rendue hors AppShell, App.tsx). Sans lui, le SG (P01) — que l'accueil redirige ici (US-002) —
  // n'aurait AUCUN moyen de changer de profil : cul-de-sac. On réutilise le ProfileSwitcher partagé
  // (même autorité serveur ; le sélecteur reste une commodité d'UI).
  const { persona, setPersona } = useProfile();
  return (
    <header className="sticky top-0 z-30 flex h-[52px] items-center gap-2.5 bg-brand px-4 text-white">
      {/* IM4 : la marque est CLIQUABLE (retour accueil) — comme sur le shell desktop. Le SG (P01) est
          ré-aiguillé par l'accueil vers /m/missions ; les autres profils atteignent leur atterrissage. */}
      <button
        type="button"
        onClick={() => navigate('/')}
        aria-label="eDataDoc — revenir à l'accueil"
        className="flex min-h-[44px] items-center text-[15px] font-bold text-white"
      >
        <span className="text-accent">e</span>DataDoc
      </button>
      <span className="ml-0.5 text-sm font-semibold">Mes missions</span>
      <span className="flex-1" />
      <ProfileSwitcher
        options={PERSONAS.map((p) => ({ code: p.code, label: p.label, role: p.role, short: p.short }))}
        currentCode={persona.code}
        onSelect={(code) => {
          setPersona(code as typeof persona.code);
          // Cette vue plein écran est rendue PAR CHEMIN (/m/…), pas par rôle : sans redirection, un profil
          // desktop (P02..P07) resterait coincé sur l'écran mobile SG. On repasse par l'accueil, qui
          // ré-aiguille chaque persona vers son atterrissage (P01 -> /m/missions ; les autres -> shell/home).
          navigate('/');
        }}
      />
    </header>
  );
}

/** Bandeau « hors ligne » (région live polie) — masqué en ligne, affiché sous la confidentialité (RUX5). */
function OfflineBanner({ since }: { since?: string | null }) {
  return (
    <div
      className="flex items-start gap-2 border-b border-warning/40 bg-warning-bg px-4 py-2.5 text-xs font-semibold text-warning"
      role="status"
      aria-live="polite"
    >
      {IconOffline}
      <div title="Offline, cached content">
        Hors ligne — vous consultez le dernier contenu chargé{since ? ` (${since})` : ''}.
      </div>
    </div>
  );
}

export function SgMobileConsultation({ api }: SgMobileConsultationProps) {
  const [listState, setListState] = useState<ListState>('loading');
  const [missions, setMissions] = useState<ReadyMissionView[]>([]);
  const [docState, setDocState] = useState<DocState>('idle');
  const [preview, setPreview] = useState<FinalDocumentPreview | null>(null);
  const [offlineSince, setOfflineSince] = useState<string | null>(null);
  // US-062 : cible du document réellement en cours d'ouverture, mémorisée AVANT l'appel réseau.
  // Elle pilote la reprise/le retry — jamais missions[0], qui pourrait viser la mauvaise mission.
  const [openTarget, setOpenTarget] = useState<{ missionId: string; finalDocId: string } | null>(null);
  const abortRef = useRef<AbortController | null>(null);

  const loadList = useCallback(async () => {
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setListState('loading');

    const result = await api.listReadyMissions(controller.signal);
    if (controller.signal.aborted) return;

    switch (result.kind) {
      case 'ok':
        setMissions(result.value);
        setListState(result.value.length === 0 ? 'empty' : 'ready');
        setOfflineSince(null);
        break;
      case 'offline':
        setListState('offline');
        break;
      default:
        setListState('error');
    }
  }, [api]);

  useEffect(() => {
    void loadList();
    return () => abortRef.current?.abort();
  }, [loadList]);

  const openDocument = async (missionId: string, finalDocId: string) => {
    // Mémorise la cible AVANT l'appel réseau : reprise/retry porteront sur CE document (US-062).
    setOpenTarget({ missionId, finalDocId });
    setDocState('loading');
    const result = await api.openFinalDocument(missionId, finalDocId);
    switch (result.kind) {
      case 'ok':
        setPreview(result.value);
        setDocState('shown');
        break;
      case 'notfound':
      case 'forbidden':
        setDocState('notfound'); // neutre : pas de révélation d'existence (R-ACC-06)
        break;
      case 'offline':
        // US-062 : perte réseau. On mémorise l'instant et on repassera par la revalidation serveur.
        setOfflineSince(new Date().toISOString());
        setDocState('offline');
        break;
      default:
        setDocState('error');
    }
  };

  // US-062 : reprise à la reconnexion — l'autorisation est REVÉRIFIÉE serveur AVANT tout réaffichage.
  const resumeAfterOffline = async (missionId: string, finalDocId: string) => {
    const check = await api.revalidateAccess(missionId);
    if (check.kind === 'ok') {
      await openDocument(missionId, finalDocId);
    } else if (check.kind === 'offline') {
      setDocState('offline'); // toujours hors ligne : on reste sur un état clair, jamais de cul-de-sac
    } else {
      setDocState('notfound'); // l'autorisation n'est plus valable : aucun contenu re-servi
    }
    await loadList();
  };

  // ---- Vue document plein écran (empilée après tap) — lecture seule (R5, G0 q8) ------------------
  if (docState !== 'idle') {
    return (
      <MobileColumn>
        <DocumentPane
          state={docState}
          preview={preview}
          offlineSince={offlineSince}
          onBack={() => {
            setDocState('idle');
            setPreview(null);
            setOpenTarget(null);
          }}
          onRetry={() => openTarget && void openDocument(openTarget.missionId, openTarget.finalDocId)}
          onResume={() => {
            if (openTarget) void resumeAfterOffline(openTarget.missionId, openTarget.finalDocId);
          }}
        />
      </MobileColumn>
    );
  }

  return (
    <MobileColumn>
      <MobileTopBar />
      {/* Bandeau de confidentialité — TOUJOURS présent sur cette vue (contenus hautement sensibles). */}
      <ConfidentialityBanner level="highly" label="Fortement confidentiel — consultation seule" en="Highly confidential" />
      {(listState === 'offline' || offlineSince) && <OfflineBanner since={offlineSince} />}

      <main id="mmain" tabIndex={-1} className="flex flex-1 flex-col" aria-labelledby="sg-title" lang="fr">
        <h1 id="sg-title" className="px-4 pb-1 pt-4 text-lg font-semibold text-brand">
          Mes prochaines missions
        </h1>

        {listState === 'loading' && (
          <div className="flex flex-col gap-3 px-4 pb-6 pt-2">
            <Skeleton lines={3} variant="row" label="Chargement des missions" />
          </div>
        )}

        {(listState === 'ready' || (listState === 'offline' && missions.length > 0)) && (
          <ul className="flex flex-1 flex-col gap-3 px-4 pb-6 pt-2" aria-label="Mes prochaines missions">
            {missions.map((m) => (
              <li key={m.missionId}>
                <MissionCard mission={m} onOpen={(docId) => void openDocument(m.missionId, docId)} />
              </li>
            ))}
          </ul>
        )}

        {listState === 'empty' && (
          <div className="px-4 pt-2" title="No package ready for your upcoming missions.">
            <EmptyState
              title="Aucun package prêt"
              description="Les documents apparaîtront ici dès qu'ils seront approuvés pour vos prochaines missions."
              glyph="☷"
              action={{ label: 'Actualiser', onClick: () => void loadList() }}
            />
          </div>
        )}

        {listState === 'error' && (
          <div className="px-4 pt-2" title="A server error occurred. Retry.">
            <ErrorState
              title="Impossible de charger vos missions"
              description="Une erreur serveur est survenue."
              action={{ label: 'Réessayer', onClick: () => void loadList() }}
            />
          </div>
        )}

        {listState === 'offline' && missions.length === 0 && (
          <div className="px-4 pt-2" title="Retry">
            <ErrorState
              title="Hors ligne"
              description="Connexion instable — aucun contenu en cache pour vos prochaines missions."
              glyph="⚡"
              action={{ label: 'Réessayer', onClick: () => void loadList() }}
            />
          </div>
        )}
      </main>
    </MobileColumn>
  );
}

/** Carte d'une mission à venir dont le package est LIVRÉ + faisant foi (serveur — R-MIS-02/R-SGN-01). */
function MissionCard({ mission, onOpen }: { mission: ReadyMissionView; onOpen: (finalDocId: string) => void }) {
  const status = missionStatusLabel(mission.status);
  const doc = mission.finalDocumentRefs[0];
  return (
    <button
      type="button"
      className="flex min-h-[44px] w-full flex-col gap-2.5 rounded-l border border-stroke bg-surface p-4 text-left shadow-card hover:border-brand focus-visible:border-brand"
      onClick={() => doc && onOpen(doc)}
      aria-label={`Mission ${mission.missionId} — ${status.fr} — ouvrir le document faisant foi`}
    >
      <div className="flex items-start gap-2.5">
        <span className="flex-1 text-base font-semibold leading-snug text-ink">Mission {mission.missionId}</span>
        <span className="text-brand" aria-hidden="true">{IconChevron}</span>
      </div>
      <div className="flex flex-wrap items-center gap-2">
        {/* Badge DÉRIVÉ du statut réel renvoyé par l'API (mission.status), via le mapping du design-system
            (missionLabels) — plus de libellé statique « Livrée au SG » supposant un unique état côté serveur.
            Jamais couleur seule (R3) : libellé FR + terme EN en title. */}
        <StatusBadge tone={status.tone} en={status.en}>{status.fr}</StatusBadge>
        {/* R-FIN-01 : une seule version fait foi ; marqueur single-source-of-truth (jamais brouillon). */}
        <SourceOfTruthBadge state="SourceOfTruth" />
      </div>
      <span className="text-xs text-ink-soft">Package prêt — consultation en lecture seule</span>
    </button>
  );
}

interface DocumentPaneProps {
  state: DocState;
  preview: FinalDocumentPreview | null;
  offlineSince: string | null;
  onBack: () => void;
  onRetry: () => void;
  onResume: () => void;
}

export function DocumentPane({ state, preview, offlineSince, onBack, onRetry, onResume }: DocumentPaneProps) {
  return (
    <section aria-labelledby="doc-title" lang="fr" className="flex flex-1 flex-col">
      {/* Barre supérieure de la vue document : retour vers la liste. Aucune action d'édition/partage (R5). */}
      <header className="sticky top-0 z-30 flex h-[52px] items-center gap-2.5 bg-brand px-3 text-white">
        <button
          type="button"
          onClick={onBack}
          aria-label="Retour à la liste des missions"
          className="flex h-11 w-11 items-center justify-center rounded-s bg-white/15"
        >
          {IconBack}
        </button>
        <span className="flex-1 truncate text-sm font-semibold">
          {preview?.title ?? 'Document de mission'}
        </span>
      </header>

      {/* Confidentialité toujours présente (contenu hautement sensible par défaut). */}
      <ConfidentialityBanner level="highly" label="Fortement confidentiel — consultation seule" en="Highly confidential" />

      {state === 'loading' && (
        <div className="px-4 pt-4" role="status" aria-busy="true">
          <Skeleton lines={4} variant="row" label="Chargement du document" />
        </div>
      )}

      {state === 'shown' && preview && (
        <>
          <div className="flex flex-col gap-2 border-b border-stroke px-4 py-3.5">
            <h1 id="doc-title" className="m-0 text-lg font-semibold text-brand">{preview.title}</h1>
            {/* US-061 : marqueur « faisant foi » UNIQUEMENT sur la version courante (calcul serveur). */}
            {/* Jamais couleur seule (R3) : libellé + icône ; sinon indicateur neutre « non courante ». */}
            <div className="flex flex-wrap items-center gap-2" role="status" aria-live="polite">
              {preview.isCurrentSourceOfTruth ? (
                <SourceOfTruthBadge state="SourceOfTruth" />
              ) : (
                <StatusBadge tone="neutral" en="Not current version">Version non courante</StatusBadge>
              )}
              <span className="text-xs text-ink-soft">Rendu dans la plateforme (M365/SharePoint) · lecture seule</span>
            </div>
          </div>
          {/* Rendu IN-APP uniquement (M365/SharePoint embarqué) — aucune sortie de données (G0 q8). */}
          <iframe
            title={`Aperçu ${preview.title}`}
            src={preview.inAppPreviewUri}
            className="w-full flex-1 border-0"
            style={{ minHeight: 400 }}
          />
        </>
      )}

      {state === 'notfound' && (
        <div className="px-4 pt-4">
          <PermissionDeniedState
            title="Contenu indisponible"
            description="Ce document n'est pas accessible avec votre profil. Le serveur reste l'autorité."
            action={{ label: 'Retour à la liste', onClick: onBack }}
          />
        </div>
      )}

      {state === 'error' && (
        <div className="px-4 pt-4">
          <ErrorState
            title="Impossible de charger ce document"
            description="Une erreur est survenue."
            action={{ label: 'Réessayer', onClick: onRetry }}
          />
          <div className="mt-2 flex justify-center">
            <button type="button" className="btn" onClick={onBack}>Retour à la liste</button>
          </div>
        </div>
      )}

      {state === 'offline' && (
        <>
          <OfflineBanner since={offlineSince} />
          <div className="px-4 pt-4">
            <ErrorState
              title="Hors ligne"
              glyph="⚡"
              description={
                <>
                  {offlineSince ? 'Connexion perdue pendant la consultation.' : 'Connexion instable.'}{' '}
                  La reprise revérifie vos droits avant tout réaffichage.
                </>
              }
              action={{ label: 'Reprendre', onClick: onResume }}
            />
            <div className="mt-2 flex flex-wrap justify-center gap-2">
              <button type="button" className="btn" onClick={onRetry}>Réessayer</button>
              <button type="button" className="btn" onClick={onBack}>Retour à la liste</button>
            </div>
          </div>
        </>
      )}
    </section>
  );
}
