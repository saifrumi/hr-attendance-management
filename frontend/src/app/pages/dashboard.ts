import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { Api } from '../core/api';
import { OPERATION_LABELS, Presence } from '../core/models';

@Component({
  template: `
    <div class="d-flex justify-content-between align-items-center mb-3">
      <h1 class="h4 mb-0">Live branch coverage</h1>
      <button class="btn btn-sm btn-outline-primary" (click)="load()"><i class="bi bi-arrow-clockwise"></i> Refresh</button>
    </div>

    <div class="row g-3 mb-3">
      @for (card of cards(); track card.label) {
        <div class="col-6 col-md-3">
          <div class="card border-{{ card.color }}">
            <div class="card-body py-2">
              <div class="text-muted small">{{ card.label }}</div>
              <div class="h3 mb-0 text-{{ card.color }}">{{ card.value }}</div>
            </div>
          </div>
        </div>
      }
    </div>

    <div class="table-responsive">
      <table class="table table-hover align-middle">
        <thead><tr><th>Zone</th><th>Branch</th><th>Hours</th><th>Executives</th><th>Labour</th><th>Status</th></tr></thead>
        <tbody>
          @for (b of rows(); track b.branchId) {
            <tr [class.table-danger]="b.status === 'Uncovered'">
              <td>{{ b.zoneName }}</td>
              <td>{{ b.branchName }}</td>
              <td>{{ labels[b.operationType] }}</td>
              <td>{{ b.executivesPresent }}</td>
              <td>{{ b.laboursPresent }}</td>
              <td><span class="badge" [class]="badges[b.status]">{{ b.status }}</span></td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
})
export class DashboardPage {
  private readonly api = inject(Api);
  protected readonly labels = OPERATION_LABELS;
  protected readonly badges = {
    Covered: 'text-bg-success',
    Uncovered: 'text-bg-danger',
    Closed: 'text-bg-secondary',
    NotRequired: 'text-bg-info',
  };
  protected readonly rows = signal<Presence[]>([]);
  protected readonly cards = computed(() => {
    const rows = this.rows();
    return [
      { label: 'Open branches', value: rows.filter((r) => r.isOpen).length, color: 'primary' },
      { label: 'Uncovered', value: rows.filter((r) => r.status === 'Uncovered').length, color: 'danger' },
      { label: 'Executives on duty', value: rows.reduce((n, r) => n + r.executivesPresent, 0), color: 'success' },
      { label: 'Labour on duty', value: rows.reduce((n, r) => n + r.laboursPresent, 0), color: 'success' },
    ];
  });

  constructor() {
    this.load();
    const timer = setInterval(() => this.load(), 60_000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  protected load() {
    this.api.presence().subscribe((rows) => this.rows.set(rows));
  }
}
