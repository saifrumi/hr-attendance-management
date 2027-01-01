import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { Api } from '../core/api';
import { Attendance, RosterEntry, Today, isoDate } from '../core/models';
import { Notify } from '../core/notify';
import { AttendanceTable } from './attendance-table';

@Component({
  imports: [DatePipe, AttendanceTable],
  template: `
    <div class="row g-3">
      <div class="col-lg-4">
        <div class="card text-center">
          <div class="card-body">
            @if (today(); as t) {
              @if (t.openRecord; as open) {
                <p>Checked in at <strong>{{ open.checkInAt | date: 'HH:mm, d MMM' }}</strong></p>
                <button class="btn btn-danger btn-lg w-100" (click)="punch('check-out')"><i class="bi bi-box-arrow-right me-2"></i>Check out</button>
              } @else {
                <p class="text-muted">You are not checked in.</p>
                <button class="btn btn-success btn-lg w-100" (click)="punch('check-in')"><i class="bi bi-fingerprint me-2"></i>Check in</button>
              }
              @if (t.shift; as s) {
                <p class="mt-3 mb-0 small">Shift: {{ s.shiftName }}, {{ s.startAt | date: 'd MMM HH:mm' }} – {{ s.endAt | date: 'HH:mm' }}</p>
              }
            }
          </div>
        </div>
      </div>
      <div class="col-lg-8">
        <h2 class="h6">Upcoming shifts</h2>
        <ul class="list-group">
          @for (r of roster(); track r.id) {
            <li class="list-group-item d-flex justify-content-between">
              <span>{{ r.workDate | date: 'EEE d MMM' }} – {{ r.shiftName }}</span>
              <span>{{ r.startAt | date: 'HH:mm' }} – {{ r.endAt | date: 'HH:mm' }}</span>
            </li>
          } @empty {
            <li class="list-group-item text-muted">No shifts rostered.</li>
          }
        </ul>
      </div>
    </div>
    <h2 class="h6 mt-4">Last 30 days</h2>
    <app-attendance-table [records]="records()" />
  `,
})
export class MyPage {
  private readonly api = inject(Api);
  private readonly notify = inject(Notify);
  protected readonly today = signal<Today | null>(null);
  protected readonly roster = signal<RosterEntry[]>([]);
  protected readonly records = signal<Attendance[]>([]);

  constructor() {
    this.load();
  }

  protected punch(action: 'check-in' | 'check-out') {
    this.api.punch(action).subscribe(() => {
      this.notify.success(action === 'check-in' ? 'Checked in.' : 'Checked out.');
      this.load();
    });
  }

  private load() {
    this.api.today().subscribe((t) => this.today.set(t));
    this.api.myRoster(isoDate(), isoDate(7)).subscribe((r) => this.roster.set(r));
    this.api.myAttendance(isoDate(-30), isoDate()).subscribe((r) => this.records.set(r));
  }
}
