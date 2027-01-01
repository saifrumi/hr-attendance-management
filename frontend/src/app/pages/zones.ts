import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../core/api';
import { Zone } from '../core/models';

@Component({
  imports: [FormsModule],
  template: `
    <h1 class="h4">Zones</h1>
    <form class="row g-2 mb-3" #f="ngForm" (ngSubmit)="save()">
      <div class="col-md-2"><input class="form-control" name="code" placeholder="Code" maxlength="20" required [(ngModel)]="form.code" /></div>
      <div class="col-md-4"><input class="form-control" name="name" placeholder="Zone name" maxlength="100" required [(ngModel)]="form.name" /></div>
      <div class="col-auto">
        <button class="btn btn-primary" [disabled]="f.invalid">{{ id ? 'Update' : 'Add' }}</button>
        @if (id) { <button type="button" class="btn btn-link" (click)="reset()">Cancel</button> }
      </div>
    </form>
    <table class="table table-hover align-middle">
      <thead><tr><th>Code</th><th>Name</th><th>Branches</th><th></th></tr></thead>
      <tbody>
        @for (z of zones(); track z.id) {
          <tr>
            <td>{{ z.code }}</td><td>{{ z.name }}</td><td>{{ z.branchCount }}</td>
            <td class="text-end">
              <button class="btn btn-sm btn-outline-primary me-1" (click)="edit(z)">Edit</button>
              <button class="btn btn-sm btn-outline-danger" [disabled]="z.branchCount > 0" (click)="remove(z)">Delete</button>
            </td>
          </tr>
        }
      </tbody>
    </table>
  `,
})
export class ZonesPage {
  private readonly api = inject(Api);
  protected readonly zones = signal<Zone[]>([]);
  protected id: number | null = null;
  protected form = { code: '', name: '' };

  constructor() {
    this.load();
  }

  protected edit(zone: Zone) {
    this.id = zone.id;
    this.form = { code: zone.code, name: zone.name };
  }

  protected reset() {
    this.id = null;
    this.form = { code: '', name: '' };
  }

  protected save() {
    this.api.saveZone(this.id, this.form).subscribe(() => {
      this.reset();
      this.load();
    });
  }

  protected remove(zone: Zone) {
    if (confirm(`Delete ${zone.name}?`)) this.api.deleteZone(zone.id).subscribe(() => this.load());
  }

  private load() {
    this.api.zones().subscribe((zones) => this.zones.set(zones));
  }
}
