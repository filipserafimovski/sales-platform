CREATE TABLE analytics_MonthlySummaries (
    Year INT NOT NULL,
    Month INT NOT NULL,
    GeneratedAt DATETIME NOT NULL,
    Payload JSON NOT NULL,
    PRIMARY KEY (Year, Month)
);
