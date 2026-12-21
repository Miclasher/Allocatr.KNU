import type { BadgeVariants } from '@spartan-ng/helm/badge';
import type {
  AccountStatus,
  AssignmentSource,
  AssignmentStatus,
  AuditAction,
  AuditOutcome,
  AuditSeverity,
  CampaignStatus,
  DegreeLevel,
  DocumentType,
  FileFormat,
  InvitationStatus,
  NotificationType,
  PreferenceItemStatus,
  PreferenceListStatus,
  RequestStatus,
  RoleType,
  SignatureStatus,
  StageStatus,
  StageType,
  TopicStatus,
  VerificationStatus,
  WorkType,
} from '../api/models';

export interface EnumLabel {
  label: string;
  /** Variant of the `hlmBadge` that shows the value. */
  variant: NonNullable<BadgeVariants['variant']>;
}

type Labels<E extends string> = Readonly<Record<E, EnumLabel>>;

// Wording and colors come from the design's Main artboard where it shows the value.

export const roleLabels: Labels<RoleType> = {
  STUDENT: { label: 'Студент', variant: 'secondary' },
  SUPERVISOR: { label: 'Керівник', variant: 'secondary' },
  ADMIN: { label: 'Адмін', variant: 'secondary' },
};

export const accountStatusLabels: Labels<AccountStatus> = {
  PENDING_EMAIL_VERIFICATION: { label: 'Очікує підтвердження пошти', variant: 'warning' },
  ONBOARDING: { label: 'Заповнює профіль', variant: 'secondary' },
  ACTIVE: { label: 'Активний', variant: 'success' },
  BLOCKED: { label: 'Заблоковано', variant: 'soft' },
};

export const verificationStatusLabels: Labels<VerificationStatus> = {
  UNVERIFIED: { label: 'Не верифіковано', variant: 'secondary' },
  PENDING: { label: 'Очікує рішення', variant: 'warning' },
  VERIFIED: { label: 'Верифіковано', variant: 'success' },
  REVOKED: { label: 'Відкликано', variant: 'outline' },
};

export const requestStatusLabels: Labels<RequestStatus> = {
  PENDING: { label: 'Очікує рішення', variant: 'warning' },
  APPROVED: { label: 'Схвалено', variant: 'success' },
  REJECTED: { label: 'Відхилено', variant: 'outline' },
  CANCELLED: { label: 'Скасовано', variant: 'secondary' },
};

export const degreeLevelLabels: Labels<DegreeLevel> = {
  BACHELOR: { label: 'Бакалавр', variant: 'outline' },
  MASTER: { label: 'Магістр', variant: 'outline' },
  PHD: { label: 'Доктор філософії', variant: 'outline' },
};

export const workTypeLabels: Labels<WorkType> = {
  COURSE_WORK: { label: 'Курсова робота', variant: 'secondary' },
  BACHELOR_THESIS: { label: 'Бакалаврська робота', variant: 'secondary' },
  MASTER_THESIS: { label: 'Магістерська робота', variant: 'secondary' },
};

export const campaignStatusLabels: Labels<CampaignStatus> = {
  DRAFT: { label: 'Чернетка', variant: 'secondary' },
  ACTIVE: { label: 'Активна', variant: 'success' },
  COMPLETED: { label: 'Завершена', variant: 'outline' },
  ARCHIVED: { label: 'В архіві', variant: 'outline' },
};

export const stageTypeLabels: Labels<StageType> = {
  QUOTA_SETUP: { label: 'Квоти', variant: 'soft' },
  DIRECT_INVITES: { label: 'Прямі інвайти', variant: 'soft' },
  PRIORITY_SUBMISSION: { label: 'Пріоритети', variant: 'soft' },
  APPLICATION_REVIEW: { label: 'Розгляд заявок', variant: 'soft' },
  MANUAL_CORRECTION: { label: 'Ручна корекція', variant: 'soft' },
  TOPIC_APPROVAL: { label: 'Погодження тем', variant: 'soft' },
  DOCUMENTS: { label: 'Заяви', variant: 'soft' },
};

export const stageStatusLabels: Labels<StageStatus> = {
  PLANNED: { label: 'Заплановано', variant: 'outline' },
  OPEN: { label: 'Відкрито', variant: 'soft' },
  CLOSED: { label: 'Закрито', variant: 'secondary' },
};

export const invitationStatusLabels: Labels<InvitationStatus> = {
  PENDING: { label: 'Очікує', variant: 'warning' },
  ACCEPTED: { label: 'Прийнято', variant: 'success' },
  DECLINED: { label: 'Відхилено', variant: 'outline' },
  EXPIRED: { label: 'Минув', variant: 'secondary' },
  REVOKED: { label: 'Відкликано', variant: 'secondary' },
};

export const preferenceListStatusLabels: Labels<PreferenceListStatus> = {
  DRAFT: { label: 'Чернетка', variant: 'secondary' },
  SUBMITTED: { label: 'Подано', variant: 'success' },
  LOCKED: { label: 'Заблоковано', variant: 'outline' },
};

