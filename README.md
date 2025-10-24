-- ============================================
--  DATABASE CREATION
-- ============================================
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'BankDB')
    CREATE DATABASE BankDB;

USE BankDB;

-- ============================================
-- 1️⃣ Department Table
-- ============================================
CREATE TABLE Department (
    DeptId CHAR(6) PRIMARY KEY,
    DeptName VARCHAR(50) NOT NULL UNIQUE
);

-- ============================================
-- 2️⃣ Employee Table
-- ============================================
CREATE TABLE Employee (
    EmpId VARCHAR(20) PRIMARY KEY CHECK (LEFT(EmpId, 2) = '26'),
    EmployeeName VARCHAR(50) NOT NULL,
    Password VARCHAR(50) NOT NULL,
    DeptId CHAR(6) NOT NULL,
    Pan VARCHAR(10) NOT NULL CHECK (Pan NOT LIKE '%[^a-zA-Z0-9]%'),
    CONSTRAINT FK_Employee_Department FOREIGN KEY (DeptId) REFERENCES Department(DeptId)
);

-- ============================================
-- 3️⃣ Customer Table
-- ============================================
CREATE TABLE Customer (
    CustId CHAR(8) PRIMARY KEY,
    CustName VARCHAR(50) NOT NULL,
    DOB DATE NOT NULL CHECK (DATEDIFF(YEAR, DOB, GETDATE()) >= 18),
    Pan VARCHAR(10) NOT NULL CHECK (Pan NOT LIKE '%[^a-zA-Z0-9]%'),
    Address VARCHAR(100),
    PhoneNumber VARCHAR(15),
    Password VARCHAR(50) NOT NULL,
    UNIQUE (Pan)
);

-- ============================================
-- 4️⃣ Account Table (Base Table)
-- ============================================
CREATE TABLE Account (
    AccountID CHAR(7) PRIMARY KEY,
    AccountType VARCHAR(15) CHECK (AccountType IN ('SAVING','FIXED-DEPOSIT','LOAN')),
    CustomerID CHAR(8) NOT NULL,
    OpenedBy VARCHAR(20) NOT NULL,
    OpenedByRole VARCHAR(10) CHECK (OpenedByRole IN ('EMPLOYEE','MANAGER')),
    OpenDate DATE NOT NULL DEFAULT GETDATE(),
    Status VARCHAR(10) CHECK (Status IN ('OPEN','CLOSED')) DEFAULT 'OPEN',
    ClosedDate DATE NULL,
    CONSTRAINT FK_Account_Customer FOREIGN KEY (CustomerID) REFERENCES Customer(CustId),
    CONSTRAINT FK_Account_Employee FOREIGN KEY (OpenedBy) REFERENCES Employee(EmpId)
);

-- ============================================
-- 5️⃣ Savings Account Table
-- ============================================
CREATE TABLE SavingsAccount (
    SBAccountID CHAR(7) PRIMARY KEY,
    CustomerID CHAR(8) UNIQUE NOT NULL,
    Balance MONEY CHECK (Balance >= 1000),
    CONSTRAINT FK_SavingsAccount_Account FOREIGN KEY (SBAccountID) REFERENCES Account(AccountID),
    CONSTRAINT FK_SavingsAccount_Customer FOREIGN KEY (CustomerID) REFERENCES Customer(CustId)
);

-- ============================================
-- 6️⃣ Savings Transaction Table
-- ============================================
CREATE TABLE SavingsTransaction (
    TransactionId INT IDENTITY(1,1) PRIMARY KEY,
    SBAccountID CHAR(7) NOT NULL,
    TransactionDate DATETIME DEFAULT GETDATE(),
    TransactionType VARCHAR(10) CHECK (TransactionType IN ('DEPOSIT','WITHDRAW')),
    Amount MONEY CHECK (Amount >= 100),
    CONSTRAINT FK_SavingsTransaction_Account FOREIGN KEY (SBAccountID) REFERENCES SavingsAccount(SBAccountID)
);

-- ============================================
-- 7️⃣ Loan Account Table
-- ============================================
CREATE TABLE LoanAccount (
    LoanAccountID CHAR(7) PRIMARY KEY,
    CustomerID CHAR(8) NOT NULL,
    LoanAmount MONEY CHECK (LoanAmount >= 10000),
    StartDate DATE NOT NULL DEFAULT GETDATE() CHECK (StartDate <= GETDATE()),
    Tenure INT NOT NULL,
    LoanROI DECIMAL(4,2) NOT NULL,
    EMI DECIMAL(12,2) CHECK (EMI > 0),
    CONSTRAINT FK_LoanAccount_Account FOREIGN KEY (LoanAccountID) REFERENCES Account(AccountID),
    CONSTRAINT FK_LoanAccount_Customer FOREIGN KEY (CustomerID) REFERENCES Customer(CustId)
);

