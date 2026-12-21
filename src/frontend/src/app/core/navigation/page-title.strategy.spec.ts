import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Title } from '@angular/platform-browser';
import { Router, TitleStrategy, provideRouter } from '@angular/router';
import { PageTitleStrategy } from './page-title.strategy';

@Component({ template: '' })
class Page {}

describe('PageTitleStrategy', () => {
  it.each([
    ['/titled', 'Пріоритети · AllocatR.KNU'],
    ['/untitled', 'AllocatR.KNU'],
  ])('sets the title of %s', async (url, expected) => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'titled', title: 'Пріоритети', component: Page },
          { path: 'untitled', component: Page },
        ]),
        { provide: TitleStrategy, useClass: PageTitleStrategy },
      ],
    });
    await TestBed.inject(Router).navigateByUrl(url);
    expect(TestBed.inject(Title).getTitle()).toBe(expected);
  });
});
