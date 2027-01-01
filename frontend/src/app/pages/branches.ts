import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../core/api';
import { Branch, OPERATION_LABELS, OperationType, WEEK_DAYS, Zone } from '../core/models';

const emptyForm = () => ({
  zoneId: null as number | null,
  code: '',
  name: '',
  address: '',
  operationType: 'Daytime' as OperationType,
  closedDay: 'Friday' as string | null,
});

@Component({
  imports: [FormsModule],
  template: `
    <h1 class="h4">Branches</h1>
    <form class="card card-body mb-3" #f="ngForm" (ngSubmit)="save()">
      <div class="row g-2 align-items-end">
        <div class="col-md-2">
          <label class="form-label">Operation</label>
          <select class="form-select" name="operationType" [(ngModel)]="form.operationType">
            @for (t of types; track t) { <option [value]="t">{{ labels[t] }}</option> }
          </select>
        </div>
        @if (form.operationType !== 'HeadOffice') {
          <div class="col-md-2">
            <label class="form-label">Zone</label>
            <select class="form-select" name="zoneId" required [(ngModel)]="form.zoneId">
              @for (z of zones(); track z.id) { <option [ngValue]="z.id">{{ z.name }}</option> }
            </select>
          </div>
        }
        <div class="col-md-1"><label class="form-label">Code</label><input class="form-control" name="code" required maxlength="20" [(ngModel)]="form.code" /></div>
        <div class="col-md-2"><label class="form-label">Name</label><input class="form-control" name="name" required maxlength="100" [(ngModel)]="form.name" /></div>
        <div class="col-md-2"><label class="form-label">Address</label><input class="form-control" name="address" maxlength="250" [(ngModel)]="form.address" /></div>
        @if (form.operationType !== 'TwentyFourSeven') {
          <div class="col-md-2">
            <label class="form-label">Weekly closing day</label>
            <select class="form-select" name="closedDay" required [(ngModel)]="form.closedDay">
              @for (d of days; track d) { <option [value]="d">{{ d }}</option> }
            </select>
          </div>
        }
        <div class="col-auto">
          <button class="btn btn-primary" [disabled]="f.invalid">{{ id ? 'Update' : 'Add' }}</button>
          @if (id) { <button type="button" class="btn btn-link" (click)="reset()">Cancel</button> }
        </div>
      </div>
    </form>

    <div class="table-responsive">
      <table class="table table-hover align-middle">
        <thead><tr><th>Code</th><th>Name</th><th>Zone</th><th>Hours</th><th>Closed</th><th>Executives</th><th>Labour</th><th></th></tr></thead>
        <tbody>
          @for (b of branches(); track b.id) {
            <tr>
              <td>{{ b.code }}</td><td>{{ b.name }}</td><td>{{ b.zoneName ?? '—' }}</td>
              <td>{{ labels[b.operationType] }}</td><td>{{ b.closedDay ?? 'Never' }}</td>
              <td [class.text-danger]="b.executives < b.requiredExecutives">
                {{ b.executives }}@if (b.requiredExecutives) { <small class="text-muted"> / min {{ b.requiredExecutives }}</small> }
              </td>
              <td [class.text-danger]="b.labours < b.requiredLabours">
                {{ b.labours }}@if (b.requiredLabours) { <small class="text-muted"> / min {{ b.requiredLabours }}</small> }
              </td>
              <td class="text-end text-nowrap">
                <button class="btn btn-sm btn-outline-primary me-1" (click)="edit(b)">Edit</button>
                <button class="btn btn-sm btn-outline-danger" (click)="remove(b)">Delete</button>
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
})
export class BranchesPage {
  private readonly api = inject(Api);
  protected readonly labels = OPERATION_LABELS;
  protected readonly types = Object.keys(OPERATION_LABELS) as OperationType[];
  protected readonly days = WEEK_DAYS;
  protected readonly branches = signal<Branch[]>([]);
  protected readonly zones = signal<Zone[]>([]);
  protected id: number | null = null;
  protected form = emptyForm();

  constructor() {
    this.api.zones().subscribe((z) => this.zones.set(z));
    this.load();
  }

  protected edit(b: Branch) {
    this.id = b.id;
    this.form = {
      zoneId: b.zoneId,
      code: b.code,
      name: b.name,
      address: b.address ?? '',
      operationType: b.operationType,
      closedDay: b.closedDay ?? 'Friday',
    };
  }

  protected reset() {
    this.id = null;
    this.form = emptyForm();
  }

  protected save() {
    const body = { ...this.form, closedDay: this.form.operationType === 'TwentyFourSeven' ? null : this.form.closedDay };
    this.api.saveBranch(this.id, body).subscribe(() => {
      this.reset();
      this.load();
    });
  }

  protected remove(b: Branch) {
    if (confirm(`Delete ${b.name}?`)) this.api.deleteBranch(b.id).subscribe(() => this.load());
  }

  private load() {
    this.api.branches().subscribe((b) => this.branches.set(b));
  }
}
