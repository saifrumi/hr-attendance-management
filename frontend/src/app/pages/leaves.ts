import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../core/api';
import { Auth } from '../core/auth';
import { Employee, Leave, isoDate } from '../core/models';
import { Notify } from '../core/notify';

@Component({
  imports: [FormsModule],
  template: `
    <h1 class="h4">Leave requests</h1>
    <form class="row g-2 mb-3" #f="ngForm" (ngSubmit)="save()">
      @if (auth.isAdmin()) {
        <div class="col-md-3">
          <select class="form-select" name="employeeId" aria-label="Employee" required [(ngModel)]="form.employeeId">
            <option [ngValue]="null" disabled>Employee…</option>
            @for (e of employees(); track e.id) { <option [ngValue]="e.id">{{ e.code }} – {{ e.fullName }}</option> }
          </select>
        </div>
      }
      <div class="col-md-2"><input type="date" class="form-control" name="fromDate" aria-label="From" required [(ngModel)]="form.fromDate" /></div>
      <div class="col-md-2"><input type="date" class="form-control" name="toDate" aria-label="To" required [(ngModel)]="form.toDate" /></div>
      <div class="col-md-3"><input class="form-control" name="reason" placeholder="Reason" required maxlength="500" [(ngModel)]="form.reason" /></div>
      <div class="col-auto"><button class="btn btn-primary" [disabled]="f.invalid">Request leave</button></div>
    </form>

    <div class="table-responsive">
      <table class="table table-hover align-middle">
        <thead><tr><th>Employee</th><th>From</th><th>To</th><th>Reason</th><th>Status</th><th></th></tr></thead>
        <tbody>
          @for (l of leaves(); track l.id) {
            <tr>
              <td>{{ l.employeeCode }} – {{ l.employeeName }}</td><td>{{ l.fromDate }}</td><td>{{ l.toDate }}</td><td>{{ l.reason }}</td>
              <td><span class="badge" [class]="badges[l.status]">{{ l.status }}</span></td>
              <td class="text-end text-nowrap">
                @if (auth.isAdmin() && l.status === 'Pending') {
                  <button class="btn btn-sm btn-success me-1" (click)="decide(l, 'approve')">Approve</button>
                  <button class="btn btn-sm btn-outline-danger" (click)="decide(l, 'reject')">Reject</button>
                }
              </td>
            </tr>
          } @empty {
            <tr><td colspan="6" class="text-muted">No leave requests.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
})
export class LeavesPage {
  private readonly api = inject(Api);
  private readonly notify = inject(Notify);
  protected readonly auth = inject(Auth);
  protected readonly badges = { Pending: 'text-bg-warning', Approved: 'text-bg-success', Rejected: 'text-bg-secondary' };
  protected readonly leaves = signal<Leave[]>([]);
  protected readonly employees = signal<Employee[]>([]);
  protected form = { employeeId: null as number | null, fromDate: isoDate(1), toDate: isoDate(1), reason: '' };

  constructor() {
    if (this.auth.isAdmin()) this.api.employees().subscribe((e) => this.employees.set(e.filter((x) => x.isActive)));
    this.load();
  }

  protected save() {
    this.api.createLeave(this.form).subscribe(() => {
      this.notify.success('Leave requested.');
      this.form.reason = '';
      this.load();
    });
  }

  protected decide(leave: Leave, decision: 'approve' | 'reject') {
    this.api.decideLeave(leave.id, decision).subscribe(() => this.load());
  }

  private load() {
    this.api.leaves().subscribe((l) => this.leaves.set(l));
  }
}
