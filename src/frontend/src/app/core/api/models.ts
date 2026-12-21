/** TypeScript types for every DTO in docs/API.md. Ids are UUIDs; dates are ISO 8601 UTC strings. */

// Enums

export type RoleType = 'STUDENT' | 'SUPERVISOR' | 'ADMIN';
export type AccountStatus = 'PENDING_EMAIL_VERIFICATION' | 'ONBOARDING' | 'ACTIVE' | 'BLOCKED';
export type VerificationStatus = 'UNVERIFIED' | 'PENDING' | 'VERIFIED' | 'REVOKED';
export type RequestStatus = 'PENDING' | 'APPROVED' | 'REJECTED' | 'CANCELLED';
export type DegreeLevel = 'BACHELOR' | 'MASTER' | 'PHD';
export type WorkType = 'COURSE_WORK' | 'BACHELOR_THESIS' | 'MASTER_THESIS';
export type CampaignStatus = 'DRAFT' | 'ACTIVE' | 'COMPLETED' | 'ARCHIVED';
export type StageType =
  | 'QUOTA_SETUP'
  | 'DIRECT_INVITES'
  | 'PRIORITY_SUBMISSION'
  | 'APPLICATION_REVIEW'
  | 'MANUAL_CORRECTION'
  | 'TOPIC_APPROVAL'
  | 'DOCUMENTS';
export type StageStatus = 'PLANNED' | 'OPEN' | 'CLOSED';
export type InvitationStatus = 'PENDING' | 'ACCEPTED' | 'DECLINED' | 'EXPIRED' | 'REVOKED';
export type PreferenceListStatus = 'DRAFT' | 'SUBMITTED' | 'LOCKED';
export type PreferenceItemStatus =
  'QUEUED' | 'PENDING' | 'ACCEPTED' | 'REJECTED' | 'WITHDRAWN' | 'CANCELLED';
export type AssignmentSource = 'INVITATION' | 'APPLICATION' | 'MANUAL';
export type AssignmentStatus = 'ACTIVE' | 'SUPERSEDED' | 'CANCELLED';
export type TopicStatus = 'PROPOSED' | 'REVISION_REQUESTED' | 'APPROVED' | 'REJECTED';
export type DocumentType = 'TOPIC_APPLICATION' | 'SUPERVISOR_CONSENT';
export type FileFormat = 'PDF' | 'DOCX';
export type SignatureStatus =
  'NOT_SIGNED' | 'SIGNED_BY_STUDENT' | 'SIGNED_BY_SUPERVISOR' | 'FULLY_SIGNED';
export type AuditAction =
  | 'CREATE'
  | 'UPDATE'
  | 'DELETE'
  | 'LOGIN'
  | 'LOGOUT'
  | 'STATUS_CHANGE'
  | 'ROLE_GRANTED'
  | 'ROLE_REVOKED'
  | 'MANUAL_CORRECTION'
  | 'DOCUMENT_EXPORT'
  | 'EXPORT_DATA';
export type AuditOutcome = 'SUCCESS' | 'FAILURE' | 'DENIED';
export type AuditSeverity = 'INFO' | 'WARNING' | 'CRITICAL';
export type NotificationType =
  | 'INVITATION_RECEIVED'
  | 'INVITATION_ACCEPTED'
  | 'INVITATION_DECLINED'
  | 'INVITATION_REVOKED'
  | 'APPLICATION_RECEIVED'
  | 'APPLICATION_ACCEPTED'
  | 'APPLICATION_REJECTED'
  | 'SUPERVISOR_VERIFIED'
  | 'SUPERVISOR_REQUEST_REJECTED'
  | 'QUOTA_DECIDED'
  | 'STAGE_CHANGED'
  | 'DEADLINE_REMINDER'
  | 'TOPIC_SUBMITTED'
  | 'TOPIC_DECIDED'
  | 'DOCUMENT_SIGNATURE_REQUIRED';

/** Permission strings from API.md, not the domain's `Permission` enum. */
export type Permission =
  | 'profile:manage'
  | 'catalog:read'
  | 'student:preferences'
  | 'student:invitations'
  | 'student:topics'
  | 'supervisor:quota'
  | 'supervisor:invitations'
  | 'supervisor:applications'
  | 'supervisor:topics'
  | 'campaigns:manage'
  | 'structure:manage'
  | 'supervisors:verify'
  | 'allocation:correct'
  | 'gpa:manage'
  | 'audit:read';

// Shared

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

/** Response of the POST endpoints that return only the new id. */
export interface Created {
  id: string;
}

export interface PersonShort {
  id: string;
  firstName: string;
  lastName: string;
  middleName?: string;
  initials: string;
}

