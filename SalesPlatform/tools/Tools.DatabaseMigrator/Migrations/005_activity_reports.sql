CREATE TABLE IF NOT EXISTS analytics_ActivityReports (
    ReportId CHAR(36) NOT NULL,
    EmployeeId BIGINT NOT NULL,
    RequestedBy BIGINT NOT NULL,
    StartDate DATETIME NOT NULL,
    EndDate DATETIME NOT NULL,
    Status TINYINT NOT NULL,
    FilePath VARCHAR(500) NULL,
    FileName VARCHAR(255) NULL,
    ErrorMessage TEXT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CompletedAt DATETIME NULL,
    PRIMARY KEY (ReportId),
    INDEX IX_ActivityReports_EmployeeId (EmployeeId),
    INDEX IX_ActivityReports_Status (Status),
    CONSTRAINT FK_ActivityReports_Employee
        FOREIGN KEY (EmployeeId) REFERENCES operations_Employees(Id),
    CONSTRAINT FK_ActivityReports_RequestedBy
        FOREIGN KEY (RequestedBy) REFERENCES operations_Employees(Id)
);
