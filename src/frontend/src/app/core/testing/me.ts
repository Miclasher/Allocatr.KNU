import { MeResponse } from '../api/models';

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