-- ============================================
-- 8️⃣ Loan Transaction Table
-- ============================================
CREATE TABLE LoanTransaction (
    TransactionNo INT IDENTITY(1,1) PRIMARY KEY,
    LoanAccountID CHAR(7) NOT NULL,
    EmiDate DATE NOT NULL CHECK (EmiDate >= GETDATE()),
    Amount MONEY CHECK (Amount > 0),
    Outstanding MONEY CHECK (Outstanding >= 0),
    CONSTRAINT FK_LoanTransaction_Account FOREIGN KEY (LoanAccountID) REFERENCES LoanAccount(LoanAccountID)
);

-- ============================================
-- 9️⃣ Fixed Deposit Account Table
-- ============================================
CREATE TABLE FixedDepositAccount (
    FDAccountID CHAR(7) PRIMARY KEY,
    CustomerID CHAR(8) NOT NULL,
    StartDate DATE NOT NULL,
    EndDate DATE NOT NULL,
    FD_ROI DECIMAL(4,2) NOT NULL,
    Amount DECIMAL(12,2) CHECK (Amount >= 10000),
    MaturityAmount AS (Amount + (Amount * FD_ROI * DATEDIFF(DAY, StartDate, EndDate) / 36500.0)),
    CONSTRAINT FK_FDAccount_Account FOREIGN KEY (FDAccountID) REFERENCES Account(AccountID),
    CONSTRAINT FK_FDAccount_Customer FOREIGN KEY (CustomerID) REFERENCES Customer(CustId)
);

-- ============================================
-- 🔟 Fixed Deposit Transaction Table
-- ============================================
CREATE TABLE FDTransaction (
    TransactionID INT IDENTITY(1,1) PRIMARY KEY,
    FDAccountID CHAR(7) NOT NULL,
    TransactionType VARCHAR(15) CHECK (TransactionType = 'FORECLOSE'),
    Amount MONEY NOT NULL CHECK (Amount > 0),
    TransactionDate DATETIME DEFAULT GETDATE(),
    CONSTRAINT FK_FDTransaction_Account FOREIGN KEY (FDAccountID) REFERENCES FixedDepositAccount(FDAccountID)
);

-- ============================================
-- 1️⃣1️⃣ Manager Table
-- ============================================
CREATE TABLE Manager (
    ManagerID VARCHAR(8) PRIMARY KEY,
    ManagerName VARCHAR(50) NOT NULL,
    PAN CHAR(10) NOT NULL UNIQUE
);

-- ============================================
-- 1️⃣2️⃣ User Login Table
-- ============================================
CREATE TABLE UserLogin (
    UserID VARCHAR(20) PRIMARY KEY,
    UserName VARCHAR(50) NOT NULL UNIQUE,
    PasswordHash VARCHAR(255) NOT NULL,
    Role VARCHAR(15) CHECK (Role IN ('CUSTOMER','EMPLOYEE','MANAGER')),
    ReferenceID VARCHAR(8) NOT NULL
);

-- ============================================
-- ✅ SAMPLE DATA
-- ============================================
INSERT INTO Department VALUES ('DEPT01','DEPOSIT-MGMT'), ('DEPT02','LOAN-MGMT');

INSERT INTO Employee VALUES 
('260001','Ravi Kumar','ravi123','DEPT01','ABCD1234X'),
('260002','Sneha Singh','sneha123','DEPT02','PQRS5678Y');

INSERT INTO Customer VALUES 
('CUST0001','Amit Sharma','1995-06-12','ZZZZ1234A','Delhi','9876543210','amit123'),
('CUST0002','Priya Verma','1970-04-25','YYYY5678B','Mumbai','9998887776','priya123');

select * from Customer

INSERT INTO UserLogin (UserID, UserName, PasswordHash, Role, ReferenceID)
VALUES
('U001', 'john', '1234', 'CUSTOMER', 'C001'),
('U002', 'alice', 'abcd', 'EMPLOYEE', 'E001'),
('U003', 'bob', 'xyz', 'MANAGER', 'M001');
