import { Component, input } from '@angular/core';
import { Status, label } from './models';

@Component({ selector: 'app-status', template: '<span class="status" [class]="\'status status-\' + status()"><i></i>{{ label(status()) }}</span>' })
export class StatusBadge { readonly status = input.required<Status>(); readonly label = label; }
