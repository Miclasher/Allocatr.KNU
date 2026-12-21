import { CampaignContext, StageDto } from '../api/models';

/** A `/api/campaigns/current` response for specs, without stages. */
export function fakeCampaign(overrides: Partial<CampaignContext> = {}): CampaignContext {
  return {
    id: 'campaign-1',
    title: 'Бакалаврські роботи 2026/27',
    workType: 'BACHELOR_THESIS',
    academicYear: '2026/27',
    targetStudyYear: 4,
    status: 'ACTIVE',
    faculty: { id: 'faculty-1', code: 'TEST', shortName: 'ТФ', nameUa: 'Тестовий факультет' },
    stages: [],
    openStageTypes: [],
    ...overrides,
  };
}

/** An open stage from 1 to 25 November 2026, Kyiv time. */
export function fakeStage(overrides: Partial<StageDto> = {}): StageDto {
  return {
    id: 'stage-1',
    type: 'PRIORITY_SUBMISSION',
    orderIndex: 0,
    startsAt: '2026-10-31T22:00:00Z',
    endsAt: '2026-11-25T21:59:00Z',
    status: 'OPEN',
    ...overrides,
  };
}
