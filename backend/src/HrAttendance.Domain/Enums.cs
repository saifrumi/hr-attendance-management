namespace HrAttendance.Domain;

public enum EmployeeType { Executive = 1, Labour = 2 }

public enum BranchOperationType
{
    /// <summary>Open 24 hours, 7 days a week.</summary>
    TwentyFourSeven = 1,
    /// <summary>Open 08:00-23:00 with one weekly closing day.</summary>
    Daytime = 2,
    /// <summary>Head office: general shift, executives only.</summary>
    HeadOffice = 3
}

public enum AttendanceStatus { Present = 1, Late = 2, HalfDay = 3 }

public enum LeaveStatus { Pending = 1, Approved = 2, Rejected = 3 }

public enum UserRole { Admin = 1, Employee = 2 }
