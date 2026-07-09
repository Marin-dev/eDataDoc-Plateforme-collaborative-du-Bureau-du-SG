// Instanciation unique des clients API (injection de dépendance dans les composants d'écran).
// baseUrl = '' → URLs relatives (/api/v1/...). En dev, le proxy Vite redirige vers le back :5000
// (voir vite.config.ts + infrastructure-locale.md) ; en prod, même origine. Aucune URL en dur.
import { createHttpMissionApi } from '../../modules/mission/missionApi';
import { createHttpCalendarApi } from '../../modules/planning/calendarApi';
import { createHttpEngagementApi } from '../../modules/planning/engagementApi';
import { createHttpMissionMeetingsApi } from '../../modules/planning/missionMeetingsApi';
import { createHttpParticipationApi } from '../../modules/planning/participationApi';
import { createHttpRequestsApi } from '../../modules/requests/requestsApi';
import { createHttpDocumentsApi } from '../../modules/documents/documentsApi';
import { createHttpKnowledgeApi } from '../../modules/knowledge/knowledgeApi';
import { createHttpKnowledgeCentreApi } from '../../modules/knowledge/knowledgeCentreApi';
import { createHttpAdminApi } from '../../modules/admin/adminApi';

export const missionApi = createHttpMissionApi();
export const calendarApi = createHttpCalendarApi();
export const engagementApi = createHttpEngagementApi();
export const missionMeetingsApi = createHttpMissionMeetingsApi();
export const participationApi = createHttpParticipationApi();
export const requestsApi = createHttpRequestsApi();
export const documentsApi = createHttpDocumentsApi();
export const knowledgeApi = createHttpKnowledgeApi();
export const knowledgeCentreApi = createHttpKnowledgeCentreApi();
export const adminApi = createHttpAdminApi();
