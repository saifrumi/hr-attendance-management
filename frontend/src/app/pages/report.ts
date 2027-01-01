import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../core/api';
import { Branch, MonthlyReportRow, isoDate } from '../core/models';

@Component({
  imports: [FormsModule],
  template: `
    <h1 class="h4">Monthly attendance report</h1>
    <div class="row g-2 mb-3">
      <div class="col-auto"><input type="month" class="form-control" aria-label="Month" [(ngModel)]="month" (change)="load()" /></div>
      <div class="col-auto">
        <select class="form-select" aria-label="Branch" [(ngModel)]="branchId" (ngModelChange)="load()">
          <option [ngValue]="null">All branches</option>
          @for (b of branches(); track b.id) { <option [ngValue]="b.id">{{ b.name }}</option> }
        </select>
      </div>
      <div class="col-auto"><button class="btn btn-outline-primary" (click)="download()"><i class="bi bi-download me-1"></i>CSV</button></div>
    </div>
    <div class="table-responsive">
      <table class="table table-striped table-sm">
        <thead><tr>@for (c of columns; track c.key) { <th>{{ c.label }}</th> }</tr></thead>
        <tbody>
          @for (row of rows(); track row.employeeId) {
            <tr>@for (c of columns; track c.key) { <td>{{ row[c.key] }}</td> }</tr>
          }
        </tbody>
      </table>
    </div>
  `,
})
export class ReportPage {
  private readonly api = inject(Api);
  protected readonly columns: { key: keyof MonthlyReportRow; label: string }[] = [
    { key: 'employeeCode', label: 'Code' },
    { key: 'employeeName', label: 'Name' },
    { key: 'employeeType', label: 'Type' },
    { key: 'branchName', label: 'Branch' },
    { key: 'presentDays', label: 'Present' },
    { key: 'lateDays', label: 'Late' },
    { key: 'halfDays', label: 'Half days' },
    { key: 'absentDays', label: 'Absent' },
    { key: 'leaveDays', label: 'Leave' },
    { key: 'missingCheckOuts', label: 'Missed check-out' },
    { key: 'workedHours', label: 'Hours' },
    { key: 'overtimeHours', label: 'Overtime' },
  ];
  protected readonly branches = signal<Branch[]>([]);
  protected readonly rows = signal<MonthlyReportRow[]>([]);
  protected month = isoDate().slice(0, 7);
  protected branchId: number | null = null;

  constructor() {
    this.api.branches().subscribe((b) => this.branches.set(b));
    this.load();
  }

  protected load() {
    if (!this.month) return;
    const [year, month] = this.month.split('-').map(Number);
    this.api.monthlyReport(year, month, this.branchId).subscribe((r) => this.rows.set(r));
  }

  protected download() {
    // Prefix formula characters so spreadsheet apps treat user-entered text as text.
    const cell = (value: unknown) => {
      const text = String(value).replace(/^[=+\-@\t\r]/, "'$&");
      return `"${text.replace(/"/g, '""')}"`;
    };
    const lines = [
      this.columns.map((c) => cell(c.label)),
      ...this.rows().map((row) => this.columns.map((c) => cell(row[c.key]))),
    ];
    const url = URL.createObjectURL(new Blob([lines.map((l) => l.join(',')).join('\r\n')], { type: 'text/csv' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = `attendance-${this.month}.csv`;
    link.click();
    URL.revokeObjectURL(url);
  }
}
