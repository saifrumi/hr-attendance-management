IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE TABLE [Companies] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(150) NOT NULL,
        CONSTRAINT [PK_Companies] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE TABLE [Shifts] (
        [Id] int NOT NULL,
        [Name] nvarchar(50) NOT NULL,
        [OperationType] int NOT NULL,
        [EmployeeType] int NOT NULL,
        [StartTime] time NOT NULL,
        [DurationHours] int NOT NULL,
        CONSTRAINT [PK_Shifts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE TABLE [Zones] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Zones] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Zones_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE TABLE [Branches] (
        [Id] int NOT NULL IDENTITY,
        [ZoneId] int NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Address] nvarchar(250) NULL,
        [OperationType] int NOT NULL,
        [ClosedDay] int NULL,
        CONSTRAINT [PK_Branches] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Branches_Zones_ZoneId] FOREIGN KEY ([ZoneId]) REFERENCES [Zones] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE TABLE [Employees] (
        [Id] int NOT NULL IDENTITY,
        [BranchId] int NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [Phone] nvarchar(30) NULL,
        [Type] int NOT NULL,
        [WeeklyOffDay] int NOT NULL,
        [JoinDate] date NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Employees] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Employees_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE TABLE [LeaveRequests] (
        [Id] int NOT NULL IDENTITY,
        [EmployeeId] int NOT NULL,
        [FromDate] date NOT NULL,
        [ToDate] date NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_LeaveRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LeaveRequests_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE TABLE [RosterEntries] (
        [Id] int NOT NULL IDENTITY,
        [EmployeeId] int NOT NULL,
        [BranchId] int NOT NULL,
        [ShiftId] int NOT NULL,
        [WorkDate] date NOT NULL,
        [StartAt] datetime2 NOT NULL,
        [EndAt] datetime2 NOT NULL,
        CONSTRAINT [PK_RosterEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RosterEntries_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RosterEntries_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RosterEntries_Shifts_ShiftId] FOREIGN KEY ([ShiftId]) REFERENCES [Shifts] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] int NOT NULL IDENTITY,
        [EmployeeId] int NULL,
        [Username] nvarchar(50) NOT NULL,
        [PasswordHash] nvarchar(200) NOT NULL,
        [Role] int NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Users_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE TABLE [AttendanceRecords] (
        [Id] int NOT NULL IDENTITY,
        [EmployeeId] int NOT NULL,
        [BranchId] int NOT NULL,
        [RosterEntryId] int NULL,
        [WorkDate] date NOT NULL,
        [CheckInAt] datetime2 NOT NULL,
        [CheckOutAt] datetime2 NULL,
        [Status] int NOT NULL,
        [LateMinutes] int NOT NULL,
        [EarlyLeaveMinutes] int NOT NULL,
        [WorkedMinutes] int NOT NULL,
        [OvertimeMinutes] int NOT NULL,
        [Remarks] nvarchar(500) NULL,
        CONSTRAINT [PK_AttendanceRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AttendanceRecords_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AttendanceRecords_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AttendanceRecords_RosterEntries_RosterEntryId] FOREIGN KEY ([RosterEntryId]) REFERENCES [RosterEntries] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'DurationHours', N'EmployeeType', N'Name', N'OperationType', N'StartTime') AND [object_id] = OBJECT_ID(N'[Shifts]'))
        SET IDENTITY_INSERT [Shifts] ON;
    EXEC(N'INSERT INTO [Shifts] ([Id], [DurationHours], [EmployeeType], [Name], [OperationType], [StartTime])
    VALUES (1, 8, 1, N''Morning'', 1, ''06:00:00''),
    (2, 8, 1, N''Evening'', 1, ''14:00:00''),
    (3, 8, 1, N''Night'', 1, ''22:00:00''),
    (4, 12, 2, N''Day 12h'', 1, ''06:00:00''),
    (5, 12, 2, N''Night 12h'', 1, ''18:00:00''),
    (6, 8, 1, N''Opening'', 2, ''08:00:00''),
    (7, 8, 1, N''Closing'', 2, ''15:00:00''),
    (8, 12, 2, N''Opening 12h'', 2, ''08:00:00''),
    (9, 12, 2, N''Closing 12h'', 2, ''11:00:00''),
    (10, 8, 1, N''General'', 3, ''09:00:00'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'DurationHours', N'EmployeeType', N'Name', N'OperationType', N'StartTime') AND [object_id] = OBJECT_ID(N'[Shifts]'))
        SET IDENTITY_INSERT [Shifts] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AttendanceRecords_BranchId_WorkDate] ON [AttendanceRecords] ([BranchId], [WorkDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AttendanceRecords_EmployeeId_WorkDate] ON [AttendanceRecords] ([EmployeeId], [WorkDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AttendanceRecords_RosterEntryId] ON [AttendanceRecords] ([RosterEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Branches_Code] ON [Branches] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Branches_ZoneId] ON [Branches] ([ZoneId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Employees_BranchId] ON [Employees] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Employees_Code] ON [Employees] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LeaveRequests_EmployeeId] ON [LeaveRequests] ([EmployeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RosterEntries_BranchId_WorkDate] ON [RosterEntries] ([BranchId], [WorkDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RosterEntries_EmployeeId_WorkDate] ON [RosterEntries] ([EmployeeId], [WorkDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RosterEntries_ShiftId] ON [RosterEntries] ([ShiftId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Users_EmployeeId] ON [Users] ([EmployeeId]) WHERE [EmployeeId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Username] ON [Users] ([Username]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Zones_Code] ON [Zones] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Zones_CompanyId] ON [Zones] ([CompanyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101111936_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20270101111936_InitialCreate', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101113551_AddEmployeeWeeklyLeave'
)
BEGIN
    CREATE TABLE [EmployeeWeeklyLeaves] (
        [Id] int NOT NULL IDENTITY,
        [EmployeeId] int NOT NULL,
        [WeekStart] date NOT NULL,
        [LeaveDate] date NOT NULL,
        CONSTRAINT [PK_EmployeeWeeklyLeaves] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_EmployeeWeeklyLeaves_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101113551_AddEmployeeWeeklyLeave'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EmployeeWeeklyLeaves_EmployeeId_WeekStart] ON [EmployeeWeeklyLeaves] ([EmployeeId], [WeekStart]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101113551_AddEmployeeWeeklyLeave'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20270101113551_AddEmployeeWeeklyLeave', N'11.0.1');
END;

COMMIT;
GO