export interface DepartmentShort {
  id: string;
  code: string;
  shortName: string;
  nameUa: string;
}

export interface FacultyShort {
  id: string;
  code: string;
  shortName: string;
  nameUa: string;
}

export interface GroupShort {
  id: string;
  code: string;
}

export interface ProgramShort {
  id: string;
  code: string;
  name: string;
}

export interface SupervisorShort {
  supervisorId: string;
  userId: string;
  fullName: string;
  initials: string;
  position: string;
  academicDegree?: string;
  academicTitle?: string;
  /** For example "доц., к.т.н." */
  titleShort: string;
  department: DepartmentShort;
}

export interface StudentShort {
  studentId: string;
  userId: string;
  fullName: string;
  initials: string;
  group: GroupShort;
  program: ProgramShort;
  gpa?: number;
}

export interface InterestShort {
  id: string;
  label: string;
  parentLabel?: string;
}

export interface SlotsInfo {
  approved: number;
  filled: number;
  free: number;
}

export interface StageDto {
  id: string;
  type: StageType;
  orderIndex: number;
  startsAt: string;
  endsAt: string;
  status: StageStatus;
}

// §1 Auth

export interface RegisterRequest {
  email: string;
  password: string;
  firstName: string;
  lastName: string;
  middleName?: string;
}

export interface RegisterResponse {
  userId: string;
}

export interface VerifyEmailRequest {
  email: string;
  code: string;
}

