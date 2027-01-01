import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../core/api';
import { Branch, CoverageGap, Employee, RosterEntry, Shift, isoDate } from '../core/models';
import { Notify } from '../core/notify';

@Component({
  imports: [FormsModule, DatePipe],
  template: `
    <h1 class="h4">Duty roster</h1>
    <div class="row g-2 align-items-end mb-3">
      <div class="col-md-3">
        <label class="form-label">Branch</label>
        <select class="form-select" [ngModel]="branchId()" (ngModelChange)="selectBranch($event)">
          @for (b of branches(); track b.id) { <option [ngValue]="b.id">{{ b.code }} – {{ b.name }}</option> }
        </select>
      </div>
      <div class="col-md-2"><label class="form-label">From</label><input type="date" class="form-control" [(ngModel)]="from" (change)="load()" /></div>
      <div class="col-md-1"><label class="form-label">Days</label><input type="number" min="1" max="31" class="form-control" [(ngModel)]="days" (change)="load()" /></div>
      <div class="col-auto">
        <button class="btn btn-primary" [disabled]="!branchId()" (click)="generate()">
          <i class="bi bi-magic me-1"></i>Generate roster
        </button>
      </div>
    </div>

    @if (gaps().length) {
      <div class="alert alert-warning">
        <strong>{{ gaps().length }} coverage gap(s).</strong> Add staff or assign shifts manually.
        <ul class="mb-0 small">
          @for (g of gaps().slice(0, 10); track $index) {
            <li>No {{ g.employeeType }} on {{ g.date }}, {{ g.from | date: 'HH:mm' }} – {{ g.to | date: 'HH:mm' }}</li>
          }
        </ul>
      </div>
    }

    <form class="row g-2 mb-3" #f="ngForm" (ngSubmit)="add()">
      <div class="col-md-3">
        <select class="form-select" name="employeeId" aria-label="Employee" required [(ngModel)]="manual.employeeId" (ngModelChange)="manual.shiftId = null">
          <option [ngValue]="null" disabled>Employee…</option>
          @for (e of employees(); track e.id) { <option [ngValue]="e.id">{{ e.code }} – {{ e.fullName }}</option> }
        </select>
      </div>
      <div class="col-md-2">
        <select class="form-select" name="shiftId" aria-label="Shift" required [(ngModel)]="manual.shiftId">
          <option [ngValue]="null" disabled>Shift…</option>
          @for (s of shiftsFor(manual.employeeId); track s.id) { <option [ngValue]="s.id">{{ s.name }} ({{ s.startTime.slice(0, 5) }}, {{ s.durationHours }}h)</option> }
        </select>
      </div>
      <div class="col-md-2"><input type="date" class="form-control" name="workDate" aria-label="Date" required [(ngModel)]="manual.workDate" /></div>
      <div class="col-auto"><button class="btn btn-outline-primary" [disabled]="f.invalid">Assign</button></div>
    </form>

    @if (entries().length) {
      <div class="table-responsive">
        <table class="table table-bordered table-sm align-top">
          <thead>
            <tr>
              <th>Employee</th>
              @for (d of dates(); track d) { <th class="text-center">{{ d | date: 'EEE d MMM' }}</th> }
            </tr>
          </thead>
          <tbody>
            @for (row of rows(); track row.employee.id) {
              <tr>
                <th class="fw-normal text-nowrap">
                  {{ row.employee.fullName }}
                  <span class="badge" [class]="row.employee.type === 'Executive' ? 'text-bg-primary' : 'text-bg-warning'">{{ row.employee.type }}</span>
                </th>
                @for (cell of row.cells; track $index) {
                  <td class="text-center small">
                    @if (cell) {
                      <div class="fw-semibold">{{ cell.shiftName }}</div>
                      <div class="text-nowrap">{{ cell.startAt | date: 'HH:mm' }}–{{ cell.endAt | date: 'HH:mm' }}</div>
                      <button class="btn btn-link btn-sm text-danger p-0" (click)="remove(cell)" aria-label="Remove shift"><i class="bi bi-x-circle"></i></button>
                    } @else {
                      <span class="text-muted">Off</span>
                    }
                  </td>
                }
              </tr>
            }
          </tbody>
        </table>
      </div>
    } @else {
      <p class="text-muted">No shifts rostered for this period.</p>
    }
  `,
})
export class RosterPage {
  private readonly api = inject(Api);
  private readonly notify = inject(Notify);
  protected readonly branches = signal<Branch[]>([]);
  protected readonly branchId = signal<number | null>(null);
  protected readonly employees = signal<Employee[]>([]);
  protected readonly shifts = signal<Shift[]>([]);
  protected readonly entries = signal<RosterEntry[]>([]);
  protected readonly gaps = signal<CoverageGap[]>([]);
  protected readonly dates = signal<string[]>([]);
  protected readonly rows = computed(() =>
    this.employees().map((employee) => ({
      employee,
      cells: this.dates().map((date) => this.entries().find((r) => r.employeeId === employee.id && r.workDate === date)),
    })),
  );

  protected from = isoDate();
  protected days = 7;
  protected manual = { employeeId: null as number | null, shiftId: null as number | null, workDate: isoDate() };

  constructor() {
    this.api.shifts().subscribe((s) => this.shifts.set(s));
    this.api.branches().subscribe((branches) => {
      this.branches.set(branches);
      if (branches.length) this.selectBranch((branches.find((b) => b.operationType !== 'HeadOffice') ?? branches[0]).id);
    });
  }

  protected selectBranch(id: number) {
    this.branchId.set(id);
    this.manual.employeeId = this.manual.shiftId = null;
    this.api.employees(id).subscribe((e) => this.employees.set(e.filter((x) => x.isActive)));
    this.load();
  }

  protected shiftsFor(employeeId: number | null) {
    const employee = this.employees().find((e) => e.id === employeeId);
    const branch = this.branches().find((b) => b.id === this.branchId());
    return this.shifts().filter((s) => s.employeeType === employee?.type && s.operationType === branch?.operationType);
  }

  protected load() {
    const id = this.branchId();
    if (!id || !this.from || this.days < 1 || this.days > 31) return;

    const start = new Date(`${this.from}T00:00:00`);
    const dates = Array.from({ length: this.days }, (_, i) => {
      const d = new Date(start);
      d.setDate(d.getDate() + i);
      return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
    });
    const to = dates[dates.length - 1];
    this.dates.set(dates);
    this.api.roster(id, this.from, to).subscribe((r) => this.entries.set(r));
    this.api.coverage(id, this.from, to).subscribe((g) => this.gaps.set(g));
  }

  protected generate() {
    this.api.generateRoster(this.branchId()!, this.from, this.days).subscribe((gaps) => {
      this.notify.success(gaps.length ? 'Roster generated with gaps.' : 'Roster generated with full coverage.');
      this.load();
    });
  }

  protected add() {
    this.api.addRoster(this.manual.employeeId!, this.manual.shiftId!, this.manual.workDate).subscribe(() => this.load());
  }

  protected remove(entry: RosterEntry) {
    this.api.deleteRoster(entry.id).subscribe(() => this.load());
  }
}
