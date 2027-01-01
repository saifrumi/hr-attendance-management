import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../core/api';
import { Branch, Employee, EmployeeType, WEEK_DAYS, isoDate } from '../core/models';
import { Notify } from '../core/notify';

const emptyForm = () => ({
  branchId: null as number | null,
  code: '',
  fullName: '',
  phone: '',
  type: 'Executive' as EmployeeType,
  weeklyOffDay: 'Friday',
  joinDate: isoDate(),
  isActive: true,
  password: '',
});

@Component({
  imports: [FormsModule],
  template: `
    <h1 class="h4">Employees</h1>
    <form class="card card-body mb-3" #f="ngForm" (ngSubmit)="save()">
      <div class="row g-2 align-items-end">
        <div class="col-md-2">
          <label class="form-label">Branch</label>
          <select class="form-select" name="branchId" required [(ngModel)]="form.branchId">
            @for (b of branches(); track b.id) { <option [ngValue]="b.id">{{ b.code }} – {{ b.name }}</option> }
          </select>
        </div>
        <div class="col-md-1"><label class="form-label">Code</label><input class="form-control" name="code" required maxlength="20" [(ngModel)]="form.code" /></div>
        <div class="col-md-2"><label class="form-label">Full name</label><input class="form-control" name="fullName" required maxlength="150" [(ngModel)]="form.fullName" /></div>
        <div class="col-md-2"><label class="form-label">Phone</label><input class="form-control" name="phone" maxlength="30" [(ngModel)]="form.phone" /></div>
        <div class="col-md-2">
          <label class="form-label">Type</label>
          <select class="form-select" name="type" [(ngModel)]="form.type">
            <option value="Executive">Executive (8h)</option>
            <option value="Labour">Labour (12h)</option>
          </select>
        </div>
        <div class="col-md-2">
          <label class="form-label">Default weekly off</label>
          <select class="form-select" name="weeklyOffDay" [(ngModel)]="form.weeklyOffDay" [disabled]="!!closedDay()">
            @for (d of days; track d) { <option [value]="d">{{ d }}</option> }
          </select>
          @if (closedDay(); as day) { <div class="form-text">Branch closes on {{ day }}</div> }
        </div>
        <div class="col-md-2"><label class="form-label">Join date</label><input class="form-control" type="date" name="joinDate" required [(ngModel)]="form.joinDate" /></div>
        <div class="col-md-2">
          <label class="form-label">Login password</label>
          <input class="form-control" type="password" name="password" minlength="8" autocomplete="new-password"
                 [placeholder]="id ? 'unchanged' : 'optional'" [(ngModel)]="form.password" />
        </div>
        <div class="col-auto form-check mb-2 ms-2">
          <input class="form-check-input" type="checkbox" id="isActive" name="isActive" [(ngModel)]="form.isActive" />
          <label class="form-check-label" for="isActive">Active</label>
        </div>
        <div class="col-auto">
          <button class="btn btn-primary" [disabled]="f.invalid">{{ id ? 'Update' : 'Add' }}</button>
          @if (id) { <button type="button" class="btn btn-link" (click)="reset()">Cancel</button> }
        </div>
      </div>
    </form>

    <input class="form-control mb-2 w-auto" placeholder="Search name, code, branch" aria-label="Search"
           [value]="search()" (input)="search.set($any($event.target).value)" />
    <div class="table-responsive">
      <table class="table table-hover align-middle">
        <thead><tr><th>Code</th><th>Name</th><th>Branch</th><th>Type</th><th>Hours/day</th><th>Default off</th><th>Status</th><th></th></tr></thead>
        <tbody>
          @for (e of filtered(); track e.id) {
            <tr [class.text-muted]="!e.isActive">
              <td>{{ e.code }}</td><td>{{ e.fullName }}</td><td>{{ e.branchName }}</td><td>{{ e.type }}</td>
              <td>{{ e.dailyHours }}</td><td>{{ e.weeklyOffDay }}</td><td>{{ e.isActive ? 'Active' : 'Inactive' }}</td>
              <td class="text-end"><button class="btn btn-sm btn-outline-primary" (click)="edit(e)">Edit</button></td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
})
export class EmployeesPage {
  private readonly api = inject(Api);
  private readonly notify = inject(Notify);
  protected readonly days = WEEK_DAYS;
  protected readonly branches = signal<Branch[]>([]);
  protected readonly employees = signal<Employee[]>([]);
  protected readonly search = signal('');
  protected readonly filtered = computed(() => {
    const term = this.search().toLowerCase();
    return this.employees().filter((e) => `${e.code} ${e.fullName} ${e.branchName}`.toLowerCase().includes(term));
  });
  protected id: number | null = null;
  protected form = emptyForm();

  constructor() {
    this.api.branches().subscribe((b) => this.branches.set(b));
    this.load();
  }

  protected closedDay() {
    return this.branches().find((b) => b.id === this.form.branchId)?.closedDay;
  }

  protected edit(e: Employee) {
    this.id = e.id;
    this.form = { ...emptyForm(), ...e, phone: e.phone ?? '', password: '' };
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  protected reset() {
    this.id = null;
    this.form = emptyForm();
  }

  protected save() {
    const body = { ...this.form, password: this.form.password || null };
    this.api.saveEmployee(this.id, body).subscribe(() => {
      this.notify.success('Employee saved.');
      this.reset();
      this.load();
    });
  }

  private load() {
    this.api.employees().subscribe((e) => this.employees.set(e));
  }
}
