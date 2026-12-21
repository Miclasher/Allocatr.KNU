import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { CampaignContext, MeResponse } from '../api/models';
import { AuthService } from '../auth/auth.service';
import { fakeMe } from '../testing/me';
import { CampaignContextService } from './campaign-context.service';

const campaign = (id: string): CampaignContext => ({
  id,
  title: 'Бакалаврські роботи 2026/27',
  workType: 'BACHELOR_THESIS',
  academicYear: '2026/27',
  targetStudyYear: 4,
  status: 'ACTIVE',
  stages: [],
  openStageTypes: [],
});

describe('CampaignContextService', () => {
  const me = signal<MeResponse | null>(null);
  let service: CampaignContextService;
  let http: HttpTestingController;

  beforeEach(() => {
    me.set(fakeMe());
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { me } },
      ],
    });
    service = TestBed.inject(CampaignContextService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    localStorage.clear();
  });

  it('loads the current campaign', () => {
    expect(service.current()).toBeUndefined();
    service.load().subscribe();
    http.expectOne('/api/campaigns/current').flush(campaign('c1'));
    expect(service.current()).toEqual(campaign('c1'));
  });

  it('is null when there is no campaign (204)', () => {
    service.load().subscribe();
    http.expectOne('/api/campaigns/current').flush(null, { status: 204, statusText: 'No Content' });
    expect(service.current()).toBeNull();
  });

  it('remembers the selected campaign and sends its id', () => {
    service.select('c2').subscribe();
    http.expectOne('/api/campaigns/current?campaignId=c2').flush(campaign('c2'));
    expect(service.current()?.id).toBe('c2');
    expect(localStorage.getItem('campaignId')).toBe('c2');
  });

  it('keeps the latest selection when responses arrive out of order', () => {
    service.select('c1').subscribe();
    service.select('c2').subscribe();
    http.expectOne('/api/campaigns/current?campaignId=c2').flush(campaign('c2'));
    http.expectOne('/api/campaigns/current?campaignId=c1').flush(campaign('c1'));
    expect(service.current()?.id).toBe('c2');
  });

  it('forgets the campaign when the user changes, but not when the same user is refetched', () => {
    service.load().subscribe();
    http.expectOne('/api/campaigns/current').flush(campaign('c1'));

    me.set(fakeMe({ firstName: 'Олег' }));
    expect(service.current()?.id).toBe('c1');

    me.set(null);
    expect(service.current()).toBeUndefined();
  });

  it('ignores a response for the previous user', () => {
    service.load().subscribe();
    me.set(fakeMe({ id: 'user-2' }));
    http.expectOne('/api/campaigns/current').flush(campaign('c1'));
    expect(service.current()).toBeUndefined();
  });

  it("doesn't keep the previous campaign when switching fails, and can retry", async () => {
    service.select('c1').subscribe();
    http.expectOne('/api/campaigns/current?campaignId=c1').flush(campaign('c1'));

    const failed = firstValueFrom(service.select('c2'));
    http
      .expectOne('/api/campaigns/current?campaignId=c2')
      .flush(null, { status: 500, statusText: 'Error' });
    await expect(failed).rejects.toMatchObject({ status: 500 });
    expect(service.current()).toBeUndefined();

    service.load().subscribe();
    http.expectOne('/api/campaigns/current?campaignId=c2').flush(campaign('c2'));
    expect(service.current()?.id).toBe('c2');
  });

  it('passes on failures', async () => {
    const result = firstValueFrom(service.load());
    http.expectOne('/api/campaigns/current').flush(null, { status: 500, statusText: 'Error' });
    await expect(result).rejects.toMatchObject({ status: 500 });
    expect(service.current()).toBeUndefined();
  });
});
