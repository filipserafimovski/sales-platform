ALTER TABLE operations_Orders
    ADD COLUMN IsLocked BOOLEAN NOT NULL DEFAULT 0;

ALTER TABLE operations_Orders
    ADD COLUMN OverseenByManagerId BIGINT NULL;

ALTER TABLE operations_Orders
    ADD CONSTRAINT FK_Operations_Orders_OverseenByManager
        FOREIGN KEY (OverseenByManagerId) REFERENCES operations_Employees(Id);

CREATE INDEX IX_Orders_OverseenByManagerId
ON operations_Orders (OverseenByManagerId);
