CREATE TABLE IF NOT EXISTS analytics_MonthlySummaries (
    Year INT NOT NULL,
    Month INT NOT NULL,
    GeneratedAt DATETIME NOT NULL,
    Payload JSON NOT NULL,
    PRIMARY KEY (Year, Month)
);

CREATE TABLE IF NOT EXISTS analytics_Leaderboard (
    PeriodStart DATE,
    PeriodEnd DATE,
    EmployeeId BIGINT,
    Revenue DECIMAL(18,2),
    PRIMARY KEY (PeriodStart, EmployeeId)
);
