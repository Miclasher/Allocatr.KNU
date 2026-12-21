import { MeResponse, Permission, RoleType } from '../api/models';

/** A `/api/me` response for specs: an onboarded student. */
export function fakeMe(overrides: Partial<MeResponse> = {}): MeResponse {
  return {
    id: 'user-1',
    email: 'student@student.knu.ua',
    firstName: 'Тарас',
    lastName: 'Бондар',
    initials: 'ТБ',
    status: 'ACTIVE',
    onboardingCompleted: true,
    roles: [{ role: 'STUDENT', profileId: 'profile-1', isActive: true }],
    permissions: ['profile:manage', 'catalog:read', 'student:preferences'],
    ...overrides,
  };
}

/** Every permission of each role; an admin may have only some of them. */
export const rolePermissions: Readonly<Record<RoleType, Permission[]>> = {
  STUDENT: ['student:preferences', 'student:invitations', 'student:topics'],
  SUPERVISOR: [
    'supervisor:quota',
    'supervisor:invitations',
    'supervisor:applications',
    'supervisor:topics',
  ],
  ADMIN: [
    'campaigns:manage',
    'structure:manage',
    'supervisors:verify',
    'allocation:correct',
    'gpa:manage',
    'audit:read',
  ],
};

/** A user who has the roles with all their permissions. */
export function fakeMeWithRoles(...roles: RoleType[]): MeResponse {
  return fakeMe({
    roles: roles.map((role) => ({ role, profileId: role, isActive: true })),
    permissions: [
      'profile:manage',
      'catalog:read',
      ...roles.flatMap((role) => rolePermissions[role]),
    ],
  });
}