export const preferenceItemStatusLabels: Labels<PreferenceItemStatus> = {
  QUEUED: { label: 'У черзі', variant: 'secondary' },
  PENDING: { label: 'На розгляді', variant: 'warning' },
  ACCEPTED: { label: 'Прийнято', variant: 'success' },
  REJECTED: { label: 'Відхилено', variant: 'outline' },
  WITHDRAWN: { label: 'Відкликано', variant: 'secondary' },
  CANCELLED: { label: 'Скасовано', variant: 'secondary' },
};

export const assignmentSourceLabels: Labels<AssignmentSource> = {
  INVITATION: { label: 'Інвайт', variant: 'outline' },
  APPLICATION: { label: 'Заявка', variant: 'outline' },
  MANUAL: { label: 'Ручна корекція', variant: 'outline' },
};

export const assignmentStatusLabels: Labels<AssignmentStatus> = {
  ACTIVE: { label: 'Активне', variant: 'success' },
  SUPERSEDED: { label: 'Замінено', variant: 'secondary' },
  CANCELLED: { label: 'Скасовано', variant: 'outline' },
};

export const topicStatusLabels: Labels<TopicStatus> = {
  PROPOSED: { label: 'На розгляді', variant: 'warning' },
  REVISION_REQUESTED: { label: 'Потрібні правки', variant: 'soft' },
  APPROVED: { label: 'Погоджено', variant: 'success' },
  REJECTED: { label: 'Відхилено', variant: 'outline' },
};

export const documentTypeLabels: Labels<DocumentType> = {
  TOPIC_APPLICATION: { label: 'Заява про затвердження теми', variant: 'outline' },
  SUPERVISOR_CONSENT: { label: 'Згода керівника', variant: 'outline' },
};

export const fileFormatLabels: Labels<FileFormat> = {
  PDF: { label: 'PDF', variant: 'outline' },
  DOCX: { label: 'DOCX', variant: 'outline' },
};

export const signatureStatusLabels: Labels<SignatureStatus> = {
  NOT_SIGNED: { label: 'Не підписано', variant: 'secondary' },
  SIGNED_BY_STUDENT: { label: 'Підписано студентом', variant: 'warning' },
  SIGNED_BY_SUPERVISOR: { label: 'Підписано керівником', variant: 'warning' },
  FULLY_SIGNED: { label: 'Підписано обома', variant: 'success' },
};

export const auditActionLabels: Labels<AuditAction> = {
  CREATE: { label: 'Створення', variant: 'outline' },
  UPDATE: { label: 'Зміна', variant: 'outline' },
  DELETE: { label: 'Видалення', variant: 'outline' },
  LOGIN: { label: 'Вхід', variant: 'outline' },
  LOGOUT: { label: 'Вихід', variant: 'outline' },
  STATUS_CHANGE: { label: 'Зміна статусу', variant: 'outline' },
  ROLE_GRANTED: { label: 'Надання ролі', variant: 'outline' },
  ROLE_REVOKED: { label: 'Відкликання ролі', variant: 'outline' },
  MANUAL_CORRECTION: { label: 'Ручна корекція', variant: 'outline' },
  DOCUMENT_EXPORT: { label: 'Експорт документа', variant: 'outline' },
  EXPORT_DATA: { label: 'Експорт даних', variant: 'outline' },
};

export const auditOutcomeLabels: Labels<AuditOutcome> = {
  SUCCESS: { label: 'Успіх', variant: 'success' },
  FAILURE: { label: 'Збій', variant: 'soft' },
  DENIED: { label: 'Відмовлено', variant: 'warning' },
};

/** Also the levels of the dashboard's "needs attention" list. */
export const auditSeverityLabels: Labels<AuditSeverity> = {
  INFO: { label: 'Інфо', variant: 'secondary' },
  WARNING: { label: 'Увага', variant: 'warning' },
  CRITICAL: { label: 'Критично', variant: 'soft' },
};

export const notificationTypeLabels: Labels<NotificationType> = {
  INVITATION_RECEIVED: { label: 'Новий інвайт', variant: 'soft' },
  INVITATION_ACCEPTED: { label: 'Інвайт прийнято', variant: 'success' },
  INVITATION_DECLINED: { label: 'Інвайт відхилено', variant: 'outline' },
  INVITATION_REVOKED: { label: 'Інвайт відкликано', variant: 'secondary' },
  APPLICATION_RECEIVED: { label: 'Нова заявка', variant: 'soft' },
  APPLICATION_ACCEPTED: { label: 'Заявку прийнято', variant: 'success' },
  APPLICATION_REJECTED: { label: 'Заявку відхилено', variant: 'outline' },
  SUPERVISOR_VERIFIED: { label: 'Роль керівника надано', variant: 'success' },
  SUPERVISOR_REQUEST_REJECTED: { label: 'Запит на роль відхилено', variant: 'outline' },
  QUOTA_DECIDED: { label: 'Рішення щодо квоти', variant: 'secondary' },
  STAGE_CHANGED: { label: 'Зміна етапу', variant: 'secondary' },
  DEADLINE_REMINDER: { label: 'Нагадування про дедлайн', variant: 'warning' },
  TOPIC_SUBMITTED: { label: 'Тема на розгляді', variant: 'soft' },
  TOPIC_DECIDED: { label: 'Рішення щодо теми', variant: 'secondary' },
  DOCUMENT_SIGNATURE_REQUIRED: { label: 'Потрібен підпис', variant: 'warning' },
};
