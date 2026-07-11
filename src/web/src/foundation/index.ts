// Couche fondation eDataDoc — composants React mappés 1:1 sur les classes de la couche partagée
// `livrables/02-ui/ui-kit/ui-kit.css` (elle-même alimentée par `tokens.css`). Construits UNE fois
// (Vague 0), assemblés ensuite par tous les écrans → aucun CSS recopié par écran.
export { StatusBadge, type StatusBadgeProps, type StatusTone } from './StatusBadge';
export { ConfidentialityBanner, type ConfidentialityBannerProps, type ConfidentialityLevel } from './ConfidentialityBanner';
// US-043 (R-AUDIT-07) : le marqueur « faisant foi » n'est plus un composant fondation « state-blind »
// (il affichait « Version faisant foi » quel que soit l'état réel). La SEULE source est désormais le
// composant STATE-AWARE `modules/documents/SourceOfTruthBadge` (prop `state` calculée serveur), pour
// éviter deux composants divergents (NFR de cohérence US-043).
export { Skeleton, EmptyState, ErrorState, PermissionDeniedState, type SkeletonProps, type StateAction } from './States';
export { DataTable, Pager, type Column, type DataTableProps, type PagerProps } from './DataTable';
export { Field, Input, Textarea, Select, Switch, Chips, Dropzone, type FieldProps, type SwitchProps, type ChipItem, type ChipsProps, type DropzoneProps } from './Form';
export { Tabs, type TabItem, type TabsProps } from './Tabs';
export { Dialog, type DialogProps } from './Dialog';
export { Stepper, type Step, type StepState, type StepperProps } from './Stepper';
export { SafeLink, safeExternalHref, type SafeLinkProps } from './SafeLink';
export { SourceFileLink, classifySourceFile, type SourceFileKind, type SourceFileLinkProps } from './SourceFileLink';
export { ProfileSwitcher, type ProfileOption, type ProfileSwitcherProps } from './ProfileSwitcher';
