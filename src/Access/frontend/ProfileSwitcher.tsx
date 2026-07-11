// BC-08 — ProfileSwitcher (US-001). Composant AUTONOME consommé par le slot « sélecteur de profil »
// de la TopBar de l'AppShell (design-system.md §TopBar / §ProfileSwitcher). Il NE définit PAS l'AppShell
// (contrat transverse d'une autre lane) : il expose des props et laisse l'AppShell l'insérer.
//
// Conformité :
//  - R4 (langue) : libellé FR affiché « Profil » + canonique EN « Access Profile » en aria-label/tooltip.
//  - R3 (a11y)   : opérable au clavier (Menu Fluent), focus visible, region live role="status" pour
//                  annoncer la bascule ; icône décorative aria-hidden.
//  - Sécurité    : émet AccessProfileSelected via le SERVEUR (US-003). Aucun contournement client.
//                  Si le mode simulé est désactivé (prod, US-093), le sélecteur est désactivé.

import * as React from 'react';
import {
  Menu,
  MenuTrigger,
  MenuList,
  MenuItemRadio,
  MenuPopover,
  Button,
  Tooltip,
  Spinner,
  tokens,
  makeStyles,
} from '@fluentui/react-components';
import { PersonCircleRegular } from '@fluentui/react-icons';
import type { AccessApi, AccessProfileView } from './accessClient';

const useStyles = makeStyles({
  trigger: {
    // S'appuie sur les tokens Fluent 2 (brand ramp appliqué au thème) — pas de valeur magique.
    minWidth: '220px',
    justifyContent: 'flex-start',
  },
  liveRegion: {
    // Visuellement discret mais lu par les lecteurs d'écran (role=status).
    position: 'absolute',
    width: '1px',
    height: '1px',
    overflow: 'hidden',
    clip: 'rect(0 0 0 0)',
  },
  focusRing: {
    // Anneau de focus >= 2px, contraste 3:1 (design-system.md focus.ring).
    ':focus-visible': {
      outlineStyle: 'solid',
      outlineWidth: '2px',
      outlineColor: tokens.colorStrokeFocus2,
    },
  },
});

export interface ProfileSwitcherProps {
  api: AccessApi;
  /** Profil courant (id) ; null tant qu'aucun profil n'est sélectionné. */
  currentProfileId: string | null;
  /**
   * Notifie l'AppShell qu'un profil a été appliqué CÔTÉ SERVEUR : l'AppShell recharge alors le
   * périmètre de l'écran (< 1s attendu — NFR US-001). Ne pas recharger avant confirmation serveur.
   */
  onProfileApplied: (profile: AccessProfileView) => void;
}

/** Libellé FR affiché ; libellé EN canonique pour l'accessibilité (mode bilingue DEC-0021). */
const EN_CANONICAL = 'Access Profile';
const FR_LABEL = 'Profil';

export const ProfileSwitcher: React.FC<ProfileSwitcherProps> = ({
  api,
  currentProfileId,
  onProfileApplied,
}) => {
  const styles = useStyles();
  const [profiles, setProfiles] = React.useState<AccessProfileView[]>([]);
  const [enabled, setEnabled] = React.useState<boolean>(true);
  const [busy, setBusy] = React.useState<boolean>(false);
  const [announcement, setAnnouncement] = React.useState<string>('');

  React.useEffect(() => {
    let cancelled = false;
    (async () => {
      // Le serveur décide si le mode simulé est disponible (US-093). En prod → désactivé.
      const isEnabled = await api.isSimulatedModeEnabled().catch(() => false);
      if (cancelled) return;
      setEnabled(isEnabled);
      if (isEnabled) {
        const list = await api.listSelectableProfiles().catch(() => []);
        if (!cancelled) setProfiles(list);
      }
    })();
    return () => {
      cancelled = true;
    };
  }, [api]);

  const current = profiles.find((p) => p.profileId === currentProfileId) ?? null;
  const triggerLabel = current ? `${FR_LABEL} : ${current.labelFr}` : `${FR_LABEL} — sélectionner`;

  const handleSelect = React.useCallback(
    async (profileId: string) => {
      setBusy(true);
      try {
        const result = await api.selectProfile(profileId);
        if (result.success && result.profile) {
          // Bascule confirmée par le serveur : l'AppShell recharge le périmètre.
          onProfileApplied(result.profile);
          setAnnouncement(`Profil appliqué : ${result.profile.labelFr}. Périmètre rechargé.`);
        } else {
          // Refus neutre : on n'expose aucun détail (non-divulgation).
          setAnnouncement(result.message || 'Sélection refusée.');
        }
      } finally {
        setBusy(false);
      }
    },
    [api, onProfileApplied],
  );

  return (
    <div>
      <Menu
        checkedValues={{ profile: current ? [current.profileId] : [] }}
        onCheckedValueChange={(_e, data) => {
          const next = data.checkedItems[0];
          if (next && next !== currentProfileId) void handleSelect(next);
        }}
      >
        <MenuTrigger disableButtonEnhancement>
          <Tooltip content={EN_CANONICAL} relationship="label" withArrow>
            <Button
              className={`${styles.trigger} ${styles.focusRing}`}
              appearance="subtle"
              aria-label={`${FR_LABEL} (${EN_CANONICAL})`}
              disabled={!enabled || busy}
              icon={busy ? <Spinner size="tiny" /> : <PersonCircleRegular aria-hidden="true" />}
            >
              {enabled ? triggerLabel : 'Connexion réelle (production)'}
            </Button>
          </Tooltip>
        </MenuTrigger>

        <MenuPopover>
          <MenuList>
            {profiles.map((p) => (
              <MenuItemRadio
                key={p.profileId}
                name="profile"
                value={p.profileId}
                aria-label={`${p.labelFr}${p.department ? ` — ${p.department}` : ''} (${EN_CANONICAL} ${p.role})`}
              >
                {p.labelFr}
                {p.department ? ` — ${p.department}` : ''}
              </MenuItemRadio>
            ))}
          </MenuList>
        </MenuPopover>
      </Menu>

      {/* Region live : annonce la bascule de profil aux lecteurs d'écran (R3). */}
      <div role="status" aria-live="polite" className={styles.liveRegion}>
        {announcement}
      </div>
    </div>
  );
};
