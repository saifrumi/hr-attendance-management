import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Auth } from './core/auth';
import { Notify } from './core/notify';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    @if (auth.session(); as session) {
      <nav class="navbar navbar-expand-xl navbar-dark bg-primary mb-4">
        <div class="container-fluid">
          <a class="navbar-brand" routerLink="/"><i class="bi bi-calendar-check me-2"></i>HR Attendance</a>
          <button class="navbar-toggler" type="button" aria-label="Toggle navigation" (click)="open.set(!open())">
            <span class="navbar-toggler-icon"></span>
          </button>
          <div class="collapse navbar-collapse" [class.show]="open()">
            <ul class="navbar-nav me-auto" (click)="open.set(false)">
              @for (link of auth.isAdmin() ? adminLinks : employeeLinks; track link.path) {
                <li class="nav-item">
                  <a class="nav-link" [routerLink]="link.path" routerLinkActive="active">
                    <i class="bi me-1" [class]="link.icon"></i>{{ link.label }}
                  </a>
                </li>
              }
            </ul>
            <span class="navbar-text me-3">{{ session.username }} ({{ session.role }})</span>
            <button class="btn btn-sm btn-outline-light" (click)="auth.logout()">Sign out</button>
          </div>
        </div>
      </nav>
    }

    @if (notify.message(); as message) {
      <div class="toast-container position-fixed bottom-0 end-0 p-3">
        <div class="toast show" [class]="message.kind === 'success' ? 'text-bg-success' : 'text-bg-danger'" role="alert">
          <div class="d-flex">
            <div class="toast-body">{{ message.text }}</div>
            <button type="button" class="btn-close btn-close-white me-2 m-auto" aria-label="Close" (click)="notify.clear()"></button>
          </div>
        </div>
      </div>
    }

    <main class="container-fluid pb-4"><router-outlet /></main>
  `,
})
export class App {
  protected readonly auth = inject(Auth);
  protected readonly notify = inject(Notify);
  protected readonly open = signal(false);

  protected readonly adminLinks = [
    { path: '/dashboard', label: 'Dashboard', icon: 'bi-speedometer2' },
    { path: '/zones', label: 'Zones', icon: 'bi-map' },
    { path: '/branches', label: 'Branches', icon: 'bi-shop' },
    { path: '/employees', label: 'Employees', icon: 'bi-people' },
    { path: '/weekly-leave', label: 'Weekly leave', icon: 'bi-calendar2-x' },
    { path: '/roster', label: 'Roster', icon: 'bi-calendar-week' },
    { path: '/attendance', label: 'Attendance', icon: 'bi-clock-history' },
    { path: '/leaves', label: 'Leave', icon: 'bi-airplane' },
    { path: '/report', label: 'Report', icon: 'bi-table' },
  ];

  protected readonly employeeLinks = [
    { path: '/my', label: 'My attendance', icon: 'bi-fingerprint' },
    { path: '/leaves', label: 'Leave', icon: 'bi-airplane' },
  ];
}
