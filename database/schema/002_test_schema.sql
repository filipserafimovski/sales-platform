-- Use single database
CREATE DATABASE IF NOT EXISTS sales_platform_test;
USE sales_platform_test;

-- 1. Employees table (self-referencing FK applied later)
CREATE TABLE operations_Employees (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    Name VARCHAR(100) NOT NULL,
    Email VARCHAR(255) NOT NULL UNIQUE,
    PasswordHash VARCHAR(255) NOT NULL,
    Role TINYINT NOT NULL COMMENT '0=SalesRep, 1=SalesManager, 2=Admin',
    ManagerId BIGINT NULL,
    CurrentProductId BIGINT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    IsActive BIT NOT NULL DEFAULT 1,
    PRIMARY KEY (Id),
    CHECK (Role BETWEEN 0 AND 2)
);

-- 2. Companies table
CREATE TABLE operations_Companies (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    Name VARCHAR(255) NOT NULL,
    Industry TINYINT NOT NULL COMMENT '0=Tech,1=Finance,2=Healthcare,3=Retail,4=Other',
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    IsDeleted BIT NOT NULL DEFAULT 0,
    PRIMARY KEY (Id)
);

CREATE UNIQUE INDEX UX_Companies_Name_Industry
ON operations_Companies (Name, Industry);

CREATE INDEX IX_Companies_Industry
ON operations_Companies (Industry);

-- 3. Products table
CREATE TABLE operations_Products (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    Name VARCHAR(255) NOT NULL,
    Description TEXT NULL,
    Price DECIMAL(10,2) NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    IsDeleted BIT NOT NULL DEFAULT 0,
    PRIMARY KEY (Id)
);

CREATE INDEX IX_Products_Name
ON operations_Products (Name);

-- 4. Contacts table (depends on Companies and Employees)
CREATE TABLE sales_Contacts (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    CompanyId BIGINT NOT NULL,
    Name VARCHAR(255) NOT NULL,
    Email VARCHAR(255) NOT NULL,
    Phone VARCHAR(50) NULL,
    CreatedBy BIGINT NOT NULL,
    LastContactedOn DATETIME NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    IsDeleted BIT NOT NULL DEFAULT 0,
    PRIMARY KEY (Id)
);

CREATE UNIQUE INDEX UX_Contacts_Email
ON sales_Contacts (Email);

CREATE INDEX IX_Contacts_CompanyId
ON sales_Contacts (CompanyId);

CREATE INDEX IX_Contacts_CreatedBy
ON sales_Contacts (CreatedBy);

-- 5. Leads table (depends on Contacts and Employees)
CREATE TABLE sales_Leads (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    ContactId BIGINT NOT NULL,
    SalesRepId BIGINT NOT NULL,
    Status TINYINT NOT NULL COMMENT '0=New,1=Contacted,2=Qualified,3=Lost,4=Won',
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    IsDeleted BIT NOT NULL DEFAULT 0,
    PRIMARY KEY (Id),
    CHECK (Status BETWEEN 0 AND 4)
);

CREATE INDEX IX_Leads_ContactId
ON sales_Leads (ContactId);

CREATE INDEX IX_Leads_SalesRepId
ON sales_Leads (SalesRepId);

CREATE INDEX IX_Leads_CreatedAt
ON sales_Leads (CreatedAt);

CREATE INDEX IX_Leads_Status
ON sales_Leads (Status);

-- 6. FollowUps table (depends on Leads and Employees)
CREATE TABLE sales_FollowUps (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    LeadId BIGINT NOT NULL,
    AssignedTo BIGINT NOT NULL,
    DueAt DATETIME NOT NULL,
    Notes TEXT NULL,
    CompletedAt DATETIME NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    IsDeleted BIT NOT NULL DEFAULT 0,
    PRIMARY KEY (Id)
);

CREATE INDEX IX_FollowUps_LeadId
ON sales_FollowUps (LeadId);

CREATE INDEX IX_FollowUps_AssignedTo
ON sales_FollowUps (AssignedTo);

CREATE INDEX IX_FollowUps_AssignedTo_CompletedAt
ON sales_FollowUps (AssignedTo, CompletedAt);

