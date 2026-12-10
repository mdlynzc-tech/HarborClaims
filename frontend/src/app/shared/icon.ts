import { Component, input } from '@angular/core';
@Component({ selector: 'app-icon', template: '<svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path [attr.d]="path()" /></svg>' })
export class Icon {
  readonly name = input('grid');
  path(): string { return ({ grid: 'M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z', file: 'M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M8 13h8 M8 17h5', plus: 'M12 5v14 M5 12h14', chart: 'M4 20h16 M7 16V9 M12 16V4 M17 16v-5', inbox: 'M4 4h16l2 12v4H2v-4z M2 16h6l2 3h4l2-3h6', audit: 'M8 4H5v16h14V4h-3 M9 2h6v4H9z M8 11h8 M8 15h8', logout: 'M9 4H4v16h5 M13 8l4 4-4 4 M8 12h13', shield: 'M12 3l8 3v6c0 5-8 9-8 9s-8-4-8-9V6z M8 12l3 3 5-6' } as Record<string, string>)[this.name()] || ''; }
}
