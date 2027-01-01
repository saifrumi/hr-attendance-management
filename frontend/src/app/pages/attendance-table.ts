import { DatePipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { Attendance } from '../core/models';

@Component({
  selector: 'app-attendance-table',
  imports: [DatePipe],
  template: `
    <div class="table-responsive">
      <table class="table table-hover table-sm align-middle">
        <thead>
          <tr>
            <th>Date</th><th>Employee</th><th>Branch</th><th>In</th><th>Out</th><th>Worked</th>
            <th>Late</th><th>Early</th><th>Overtime</th><th>Status</th><th>Remarks</th>
            @if (editable()) { <th></th> }
          </tr>
        </thead>
        <tbody>
          @for (a of records(); track a.id) {
            <tr>
              <td>{{ a.workDate }}</td>
              <td>{{ a.employeeCode }} – {{ a.employeeName }}</td>
              <td>{{ a.branchName }}</td>
              <td>{{ a.checkInAt | date: 'HH:mm' }}</td>
              <td>{{ a.checkOutAt ? (a.checkOutAt | date: 'd MMM HH:mm') : '—' }}</td>
              <td>{{ duration(a.workedMinutes) }}</td>
              <td>{{ duration(a.lateMinutes) }}</td>
              <td>{{ duration(a.earlyLeaveMinutes) }}</td>
              <td>{{ duration(a.overtimeMinutes) }}</td>
              <td><span class="badge" [class]="badges[a.status]">{{ a.status }}</span></td>
              <td class="small">{{ a.remarks }}</td>
              @if (editable()) { <td><button class="btn btn-sm btn-outline-secondary" (click)="edit.emit(a)">Correct</button></td> }
            </tr>
          } @empty {
            <tr><td colspan="12" class="text-muted">No records.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
})
export class AttendanceTable {
  readonly records = input.required<Attendance[]>();
  readonly editable = input(false);
  readonly edit = output<Attendance>();
  protected readonly badges = { Present: 'text-bg-success', Late: 'text-bg-warning', HalfDay: 'text-bg-danger' };

  protected duration(minutes: number) {
    return minutes ? `${Math.floor(minutes / 60)}h ${minutes % 60}m` : '—';
  }
}