-- 7. Orders table (depends on Companies and Employees)
CREATE TABLE operations_Orders (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    LeadId BIGINT NOT NULL,
    SalesRepId BIGINT NOT NULL,
    TotalAmount DECIMAL(10,2) NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id)
);

CREATE INDEX IX_Orders_CreatedAt
ON operations_Orders (CreatedAt);

CREATE INDEX IX_Orders_SalesRepId
ON operations_Orders (SalesRepId);

CREATE INDEX IX_Orders_LeadId
ON operations_Orders (LeadId);

-- 8. OrderItems table (depends on Orders and Products)
CREATE TABLE operations_OrderItems (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    OrderId BIGINT NOT NULL,
    ProductId BIGINT NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(10,2) NOT NULL,
    DiscountPercent INT NOT NULL DEFAULT 0
        CHECK (DiscountPercent BETWEEN 0 AND 100),
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id)
);

CREATE INDEX IX_OrderItems_OrderId
ON operations_OrderItems (OrderId);

CREATE INDEX IX_OrderItems_ProductId
ON operations_OrderItems (ProductId);

CREATE TABLE sales_NoCallList
(
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    ContactId BIGINT NULL,
    CompanyId BIGINT NULL,
    Reason VARCHAR(255) NOT NULL,
    CreatedBy BIGINT NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY UX_Ncl_Contact (ContactId),
    UNIQUE KEY UX_Ncl_Company (CompanyId),
    CHECK (
        ContactId IS NOT NULL
        OR CompanyId IS NOT NULL
    ),
    ExpiresAt DATETIME NULL
);

ALTER TABLE operations_Employees
    ADD CONSTRAINT FK_Operations_Employees_Manager
        FOREIGN KEY (ManagerId) REFERENCES operations_Employees(Id),
    ADD CONSTRAINT FK_Operations_Employees_CurrentProduct
        FOREIGN KEY (CurrentProductId) REFERENCES operations_Products(Id);

ALTER TABLE sales_Contacts
    ADD CONSTRAINT FK_Sales_Contacts_Company
        FOREIGN KEY (CompanyId) REFERENCES operations_Companies(Id),
    ADD CONSTRAINT FK_Sales_Contacts_CreatedBy
        FOREIGN KEY (CreatedBy) REFERENCES operations_Employees(Id);

ALTER TABLE sales_Leads
    ADD CONSTRAINT FK_Sales_Leads_Contact
        FOREIGN KEY (ContactId) REFERENCES sales_Contacts(Id),
    ADD CONSTRAINT FK_Sales_Leads_SalesRep
        FOREIGN KEY (SalesRepId) REFERENCES operations_Employees(Id);

ALTER TABLE sales_FollowUps
    ADD CONSTRAINT FK_Sales_FollowUps_Lead
        FOREIGN KEY (LeadId) REFERENCES sales_Leads(Id),
    ADD CONSTRAINT FK_Sales_FollowUps_AssignedTo
        FOREIGN KEY (AssignedTo) REFERENCES operations_Employees(Id);

ALTER TABLE operations_Orders
    ADD CONSTRAINT FK_Operations_Orders_Lead
        FOREIGN KEY (LeadId) REFERENCES sales_Leads(Id),
    ADD CONSTRAINT FK_Operations_Orders_SalesRep
        FOREIGN KEY (SalesRepId) REFERENCES operations_Employees(Id);

ALTER TABLE operations_OrderItems
    ADD CONSTRAINT FK_Operations_OrderItems_Order
        FOREIGN KEY (OrderId) REFERENCES operations_Orders(Id)
        ON DELETE CASCADE,
    ADD CONSTRAINT FK_Operations_OrderItems_Product
        FOREIGN KEY (ProductId) REFERENCES operations_Products(Id);

ALTER TABLE sales_NoCallList
    ADD CONSTRAINT FK_Sales_NoCallList_Contact
        FOREIGN KEY (ContactId) REFERENCES sales_Contacts(Id),
    ADD CONSTRAINT FK_Sales_NoCallList_Company
        FOREIGN KEY (CompanyId) REFERENCES operations_Companies(Id),
    ADD CONSTRAINT FK_Sales_NoCallList_CreatedBy
        FOREIGN KEY (CreatedBy) REFERENCES operations_Employees(Id);
