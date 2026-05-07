CREATE INDEX IX_Leads_SalesRepId_CreatedAt
ON sales_Leads (SalesRepId, CreatedAt);

CREATE INDEX IX_Orders_LeadId_CreatedAt
ON operations_Orders (LeadId, CreatedAt);

CREATE INDEX IX_FollowUps_LeadId_CompletedAt
ON sales_FollowUps (LeadId, CompletedAt);
