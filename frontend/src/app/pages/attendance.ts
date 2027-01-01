import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../core/api';
import { Attendance, Branch, Employee, isoDate } from '../core/models';
import { Notify } from '../core/notify';
import { AttendanceTable } from './attendance-table';

@Component({
  imports: [FormsModule, AttendanceTable],
  template: `
    <h1 class="h4">Attendance</h1>

    <form class="card card-body mb-3" #manualForm="ngForm">
      <h2 class="h6">Manual entry (leave time empty to use now)</h2>
      <div class="row g-2">
        <div class="col-md-3">
          <select class="form-select" name="employeeId" aria-label="Employee" required [(ngModel)]="manual.employeeId">
            <option [ngValue]="null" disabled>Employee…</option>
            @for (e of employees(); track e.id) { <option [ngValue]="e.id">{{ e.code }} – {{ e.fullName }} ({{ e.branchName }})</option> }
          </select>
        </div>
        <div class="col-md-2"><input type="datetime-local" class="form-control" name="at" aria-label="Time" [(ngModel)]="manual.at" /></div>
        <div class="col-md-3"><input class="form-control" name="remarks" placeholder="Reason" required maxlength="500" [(ngModel)]="manual.remarks" /></div>
        <div class="col-auto form-check mt-2 ms-2">
          <input type="checkbox" class="form-check-input" id="override" name="override" [(ngModel)]="manual.overrideCoverage" />
          <label class="form-check-label" for="override">Override coverage rule</label>
        </div>
        <div class="col-auto">
          <button type="button" class="btn btn-success me-1" [disabled]="manualForm.invalid" (click)="punch('check-in')">Check in</button>
          <button type="button" class="btn btn-danger" [disabled]="manualForm.invalid" (click)="punch('check-out')">Check out</button>
        </div>
      </div>
    </form>

    @if (editing; as e) {
      <form class="card card-body border-warning mb-3" #editForm="ngForm" (ngSubmit)="correct()">
        <h2 class="h6">Correct {{ e.employeeName }} – {{ e.workDate }}</h2>
        <div class="row g-2">
          <div class="col-md-2"><input type="datetime-local" class="form-control" name="checkInAt" aria-label="Check in" required [(ngModel)]="correction.checkInAt" /></div>
          <div class="col-md-2"><input type="datetime-local" class="form-control" name="checkOutAt" aria-label="Check out" [(ngModel)]="correction.checkOutAt" /></div>
          <div class="col-md-4"><input class="form-control" name="reason" placeholder="Reason" required maxlength="500" [(ngModel)]="correction.remarks" /></div>
          <div class="col-auto">
            <button class="btn btn-warning" [disabled]="editForm.invalid">Save</button>
            <button type="button" class="btn btn-link" (click)="editing = null">Cancel</button>
          </div>
        </div>
      </form>
    }

    <div class="row g-2 mb-2">
      <div class="col-auto"><input type="date" class="form-control" aria-label="From" [(ngModel)]="from" (change)="load()" /></div>
      <div class="col-auto"><input type="date" class="form-control" aria-label="To" [(ngModel)]="to" (change)="load()" /></div>
      <div class="col-auto">
        <select class="form-select" aria-label="Branch" [(ngModel)]="branchId" (ngModelChange)="load()">
          <option [ngValue]="null">All branches</option>
          @for (b of branches(); track b.id) { <option [ngValue]="b.id">{{ b.name }}</option> }
        </select>
      </div>
    </div>
    <app-attendance-table [records]="records()" [editable]="true" (edit)="startEdit($event)" />
  `,
})
export class AttendancePage {
  private readonly api = inject(Api);
  private readonly notify = inject(Notify);
  protected readonly employees = signal<Employee[]>([]);
  protected readonly branches = signal<Branch[]>([]);
  protected readonly records = signal<Attendance[]>([]);
  protected from = isoDate(-7);
  protected to = isoDate();
  protected branchId: number | null = null;
  protected manual = { employeeId: null as number | null, at: '', remarks: '', overrideCoverage: false };
  protected editing: Attendance | null = null;
  protected correction = { checkInAt: '', checkOutAt: '', remarks: '' };

  constructor() {
    this.api.employees().subscribe((e) => this.employees.set(e.filter((x) => x.isActive)));
    this.api.branches().subscribe((b) => this.branches.set(b));
    this.load();
  }

  protected load() {
    if (this.from && this.to) this.api.attendance(this.from, this.to, this.branchId).subscribe((r) => this.records.set(r));
  }

  protected punch(action: 'check-in' | 'check-out') {
    const { employeeId, at, remarks, overrideCoverage } = this.manual;
    this.api.manualAttendance(action, employeeId!, { at: at || null, remarks, overrideCoverage }).subscribe(() => {
      this.notify.success(`Recorded ${action}.`);
      this.manual.overrideCoverage = false;
      this.load();
    });
  }

  protected startEdit(a: Attendance) {
    this.editing = a;
    this.correction = { checkInAt: a.checkInAt.slice(0, 16), checkOutAt: a.checkOutAt?.slice(0, 16) ?? '', remarks: '' };
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  protected correct() {
    const body = { ...this.correction, checkOutAt: this.correction.checkOutAt || null };
    this.api.correctAttendance(this.editing!.id, body).subscribe(() => {
      this.editing = null;
      this.notify.success('Attendance corrected.');
      this.load();
    });
  }
}
