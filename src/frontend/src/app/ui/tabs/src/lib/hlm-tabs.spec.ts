import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HlmTabsImports } from '../index';

@Component({
  imports: [HlmTabsImports],
  template: `
    <hlm-tabs tab="a" (tabActivated)="activated.push($event)">
      <hlm-tabs-list variant="line">
        <button hlmTabsTrigger="a">А</button>
        <button hlmTabsTrigger="b">Б</button>
        <button hlmTabsTrigger="c" disabled>В</button>
      </hlm-tabs-list>
      <div hlmTabsContent="a">Перша</div>
      <div hlmTabsContent="b"><ng-template hlmTabsContentLazy>Друга</ng-template></div>
      <div hlmTabsContent="c">Третя</div>
    </hlm-tabs>
  `,
})
class Host {
  readonly activated: string[] = [];
}

describe('HlmTabs', () => {
  let fixture: ComponentFixture<Host>;
  let tabs: HTMLButtonElement[];

  const selected = () => tabs.map((tab) => tab.getAttribute('aria-selected'));

  beforeEach(async () => {
    fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    tabs = [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')];
  });

  it('starts on the given tab and renders lazy content only when opened', async () => {
    const element = fixture.nativeElement as HTMLElement;
    expect(selected()).toEqual(['true', 'false', 'false']);
    expect(element.textContent).not.toContain('Друга');

    tabs[1].click();
    await fixture.whenStable();
    expect(selected()).toEqual(['false', 'true', 'false']);
    expect(element.textContent).toContain('Друга');
    expect(fixture.componentInstance.activated).toEqual(['b']);
  });

  it('does not open a disabled tab', async () => {
    tabs[2].click();
    await fixture.whenStable();
    expect(selected()).toEqual(['true', 'false', 'false']);
  });

  it('exposes the list variant', () => {
    const list = (fixture.nativeElement as HTMLElement).querySelector('hlm-tabs-list')!;
    expect(list.getAttribute('data-variant')).toBe('line');
    expect(list.classList).toContain('bg-transparent');
  });
});
