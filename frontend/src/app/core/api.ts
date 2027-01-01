import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  Attendance, Branch, CoverageGap, Employee, Leave, MonthlyReportRow, Presence, RosterEntry, Shift, Today,
  WeeklyLeaveSheet, Zone,
} from './models';

type Query = Record<string, string | number>;

@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);

  zones = () => this.get<Zone[]>('zones');
  saveZone = (id: number | null, body: object) => this.save('zones', id, body);
  deleteZone = (id: number) => this.http.delete(`/api/zones/${id}`);

  branches = () => this.get<Branch[]>('branches');
  saveBranch = (id: number | null, body: object) => this.save('branches', id, body);
  deleteBranch = (id: number) => this.http.delete(`/api/branches/${id}`);

  employees = (branchId?: number | null) => this.get<Employee[]>('employees', branchId ? { branchId } : {});
  saveEmployee = (id: number | null, body: object) => this.save('employees', id, body);

  shifts = () => this.get<Shift[]>('roster/shifts');
  roster = (branchId: number, from: string, to: string) => this.get<RosterEntry[]>('roster', { branchId, from, to });
  coverage = (branchId: number, from: string, to: string) =>
    this.get<CoverageGap[]>('roster/coverage', { branchId, from, to });
  generateRoster = (branchId: number, from: string, days: number) =>
    this.post<CoverageGap[]>('roster/generate', { branchId, from, days });
  addRoster = (employeeId: number, shiftId: number, workDate: string) =>
    this.post<RosterEntry>('roster', { employeeId, shiftId, workDate });
  deleteRoster = (id: number) => this.http.delete(`/api/roster/${id}`);

  weeklyLeaves = (branchId: number, weekStart: string) =>
    this.get<WeeklyLeaveSheet>('weekly-leaves', { branchId, weekStart });
  saveWeeklyLeaves = (branchId: number, weekStart: string, items: { employeeId: number; leaveDate: string }[]) =>
    this.http.put<{ rosterUpdated: boolean; gaps: CoverageGap[] }>('/api/weekly-leaves', { branchId, weekStart, items });

  attendance = (from: string, to: string, branchId?: number | null) =>
    this.get<Attendance[]>('attendance', { from, to, ...(branchId ? { branchId } : {}) });
  manualAttendance = (action: 'check-in' | 'check-out', employeeId: number, body: object) =>
    this.post<Attendance>(`attendance/${employeeId}/${action}`, body);
  correctAttendance = (id: number, body: object) => this.http.put<Attendance>(`/api/attendance/${id}`, body);

  today = () => this.get<Today>('me/today');
  punch = (action: 'check-in' | 'check-out') => this.post<Attendance>(`me/${action}`, {});
  myRoster = (from: string, to: string) => this.get<RosterEntry[]>('me/roster', { from, to });
  myAttendance = (from: string, to: string) => this.get<Attendance[]>('me/attendance', { from, to });

  leaves = () => this.get<Leave[]>('leaves');
  createLeave = (body: object) => this.post<Leave>('leaves', body);
  decideLeave = (id: number, decision: 'approve' | 'reject') => this.post<Leave>(`leaves/${id}/${decision}`, {});

  presence = () => this.get<Presence[]>('dashboard/presence');
  monthlyReport = (year: number, month: number, branchId?: number | null) =>
    this.get<MonthlyReportRow[]>('dashboard/monthly-report', { year, month, ...(branchId ? { branchId } : {}) });

  private get<T>(url: string, params: Query = {}) {
    return this.http.get<T>(`/api/${url}`, { params });
  }

  private post<T>(url: string, body: object) {
    return this.http.post<T>(`/api/${url}`, body);
  }

  private save(url: string, id: number | null, body: object) {
    return id ? this.http.put(`/api/${url}/${id}`, body) : this.http.post(`/api/${url}`, body);
  }
}
