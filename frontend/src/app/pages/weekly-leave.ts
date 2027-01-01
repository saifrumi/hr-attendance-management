import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { Api } from '../core/api';
import { Branch, CoverageGap, EmployeeType, Shift, WeeklyLeaveRow, WeeklyLeaveSheet, isoDate } from '../core/models';
import { Notify } from '../core/notify';

function addDays(date: string, days: number): string {
  const d = new Date(`${date}T00:00:00`);
  d.setDate(d.getDate() + days);
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

@Component({
  imports: [DatePipe],
  template: `
    <h1 class="h4">Weekly leave</h1>
    <div class="row g-2 align-items-end mb-3">
      <div class="col-md-3">
        <label class="form-label" for="branch">Branch</label>
        <select id="branch" class="form-select" (change)="selectBranch(+$any($event.target).value)">
          @for (b of branches(); track b.id) { <option [value]="b.id" [selected]="b.id === branchId()">{{ b.code }} – {{ b.name }}</option> }
        </select>
      </div>
      <div class="col-auto">
        <label class="form-label" for="week">Week of</label>
        <div class="input-group">
          <button class="btn btn-outline-secondary" aria-label="Previous week" (click)="showWeek(-7)"><i class="bi bi-chevron-left"></i></button>
          <input id="week" type="date" class="form-control" [value]="week()" (change)="setWeek($any($event.target).value)" />
          <button class="btn btn-outline-secondary" aria-label="Next week" (click)="showWeek(7)"><i class="bi bi-chevron-right"></i></button>
        </div>
      </div>
      <div class="col-auto">
        <button class="btn btn-primary" [disabled]="!changes().length && !unconfirmed().length" (click)="save()">
          <i class="bi bi-check2 me-1"></i>Save week
        </button>
      </div>
    </div>

    @if (gaps().length) {
      <div class="alert alert-warning">
        <strong>The roster has {{ gaps().length }} coverage gap(s).</strong> Choose other leave days or add staff.
        <ul class="mb-0 small">
          @for (g of gaps().slice(0, 10); track $index) {
            <li>No {{ g.employeeType }} on {{ g.date }}, {{ g.from | date: 'HH:mm' }} – {{ g.to | date: 'HH:mm' }}</li>
          }
        </ul>
      </div>
    }

    @if (sheet(); as sheet) {
      <div class="table-responsive">
        <table class="table table-bordered table-sm table-hover align-middle text-center">
          <thead class="table-light">
            <tr>
              <th class="text-start">Employee</th>
              @for (d of days(); track d) { <th [class.table-primary]="d === sheet.today">{{ d | date: 'EEE d MMM' }}</th> }
            </tr>
          </thead>
          <tbody>
            @for (row of sheet.rows; track row.employeeId) {
              <tr>
                <th class="text-start fw-normal text-nowrap">
                  {{ row.employeeCode }} – {{ row.employeeName }}
                  <span class="badge" [class]="row.employeeType === 'Executive' ? 'text-bg-primary' : 'text-bg-warning'">{{ row.employeeType }}</span>
                  @if (!row.isDefined) { <span class="badge text-bg-light border">default</span> }
                </th>
                @for (d of days(); track d) {
                  <td [class.table-success]="leaveDate(row) === d">
                    <input type="radio" class="form-check-input" [name]="'leave-' + row.employeeId"
                      [attr.aria-label]="row.employeeCode + ' leave on ' + d"
                      [checked]="leaveDate(row) === d" [disabled]="isDisabled(row, d)" (change)="pick(row, d)" />
                    @if (row.approvedLeaveDates.includes(d)) { <div class="small text-muted">On leave</div> }
                  </td>
                }
              </tr>
            } @empty {
              <tr><td colspan="8" class="text-muted">No active employees in this branch.</td></tr>
            }
          </tbody>
          <tfoot class="table-light">
            @for (total of totals(); track total.type) {
              <tr>
                <th class="text-start">{{ total.type }}s working</th>
                @for (cell of total.cells; track $index) {
                  <td [class.table-danger]="cell.short" class="fw-semibold">{{ cell.count ?? 'Closed' }}</td>
                }
              </tr>
            }
          </tfoot>
        </table>
      </div>
      <p class="small text-muted">
        Green is the weekly leave. Red means fewer people than shifts. Saving rebuilds this week's shifts that have not started.
        @if (closedDay()) { This branch closes on {{ closedDay() }}, which is everyone's weekly leave. }
      </p>
    }
  `,
})
export class WeeklyLeavePage {
  private readonly api = inject(Api);
  private readonly notify = inject(Notify);
  protected readonly branches = signal<Branch[]>([]);
  protected readonly branchId = signal<number | null>(null);
  protected readonly shifts = signal<Shift[]>([]);
  protected readonly week = signal(isoDate());
  protected readonly sheet = signal<WeeklyLeaveSheet | null>(null);
  protected readonly picks = signal<Record<number, string>>({});
  protected readonly gaps = signal<CoverageGap[]>([]);

  protected readonly days = computed(() => {
    const start = this.sheet()?.weekStart;
    return start ? Array.from({ length: 7 }, (_, i) => addDays(start, i)) : [];
  });
  private readonly branch = computed(() => this.branches().find((b) => b.id === this.branchId()));
  protected readonly closedDay = computed(() => this.branch()?.closedDay);
  protected readonly changes = computed(() =>
    (this.sheet()?.rows ?? []).filter((r) => this.leaveDate(r) !== r.leaveDate),
  );
  /** Rows still on the default day, which saving confirms for this week. */
  protected readonly unconfirmed = computed(() => (this.sheet()?.rows ?? []).filter((r) => !r.isDefined && !r.isLocked));
  protected readonly totals = computed(() => {
    const rows = this.sheet()?.rows ?? [];
    return (['Executive', 'Labour'] as EmployeeType[])
      .filter((type) => rows.some((r) => r.employeeType === type))
      .map((type) => {
        const needed = this.shifts().filter((s) => s.employeeType === type && s.operationType === this.branch()?.operationType).length;
        const cells = this.days().map((day) => {
          const weekday = new Date(`${day}T00:00:00`).toLocaleDateString('en-US', { weekday: 'long' });
          if (weekday === this.closedDay()) return { count: null, short: false };
          const count = rows.filter(
            (r) => r.employeeType === type && this.leaveDate(r) !== day && !r.approvedLeaveDates.includes(day),
          ).length;
          return { count, short: this.branch()?.operationType !== 'HeadOffice' && count < needed };
        });
        return { type, cells };
      });
  });

  constructor() {
    this.api.shifts().subscribe((s) => this.shifts.set(s));
    this.api.branches().subscribe((branches) => {
      this.branches.set(branches);
      if (branches.length) this.selectBranch((branches.find((b) => b.operationType !== 'HeadOffice') ?? branches[0]).id);
    });
  }

  protected selectBranch(id: number) {
    this.branchId.set(id);
    this.load();
  }

  protected setWeek(date: string) {
    if (!date) return;
    this.week.set(date);
    this.load();
  }

  protected showWeek(offset: number) {
    this.setWeek(addDays(this.sheet()?.weekStart ?? this.week(), offset));
  }

  protected leaveDate(row: WeeklyLeaveRow) {
    return this.picks()[row.employeeId] ?? row.leaveDate;
  }

  protected isDisabled(row: WeeklyLeaveRow, day: string) {
    return row.isLocked || day < this.sheet()!.today || row.attendedDates.includes(day);
  }

  protected pick(row: WeeklyLeaveRow, day: string) {
    this.picks.update((p) => ({ ...p, [row.employeeId]: day }));
  }

  protected save() {
    const sheet = this.sheet()!;
    const rows = new Set([...this.changes(), ...this.unconfirmed()]);
    const items = [...rows].map((r) => ({ employeeId: r.employeeId, leaveDate: this.leaveDate(r) }));
    this.api.saveWeeklyLeaves(this.branchId()!, sheet.weekStart, items).subscribe((result) => {
      this.notify.success(result.rosterUpdated ? 'Weekly leave saved and roster updated.' : 'Weekly leave saved.');
      this.load(result.gaps);
    });
  }

  private load(gaps: CoverageGap[] = []) {
    const id = this.branchId();
    if (!id) return;
    this.sheet.set(null);
    this.picks.set({});
    this.gaps.set(gaps);
    this.api.weeklyLeaves(id, this.week()).subscribe((sheet) => {
      // Ignore a slow response for a branch that is no longer selected.
      if (id !== this.branchId()) return;
      this.week.set(sheet.weekStart);
      this.sheet.set(sheet);
    });
  }
}
