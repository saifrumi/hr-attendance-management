import { inject } from '@angular/core';
import { Routes } from '@angular/router';
import { Auth, requireRole } from './core/auth';
import { LoginPage } from './pages/login';

const admin = [requireRole('Admin')];

export const routes: Routes = [
  { path: 'login', component: LoginPage },
  { path: 'dashboard', canActivate: admin, loadComponent: () => import('./pages/dashboard').then((m) => m.DashboardPage) },
  { path: 'zones', canActivate: admin, loadComponent: () => import('./pages/zones').then((m) => m.ZonesPage) },
  { path: 'branches', canActivate: admin, loadComponent: () => import('./pages/branches').then((m) => m.BranchesPage) },
  { path: 'employees', canActivate: admin, loadComponent: () => import('./pages/employees').then((m) => m.EmployeesPage) },
  { path: 'roster', canActivate: admin, loadComponent: () => import('./pages/roster').then((m) => m.RosterPage) },
  { path: 'weekly-leave', canActivate: admin, loadComponent: () => import('./pages/weekly-leave').then((m) => m.WeeklyLeavePage) },
  { path: 'attendance', canActivate: admin, loadComponent: () => import('./pages/attendance').then((m) => m.AttendancePage) },
  { path: 'report', canActivate: admin, loadComponent: () => import('./pages/report').then((m) => m.ReportPage) },
  { path: 'leaves', canActivate: [requireRole()], loadComponent: () => import('./pages/leaves').then((m) => m.LeavesPage) },
  { path: 'my', canActivate: [requireRole('Employee')], loadComponent: () => import('./pages/my').then((m) => m.MyPage) },
  { path: '**', redirectTo: () => (inject(Auth).session() ? inject(Auth).home() : '/login') },
];
