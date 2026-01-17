-- Use single database
CREATE DATABASE IF NOT EXISTS sales_platform_test;
USE sales_platform_test;

-- 1. Employees table (self-referencing FK applied later)
CREATE TABLE operations_Employees (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    Name VARCHAR(100) NOT NULL,
    Email VARCHAR(255) NOT NULL UNIQUE,
    Role TINYINT NOT NULL COMMENT '0=SalesRep, 1=SalesManager, 2=Admin',
    ManagerId BIGINT NULL,
    CurrentProductId BIGINT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id)
);

-- 2. Companies table
CREATE TABLE operations_Companies (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    Name VARCHAR(255) NOT NULL,
    Industry TINYINT NOT NULL COMMENT '0=Tech,1=Finance,2=Healthcare,3=Retail,4=Other',
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id)
);

CREATE UNIQUE INDEX UX_Companies_Name_Industry
ON operations_Companies (Name, Industry);

-- 3. Products table
CREATE TABLE operations_Products (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    Name VARCHAR(255) NOT NULL,
    Description TEXT NULL,
    Price DECIMAL(10,2) NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id)
);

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
    PRIMARY KEY (Id)
);

CREATE UNIQUE INDEX UX_Contacts_Email
ON sales_Contacts (Email);

-- 5. Leads table (depends on Contacts and Employees)
CREATE TABLE sales_Leads (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    ContactId BIGINT NOT NULL,
    SalesRepId BIGINT NOT NULL,
    Status TINYINT NOT NULL COMMENT '0=New,1=Contacted,2=Qualified,3=Lost,4=Won',
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id)
);

-- 6. FollowUps table (depends on Leads and Employees)
CREATE TABLE sales_FollowUps (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    LeadId BIGINT NOT NULL,
    AssignedTo BIGINT NOT NULL,
    DueAt DATETIME NOT NULL,
    Notes TEXT NULL,
    CompletedAt DATETIME NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id),
    FOREIGN KEY (LeadId) REFERENCES sales_Leads(Id),
    FOREIGN KEY (AssignedTo) REFERENCES operations_Employees(Id)
);

-- 7. Orders table (depends on Companies and Employees)
CREATE TABLE operations_Orders (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    LeadId BIGINT NOT NULL,
    SalesRepId BIGINT NOT NULL,
    TotalAmount DECIMAL(10,2) NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id)
);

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

-- Now add foreign keys via ALTER TABLE

-- Employees self-reference
ALTER TABLE operations_Employees
	ADD CONSTRAINT FK_Operations_Employees_Manager
		FOREIGN KEY (ManagerId) REFERENCES operations_Employees(Id);

-- Contacts -> Companies, Employees
ALTER TABLE sales_Contacts
	ADD CONSTRAINT FK_Sales_Contacts_Company
		FOREIGN KEY (CompanyId) REFERENCES operations_Companies(Id),
	ADD CONSTRAINT FK_Sales_Contacts_CreatedBy
		FOREIGN KEY (CreatedBy) REFERENCES operations_Employees(Id);

-- Leads -> Contacts, Employees
ALTER TABLE sales_Leads
	ADD CONSTRAINT FK_Sales_Leads_Contact
		FOREIGN KEY (ContactId) REFERENCES sales_Contacts(Id),
	ADD CONSTRAINT FK_Sales_Leads_SalesRep
		FOREIGN KEY (SalesRepId) REFERENCES operations_Employees(Id);

-- Orders -> Leads, Employees
ALTER TABLE operations_Orders
	ADD CONSTRAINT FK_Operations_Orders_Lead
		FOREIGN KEY (LeadId) REFERENCES sales_Leads(Id),
	ADD CONSTRAINT FK_Operations_Orders_SalesRep
		FOREIGN KEY (SalesRepId) REFERENCES operations_Employees(Id);

-- OrderItems -> Orders, Products
ALTER TABLE operations_OrderItems
	ADD CONSTRAINT FK_Operations_OrderItems_Order
		FOREIGN KEY (OrderId) REFERENCES operations_Orders(Id)
        ON DELETE CASCADE,
	ADD CONSTRAINT FK_Operations_OrderItems_Product
		FOREIGN KEY (ProductId) REFERENCES operations_Products(Id);

-- 9. NoCallList table (depends on Contacts or Companies, and Employees)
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
    FOREIGN KEY (ContactId) REFERENCES sales_Contacts(Id),
    FOREIGN KEY (CompanyId) REFERENCES operations_Companies(Id)
);