export interface ResendCodeRequest {
  email: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface ForgotPasswordRequest {
  email: string;
}

export interface ResetPasswordRequest {
  email: string;
  code: string;
  newPassword: string;
}

// §2 Me

export interface UserRole {
  role: RoleType;
  profileId: string;
  isActive: boolean;
  verificationStatus?: VerificationStatus;
}

export interface MeResponse {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  middleName?: string;
  initials: string;
  status: AccountStatus;
  onboardingCompleted: boolean;
  roles: UserRole[];
  permissions: Permission[];
  student?: {
    studentId: string;
    group: GroupShort;
    program: ProgramShort;
    department?: DepartmentShort;
    studentCardNumber: string;
    gpa?: number;
  };
  supervisor?: {
    supervisorId: string;
    position: string;
    academicDegree?: string;
    academicTitle?: string;
    departments: DepartmentShort[];
    verificationStatus: VerificationStatus;
  };
  admin?: {
    scope?: { id: string; kind: 'FACULTY' | 'DEPARTMENT'; name: string };
  };
}

export interface ProfileResponse extends MeResponse {
  bio?: string;
  researchStatement?: string;
  contactLinks: string[];
  interests: InterestShort[];
  embeddingUpdatedAt?: string;
}

export interface StudentOnboardingRequest {
  groupId: string;
  studentCardNumber: string;
  interestIds: string[];
}

export interface SupervisorRoleRequest {
  departmentId: string;
  position: string;
  justification: string;
}

export interface SupervisorRoleRequestResponse {
  requestId: string;
}

export interface UpdateProfileRequest {
  bio?: string;
  researchStatement?: string;
  contactLinks: string[];
  position?: string;
  academicDegree?: string;
  academicTitle?: string;
}

export interface UpdateInterestsRequest {
  interestIds: string[];
}

export interface MySupervisorRequest {
  id: string;
  status: RequestStatus;
  department: DepartmentShort;
  position: string;
  submittedAt: string;
  reviewedAt?: string;
  reviewComment?: string;
}

// §3 Reference data

export interface ProgramDto extends ProgramShort {
  degreeLevel: DegreeLevel;
  durationYears: number;
  departments: DepartmentShort[];
}

export interface GroupDto extends GroupShort {
  studyYear: number;
  program: ProgramShort;
  department?: DepartmentShort;
}

// §4 Admin: structure

export interface DepartmentRequest {
  code: string;
  shortName: string;
  nameUa: string;
  nameEn: string;
  headName: string;
}

export interface AdminDepartment extends DepartmentRequest {
  id: string;
  supervisorCount: number;
  groupCount: number;
  isActive: boolean;
}

export interface SetActiveRequest {
  isActive: boolean;
}

export interface ProgramRequest {
  code: string;
  name: string;
  specialtyCode: string;
  degreeLevel: DegreeLevel;
  durationYears: number;
  departmentIds: string[];
}

export interface AdminProgram extends ProgramDto {
  specialtyCode: string;
  groupCount: number;
  isActive: boolean;
}

export interface CreateGroupRequest {
  code: string;
  programId: string;
  admissionYear: number;
  studyYear: number;
}

export interface AdminGroup extends GroupDto {
  admissionYear: number;
}

export interface AssignGroupDepartmentRequest {
  departmentId: string;
}

// §5 Admin: supervisor verification

export interface SupervisorRequestRow extends MySupervisorRequest {
  user: { id: string; fullName: string; initials: string; email: string };
  justification: string;
}

export interface SupervisorRequestsResponse {
  pendingCount: number;
  reviewedCount: number;
  items: SupervisorRequestRow[];
}

export interface RejectSupervisorRequest {
  reason: string;
}

// §6 Admin: GPA

export interface SetGpaRequest {
  gpa: number | null;
}

export interface GpaImportResponse {
  updated: number;
  skipped: { row: number; reason: string }[];
}

// §7 Campaigns

export interface CampaignSummary {
  id: string;
  title: string;
  workType: WorkType;
  academicYear: string;
  targetStudyYear: number;
  status: CampaignStatus;
}

export interface CampaignContext extends CampaignSummary {
  faculty: FacultyShort;
  stages: StageDto[];
  openStageTypes: StageType[];
}

export interface CampaignDetails extends CampaignContext {
  program: ProgramShort;
  maxPreferences: number;
  inviteLimitPerSupervisor: number;
  createdAt: string;
  organizer: PersonShort;
}

export interface CampaignRequest {
  title: string;
  workType: WorkType;
  academicYear: string;
  targetStudyYear: number;
  programId: string;
  maxPreferences: number;
  inviteLimitPerSupervisor: number;
}

export interface UpdateStagesRequest {
  stages: Pick<StageDto, 'type' | 'startsAt' | 'endsAt'>[];
}

export interface AdvanceStageResponse {
  closed: StageType[];
  opened: StageType;
}

export interface CampaignReadiness {
  totalStudents: number;
  assignedViaInvitation: number;
  assignedViaApplication: number;
  submittedPreferences: number;
  notSubmitted: number;
}

export interface CampaignQuota {
  quotaId: string;
  supervisor: SupervisorShort;
  requestedSlots: number;
  approvedSlots: number;
  filledSlots: number;
  hasPendingChange: boolean;
}

export interface ApproveQuotaRequest {
  approvedSlots: number;
}

export interface DashboardResponse {
  asOf: string;
  kpis: {
    students: number;
    viaInvitations: number;
    submitted: number;
    notSubmitted: number;
    freeSlots: number;
    totalSlots: number;
    verifiedSupervisors: number;
    stageClosesAt: string;
  };
  dailySubmissions: { date: string; count: number }[];
  demandBySupervisor: {
    supervisor: SupervisorShort;
    firstChoiceCount: number;
    freeSlots: number;
  }[];
  demandByDepartment: {
    department: DepartmentShort;
    firstChoiceCount: number;
    freeSlots: number;
  }[];
  listLengths: { length: number; students: number }[];
  attention: {
    level: AuditSeverity;
    title: string;
    subtitle: string;
    action: { kind: string; targetId?: string };
  }[];
}

export interface RemindUnsubmittedResponse {
  notified: number;
}

// §8 Supervisor catalog & search

export interface CatalogRow {
  supervisor: SupervisorShort;
  interests: InterestShort[];
  slots: SlotsInfo;
  inMyPreferences?: { rank: number };
}

export interface SupervisorDetails extends SupervisorShort {
  bio?: string;
  researchStatement?: string;
  interests: InterestShort[];
  contactLinks: string[];
}

export interface SemanticSearchRequest {
  query: string;
  onlyFree?: boolean;
}

export interface SemanticSearchRow extends CatalogRow {
  /** 0..1 */
  score: number;
  highlight: { pre: string; hit: string; post: string };
}

// §9 Supervisor quota

export interface MyQuotaResponse {
  quotaId: string;
  requestedSlots: number;
  approvedSlots: number;
  filledSlots: number;
  freeSlots: number;
  filledBy: PersonShort[];
  pendingChange?: { requestedSlots: number; submittedAt: string };
}

export interface RequestQuotaRequest {
  requestedSlots: number;
}

// §10 Invitations

export interface SentInvitation {
  id: string;
  student: StudentShort;
  message: string;
  status: InvitationStatus;
  sentAt: string;
  expiresAt: string;
  respondedAt?: string;
  declineReason?: string;
}

export interface SentInvitationsResponse {
  used: number;
  limit: number;
  items: SentInvitation[];
}

export interface ReceivedInvitation {
  id: string;
  supervisor: SupervisorShort;
  interests: InterestShort[];
  message: string;
  status: InvitationStatus;
  sentAt: string;
  expiresAt: string;
}

export interface SimilarStudent {
  student: StudentShort;
  interests: InterestShort[];
  score: number;
}

export interface SendInvitationRequest {
  studentId: string;
  message: string;
  expiresAt: string;
}

export interface DeclineInvitationRequest {
  reason?: string;
}

/** Response of accepting an invitation or application, and of a manual assignment. */
export interface AssignmentCreated {
  assignmentId: string;
}

// §11 Preferences

export interface PreferenceItem {
  rank: number;
  supervisor: SupervisorShort;
  slots: SlotsInfo;
  motivation?: string;
  status?: PreferenceItemStatus;
  decisionComment?: string;
  semanticScore?: number;
}

export interface PreferenceListResponse {
  id?: string;
  status: PreferenceListStatus;
  submittedAt?: string;
  updatedAt?: string;
  maxPreferences: number;
  closesAt: string;
  lockedReason?: 'ASSIGNED_VIA_INVITATION' | 'STAGE_CLOSED';
  items: PreferenceItem[];
}

/** The order of the items is their rank. */
export interface UpdatePreferencesRequest {
  items: { supervisorId: string; motivation?: string }[];
}

// §12 Applications review

export interface ApplicationRow {
  /** The preference item id. */
  id: string;
  student: StudentShort;
  interests: InterestShort[];
  motivation?: string;
  submittedAt: string;
  semanticScore?: number;
  status: PreferenceItemStatus;
  mutualInvitation: boolean;
}

export interface ApplicationsResponse {
  slots: SlotsInfo;
  filledBy: PersonShort[];
  items: ApplicationRow[];
}

export interface RejectApplicationRequest {
  comment?: string;
}

// §13 Assignments

export interface MyAssignment {
  id: string;
  supervisor: SupervisorShort;
  source: AssignmentSource;
  status: AssignmentStatus;
  assignedAt: string;
  matchedPreferenceRank?: number;
}

export interface MyStudent {
  assignmentId: string;
  student: StudentShort;
  source: AssignmentSource;
  assignedAt: string;
  topicStatus?: TopicStatus;
  documentStatus?: SignatureStatus;
}

export interface AdminAssignment {
  id: string;
  student: StudentShort;
  supervisor: SupervisorShort;
  source: AssignmentSource;
  status: AssignmentStatus;
  assignedAt: string;
}

export interface AdminAssignmentsResponse extends Paged<AdminAssignment> {
  unassignedStudents: StudentShort[];
}

export interface ManualAssignmentRequest {
  studentId: string;
  supervisorId: string;
  reason: string;
}

// §14 Activity

export interface ActivityItem {
  occurredAt: string;
  text: string;
  kind: string;
}

// §15 Topics

export interface TopicVersion {
  id: string;
  version: number;
  titleUa: string;
  titleEn: string;
  annotation: string;
  status: TopicStatus;
  proposedAt: string;
  reviewedAt?: string;
  reviewComment?: string;
}

export interface TopicsResponse {
  current?: TopicVersion;
  history: TopicVersion[];
}

export interface ProposeTopicRequest {
  titleUa: string;
  titleEn: string;
  annotation: string;
}

export interface ApproveTopicRequest {
  comment?: string;
}

/** Body of both `request-revision` and `reject`. */
export interface ReturnTopicRequest {
  comment: string;
}

// §16 Documents

export interface DocumentDto {
  id: string;
  type: DocumentType;
  format: FileFormat;
  fileName: string;
  sizeBytes: number;
  checksum: string;
  generatedAt: string;
  template: { name: string; version: number };
  signatureStatus: SignatureStatus;
}

export interface GenerateDocumentRequest {
  type: 'TOPIC_APPLICATION';
  format: FileFormat;
}

export interface SignDocumentRequest {
  /** Base64. */
  signature?: string;
}

// §17 Notifications

export interface NotificationDto {
  id: string;
  type: NotificationType;
  title: string;
  body?: string;
  link?: string;
  createdAt: string;
  readAt?: string;
}

export interface NotificationsResponse {
  unreadCount: number;
  items: NotificationDto[];
}

// §18 Audit log

export interface AuditRow {
  id: string;
  occurredAt: string;
  /** Absent when the system acted. */
  actor?: { id: string; fullName: string };
  actorRole?: RoleType;
  action: AuditAction;
  message: string;
  outcome: AuditOutcome;
  severity: AuditSeverity;
  entityType: string;
  entityId: string;
}

export interface AuditPage {
  items: AuditRow[];
  nextCursor?: string;
}

export interface AuditDetails extends AuditRow {
  changes: { fieldName: string; oldValue: string | null; newValue: string | null }[];
  correlationId: string;
  requestId: string;
  ipAddress: string;
  userAgent: string;
}
