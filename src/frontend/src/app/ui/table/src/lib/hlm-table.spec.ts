import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HlmTableImports } from '../index';

@Component({
  imports: [HlmTableImports],
  template: `
    <div hlmTableContainer>
      <table hlmTable>
        <caption hlmCaption>
          Керівники
        </caption>
        <thead hlmTHead>
          <tr hlmTr>
            <th hlmTh>Імʼя</th>
          </tr>
        </thead>
        <tbody hlmTBody>
          <tr hlmTr>
            <td hlmTd>Ірина Савчук</td>
          </tr>
        </tbody>
        <tfoot hlmTFoot>
          <tr hlmTr>
            <td hlmTd>Разом: 1</td>
          </tr>
        </tfoot>
      </table>
    </div>
  `,
})
class Host {}

describe('HlmTable', () => {
  it.each([
    ['div', 'table-container', 'overflow-x-auto'],
    ['table', 'table', 'w-full'],
    ['caption', 'table-caption', 'text-muted-foreground'],
    ['thead', 'table-header', '[&_tr]:border-b'],
    ['tbody', 'table-body', '[&_tr:last-child]:border-0'],
    ['tfoot', 'table-footer', 'border-t'],
    ['tr', 'table-row', 'border-b'],
    ['th', 'table-head', 'font-medium'],
    ['td', 'table-cell', 'align-middle'],
  ])('styles <%s> as %s', async (tag, slot, expected) => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const element = (fixture.nativeElement as HTMLElement).querySelector(tag)!;
    expect(element.getAttribute('data-slot')).toBe(slot);
    expect(element.classList).toContain(expected);
  });
});
