export type EmployeeType = 'Executive' | 'Labour';
export type OperationType = 'TwentyFourSeven' | 'Daytime' | 'HeadOffice';
export type Role = 'Admin' | 'Employee';

export const WEEK_DAYS = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

export const OPERATION_LABELS: Record<OperationType, string> = {
  TwentyFourSeven: '24/7',
  Daytime: '8 AM – 11 PM',
  HeadOffice: 'Head office (general shift)',
};

export interface Session {
  token: string;
  expiresUtc: string;
  username: string;
  role: Role;
  employeeId: number | null;
}

export interface Zone {
  id: number;
  code: string;
  name: string;
  branchCount: number;
}

export interface Branch {
  id: number;
  zoneId: number | null;
  zoneName: string | null;
  code: string;
  name: string;
  address: string | null;
  operationType: OperationType;
  closedDay: string | null;
  executives: number;
  labours: number;
  requiredExecutives: number;
  requiredLabours: number;
}

export interface Employee {
  id: number;
  branchId: number;
  branchName: string;
  code: string;
  fullName: string;
  phone: string | null;
  type: EmployeeType;
  weeklyOffDay: string;
  joinDate: string;
  isActive: boolean;
  dailyHours: number;
}

export interface Shift {
  id: number;
  name: string;
  operationType: OperationType;
  employeeType: EmployeeType;
  startTime: string;
  durationHours: number;
}

export interface RosterEntry {
  id: number;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  employeeType: EmployeeType;
  shiftId: number;
  shiftName: string;
  workDate: string;
  startAt: string;
  endAt: string;
}

export interface CoverageGap {
  date: string;
  employeeType: EmployeeType;
  from: string;
  to: string;
}

export interface WeeklyLeaveRow {
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  employeeType: EmployeeType;
  leaveDate: string;
  isDefined: boolean;
  isLocked: boolean;
  attendedDates: string[];
  approvedLeaveDates: string[];
}

export interface WeeklyLeaveSheet {
  weekStart: string;
  today: string;
  rows: WeeklyLeaveRow[];
}

export interface Attendance {
  id: number;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  employeeType: EmployeeType;
  branchName: string;
  workDate: string;
  checkInAt: string;
  checkOutAt: string | null;
  status: 'Present' | 'Late' | 'HalfDay';
  lateMinutes: number;
  earlyLeaveMinutes: number;
  workedMinutes: number;
  overtimeMinutes: number;
  remarks: string | null;
}

export interface Today {
  now: string;
  shift: RosterEntry | null;
  openRecord: Attendance | null;
}

export interface Leave {
  id: number;
  employeeCode: string;
  employeeName: string;
  fromDate: string;
  toDate: string;
  reason: string;
  status: 'Pending' | 'Approved' | 'Rejected';
}

export interface Presence {
  branchId: number;
  zoneName: string;
  branchName: string;
  operationType: OperationType;
  isOpen: boolean;
  executivesPresent: number;
  laboursPresent: number;
  status: 'Covered' | 'Uncovered' | 'Closed' | 'NotRequired';
}

export interface MonthlyReportRow {
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  employeeType: EmployeeType;
  branchName: string;
  presentDays: number;
  lateDays: number;
  halfDays: number;
  absentDays: number;
  leaveDays: number;
  missingCheckOuts: number;
  workedHours: number;
  overtimeHours: number;
}

/** Local calendar date as yyyy-MM-dd. */
export function isoDate(offsetDays = 0): string {
  const d = new Date();
  d.setDate(d.getDate() + offsetDays);
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}
