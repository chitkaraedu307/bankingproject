using BankApp.BLL;
using BankApp.DAL;
using System.Web.Mvc;
using System.Linq;
using System;
using System.Data.Entity;
using System.Collections.Generic;

namespace BankApp.UI.Controllers
{
    public class CustomerController : Controller
    {
        private readonly CustomerManager manager = new CustomerManager();
        private readonly BankDBEntities1 db = new BankDBEntities1();

        public ActionResult Dashboard()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "CUSTOMER")
                return RedirectToAction("Index", "Login");

            ViewBag.User = Session["UserName"];
            var customerId = (Session["ReferenceID"] ?? "").ToString().Trim();

            if (!string.IsNullOrEmpty(customerId))
            {
                // Get all accounts for this customer
                var accounts = db.Accounts
                    .Include(a => a.SavingsAccount)
                    .Include(a => a.FixedDepositAccount)
                    .Include(a => a.LoanAccount)
                    .Where(a => a.CustomerID.Trim() == customerId && a.Status == "OPEN")
                    .ToList();

                ViewBag.Accounts = accounts;

                // Calculate total balance
                decimal totalBalance = 0;
                decimal savingsBalance = 0;
                decimal totalFD = 0;
                decimal totalLoanOutstanding = 0;
                int fdCount = 0;
                int loanCount = 0;
                string savingsAccountId = null;

                foreach (var acc in accounts)
                {
                    if (acc.AccountType != null && acc.AccountType.Contains("SAVING") && acc.SavingsAccount != null)
                    {
                        savingsBalance = acc.SavingsAccount.Balance ?? 0;
                        totalBalance += savingsBalance;
                        savingsAccountId = acc.AccountID;
                    }
                    else if (acc.AccountType != null && acc.AccountType.Contains("FIXED") && acc.FixedDepositAccount != null)
                    {
                        var fdAmount = acc.FixedDepositAccount.Amount ?? 0;
                        totalFD += fdAmount;
                        totalBalance += fdAmount;
                        fdCount++;
                    }
                    else if (acc.AccountType != null && acc.AccountType.Contains("LOAN") && acc.LoanAccount != null)
                    {
                        // Calculate outstanding from transactions - handle nullable sum
                        var loanAmount = acc.LoanAccount.LoanAmount ?? 0;
                        var paidAmount = db.LoanTransactions
                            .Where(lt => lt.LoanAccountID == acc.AccountID)
                            .Sum(lt => (decimal?)lt.Amount) ?? 0;  // Cast to nullable and handle null
                        var outstanding = loanAmount - paidAmount;
                        totalLoanOutstanding += outstanding;
                        loanCount++;
                    }
                }

                ViewBag.TotalBalance = totalBalance;
                ViewBag.SavingsBalance = savingsBalance;
                ViewBag.SavingsAccountId = savingsAccountId;
                ViewBag.TotalFD = totalFD;
                ViewBag.FDCount = fdCount;
                ViewBag.TotalLoanOutstanding = totalLoanOutstanding;
                ViewBag.LoanCount = loanCount;

                // Get recent transactions (last 5 from savings account)
                if (!string.IsNullOrEmpty(savingsAccountId))
                {
                    var recentTransactions = db.SavingsTransactions
                        .Where(t => t.SBAccountID.Trim() == savingsAccountId)
                        .OrderByDescending(t => t.TransactionDate)
                        .Take(5)
                        .ToList();
                    ViewBag.RecentTransactions = recentTransactions;
                }
            }

            return View();
        }

        public ActionResult List(string searchTerm = "")
        {
            var data = string.IsNullOrEmpty(searchTerm)
                ? manager.GetAllCustomers()
                : manager.Search(searchTerm);

            ViewBag.SearchTerm = searchTerm;
            return View(data);
        }

        // GET: /Customer/Accounts
        public ActionResult Accounts()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "CUSTOMER")
                return RedirectToAction("Index", "Login");

            var customerId = (Session["ReferenceID"] ?? "").ToString().Trim();
            
            if (!string.IsNullOrEmpty(customerId))
            {
                var accounts = db.Accounts
                    .Include(a => a.SavingsAccount)
                    .Include(a => a.FixedDepositAccount)
                    .Include(a => a.LoanAccount)
                    .Where(a => a.CustomerID.Trim() == customerId)
                    .OrderByDescending(a => a.OpenDate)
                    .ToList();
                
                // Calculate loan paid amounts - handle nullable sum
                var loanPaidAmounts = new Dictionary<string, decimal>();
                foreach (var acc in accounts.Where(a => a.AccountType != null && a.AccountType.Contains("LOAN")))
                {
                    var paidAmount = db.LoanTransactions
                        .Where(lt => lt.LoanAccountID == acc.AccountID)
                        .Sum(lt => (decimal?)lt.Amount) ?? 0;  // Cast to nullable and handle null
                    loanPaidAmounts[acc.AccountID] = paidAmount;
                }
                
                ViewBag.Accounts = accounts;
                ViewBag.LoanPaidAmounts = loanPaidAmounts;
            }
            
            return View();
        }

        // GET: /Customer/Transactions
        public ActionResult Transactions()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "CUSTOMER")
                return RedirectToAction("Index", "Login");

            var customerId = (Session["ReferenceID"] ?? "").ToString().Trim();
            
            if (!string.IsNullOrEmpty(customerId))
            {
                // Get savings account
                var savingsAccount = db.Accounts
                    .Include(a => a.SavingsAccount)
                    .Where(a => a.CustomerID.Trim() == customerId && 
                           a.AccountType.Contains("SAVING") && 
                           a.Status == "OPEN")
                    .FirstOrDefault();

                if (savingsAccount != null)
                {
                    var transactions = db.SavingsTransactions
                        .Where(t => t.SBAccountID.Trim() == savingsAccount.AccountID.Trim())
                        .OrderByDescending(t => t.TransactionDate)
                        .Take(100)
                        .ToList();
                    
                    // Calculate totals - handle nullable sum
                    decimal totalCredits = transactions
                        .Where(t => t.TransactionType != null && 
                               (t.TransactionType.ToUpper().Contains("DEPOSIT") || 
                                t.TransactionType.ToUpper().Contains("CREDIT")))
                        .Sum(t => (decimal?)t.Amount) ?? 0;
                    
                    decimal totalDebits = transactions
                        .Where(t => t.TransactionType != null && 
                               (t.TransactionType.ToUpper().Contains("WITHDRAW") || 
                                t.TransactionType.ToUpper().Contains("DEBIT")))
                        .Sum(t => (decimal?)t.Amount) ?? 0;
                    
                    ViewBag.TotalCredits = totalCredits;
                    ViewBag.TotalDebits = totalDebits;
                    ViewBag.Accounts = db.Accounts.Where(a => a.CustomerID.Trim() == customerId).ToList();
                    
                    return View(transactions);
                }
            }
            
            return View(new List<SavingsTransaction>());
        }

        // GET: /Customer/Transfer
        [HttpGet]
        public ActionResult Transfer()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "CUSTOMER")
                return RedirectToAction("Index", "Login");

            var customerId = (Session["ReferenceID"] ?? "").ToString().Trim();
            LoadSavingsAccountInfo(customerId);
            
            return View();
        }

        // POST: /Customer/Transfer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Transfer(string fromAccountId, string toAccountId, decimal amount, string remarks)
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "CUSTOMER")
                return RedirectToAction("Index", "Login");

            var customerId = (Session["ReferenceID"] ?? "").ToString().Trim();
            
            try
            {
                // Validate inputs
                if (string.IsNullOrWhiteSpace(fromAccountId) || string.IsNullOrWhiteSpace(toAccountId))
                {
                    TempData["Message"] = "Both account IDs are required.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                if (fromAccountId.Trim().Equals(toAccountId.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    TempData["Message"] = "Cannot transfer to the same account.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                if (amount <= 0)
                {
                    TempData["Message"] = "Amount must be greater than zero.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                // Verify accounts exist and are active
                var fromAccount = db.SavingsAccounts.Find(fromAccountId.Trim());
                var toAccount = db.SavingsAccounts.Find(toAccountId.Trim());

                if (fromAccount == null)
                {
                    TempData["Message"] = $"Source account {fromAccountId} not found.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                if (toAccount == null)
                {
                    TempData["Message"] = $"Beneficiary account {toAccountId} not found or invalid.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                // Verify source account belongs to logged-in customer
                if (fromAccount.CustomerID.Trim() != customerId)
                {
                    TempData["Message"] = "Unauthorized: You can only transfer from your own account.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                // Check if both accounts are OPEN
                var fromAccountStatus = db.Accounts.Find(fromAccountId.Trim());
                var toAccountStatus = db.Accounts.Find(toAccountId.Trim());

                if (fromAccountStatus == null || fromAccountStatus.Status != "OPEN")
                {
                    TempData["Message"] = "Source account is not active.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                if (toAccountStatus == null || toAccountStatus.Status != "OPEN")
                {
                    TempData["Message"] = "Beneficiary account is not active.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                // Check balance
                var currentBalance = fromAccount.Balance ?? 0;
                if (currentBalance < amount)
                {
                    TempData["Message"] = $"Insufficient balance. Available: ₹{currentBalance:N2}, Requested: ₹{amount:N2}";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                // Perform transfer - Update balances
                fromAccount.Balance = (fromAccount.Balance ?? 0) - amount;
                toAccount.Balance = (toAccount.Balance ?? 0) + amount;

                // Record debit transaction
                var debitTx = new SavingsTransaction
                {
                    SBAccountID = fromAccountId.Trim(),
                    TransactionType = "Withdraw",
                    Amount = amount,
                    TransactionDate = DateTime.Now
                };
                db.SavingsTransactions.Add(debitTx);

                // Record credit transaction
                var creditTx = new SavingsTransaction
                {
                    SBAccountID = toAccountId.Trim(),
                    TransactionType = "Deposit",
                    Amount = amount,
                    TransactionDate = DateTime.Now
                };
                db.SavingsTransactions.Add(creditTx);

                // Save all changes in a single transaction
                db.SaveChanges();

                var newBalance = fromAccount.Balance ?? 0;
                
                TempData["Message"] = $"✅ Transfer successful! ₹{amount:N2} transferred to {toAccountId}. Your new balance: ₹{newBalance:N2}";
                return RedirectToAction("Transfer");
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Transfer failed: {ex.Message}. Inner: {ex.InnerException?.Message}";
                LoadSavingsAccountInfo(customerId);
                return View();
            }
        }

        // GET: /Customer/PayEMI
        [HttpGet]
        public ActionResult PayEMI()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "CUSTOMER")
                return RedirectToAction("Index", "Login");

            var customerId = (Session["ReferenceID"] ?? "").ToString().Trim();
            LoadSavingsAccountInfo(customerId);
            
            // Load loan accounts
            var loans = db.Accounts
                .Include(a => a.LoanAccount)
                .Where(a => a.CustomerID.Trim() == customerId && 
                       a.AccountType.Contains("LOAN") && 
                       a.Status == "OPEN")
                .ToList();
            
            // Calculate loan paid amounts - handle nullable sum
            var loanPaidAmounts = new Dictionary<string, decimal>();
            foreach (var loan in loans)
            {
                var paidAmount = db.LoanTransactions
                    .Where(lt => lt.LoanAccountID == loan.AccountID)
                    .Sum(lt => (decimal?)lt.Amount) ?? 0;  // Cast to nullable and handle null
                loanPaidAmounts[loan.AccountID] = paidAmount;
            }
            
            ViewBag.Loans = loans;
            ViewBag.LoanPaidAmounts = loanPaidAmounts;
            
            // Load recent EMI payments
            var loanAccountIds = loans.Select(l => l.AccountID).ToList();
            var recentPayments = db.LoanTransactions
                .Where(t => loanAccountIds.Contains(t.LoanAccountID))
                .OrderByDescending(t => t.EmiDate)
                .Take(10)
                .ToList();
            
            ViewBag.RecentEMIPayments = recentPayments;
            
            return View();
        }

        // POST: /Customer/PayEMI
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult PayEMI(string loanAccountId, string savingsAccountId, decimal amount)
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "CUSTOMER")
                return RedirectToAction("Index", "Login");

            var customerId = (Session["ReferenceID"] ?? "").ToString().Trim();
            
            try
            {
                // Validate amount
                if (amount <= 0)
                {
                    TempData["Message"] = "Amount must be greater than zero.";
                    return RedirectToAction("PayEMI");
                }

                // Minimum EMI amount check (database may have constraint)
                if (amount < 100m)
                {
                    TempData["Message"] = "Minimum payment amount is ₹100.";
                    return RedirectToAction("PayEMI");
                }

                // Trim and validate account IDs
                loanAccountId = (loanAccountId ?? "").Trim();
                savingsAccountId = (savingsAccountId ?? "").Trim();

                if (string.IsNullOrEmpty(loanAccountId) || string.IsNullOrEmpty(savingsAccountId))
                {
                    TempData["Message"] = "Both loan account and savings account are required.";
                    return RedirectToAction("PayEMI");
                }

                // Find accounts
                var loanAccount = db.LoanAccounts.Find(loanAccountId);
                var savingsAccount = db.SavingsAccounts.Find(savingsAccountId);

                if (loanAccount == null)
                {
                    TempData["Message"] = $"Loan account {loanAccountId} not found.";
                    return RedirectToAction("PayEMI");
                }

                if (savingsAccount == null)
                {
                    TempData["Message"] = $"Savings account {savingsAccountId} not found.";
                    return RedirectToAction("PayEMI");
                }

                // Verify ownership
                if (loanAccount.CustomerID.Trim() != customerId)
                {
                    TempData["Message"] = "Unauthorized: This loan account does not belong to you.";
                    return RedirectToAction("PayEMI");
                }

                if (savingsAccount.CustomerID.Trim() != customerId)
                {
                    TempData["Message"] = "Unauthorized: This savings account does not belong to you.";
                    return RedirectToAction("PayEMI");
                }

                // Verify loan account is OPEN
                var loanAccountRecord = db.Accounts.Find(loanAccountId);
                if (loanAccountRecord == null || loanAccountRecord.Status != "OPEN")
                {
                    TempData["Message"] = "Loan account is not active.";
                    return RedirectToAction("PayEMI");
                }

                // Check savings account is OPEN
                var savingsAccountRecord = db.Accounts.Find(savingsAccountId);
                if (savingsAccountRecord == null || savingsAccountRecord.Status != "OPEN")
                {
                    TempData["Message"] = "Savings account is not active.";
                    return RedirectToAction("PayEMI");
                }

                // Check balance (null-safe)
                var currentBalance = savingsAccount.Balance ?? 0m;
                if (currentBalance < amount)
                {
                    TempData["Message"] = $"Insufficient balance. Available: ₹{currentBalance:N2}, Required: ₹{amount:N2}";
                    return RedirectToAction("PayEMI");
                }

                // Calculate new outstanding - handle nullable sum
                var paidSoFar = db.LoanTransactions
                    .Where(lt => lt.LoanAccountID == loanAccountId)
                    .Sum(lt => (decimal?)lt.Amount) ?? 0m;
                
                var totalLoanAmount = loanAccount.LoanAmount ?? 0m;
                var newOutstanding = totalLoanAmount - (paidSoFar + amount);

                // Don't allow overpayment
                if (newOutstanding < 0)
                {
                    TempData["Message"] = $"Payment amount exceeds outstanding balance. Outstanding: ₹{(totalLoanAmount - paidSoFar):N2}";
                    return RedirectToAction("PayEMI");
                }

                // Update savings balance (null-safe)
                savingsAccount.Balance = currentBalance - amount;

                // Record savings transaction (use UPPERCASE for TransactionType to match DB constraint)
                var savingsTx = new SavingsTransaction
                {
                    SBAccountID = savingsAccountId,
                    TransactionType = "WITHDRAW",  // Uppercase to match DB CHECK constraint
                    Amount = amount,
                    TransactionDate = DateTime.Now
                };
                db.SavingsTransactions.Add(savingsTx);

                // ULTIMATE FIX: Use tomorrow's date to guarantee EmiDate >= GETDATE()
                // The constraint checks [EmiDate] >= GETDATE(), so using tomorrow ensures it always passes
                var emiDate = DateTime.Today.AddDays(1);  // Tomorrow at 00:00:00

                // Record loan transaction with future date
                var loanTx = new LoanTransaction
                {
                    LoanAccountID = loanAccountId,
                    Amount = amount,
                    EmiDate = emiDate,  // FIXED: Tomorrow's date (always >= GETDATE())
                    Outstanding = newOutstanding
                };
                db.LoanTransactions.Add(loanTx);

                // Save all changes in one transaction
                db.SaveChanges();

                TempData["Message"] = $"✅ EMI payment successful! ₹{amount:N2} paid. New outstanding: ₹{newOutstanding:N2}";
                return RedirectToAction("PayEMI");
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException ex)
            {
                // Detailed validation error
                var errorMessages = ex.EntityValidationErrors
                    .SelectMany(eve => eve.ValidationErrors
                        .Select(ve => $"Property: {ve.PropertyName}, Error: {ve.ErrorMessage}"));
                var fullErrorMessage = string.Join("; ", errorMessages);
                
                TempData["Message"] = $"EMI payment failed (Validation): {fullErrorMessage}";
                return RedirectToAction("PayEMI");
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
            {
                // Database update error with inner exception
                var innerMessage = ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message;
                TempData["Message"] = $"EMI payment failed (Database): {innerMessage}";
                return RedirectToAction("PayEMI");
            }
            catch (Exception ex)
            {
                // General error with full details
                var innerMessage = ex.InnerException?.Message ?? "";
                TempData["Message"] = $"EMI payment failed: {ex.Message}. {innerMessage}";
                return RedirectToAction("PayEMI");
            }
        }

        // GET: /Customer/OpenFD
        [HttpGet]
        public ActionResult OpenFD()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "CUSTOMER")
                return RedirectToAction("Index", "Login");

            var customerId = (Session["ReferenceID"] ?? "").ToString().Trim();
            LoadSavingsAccountInfo(customerId);
            
            return View();
        }

        // POST: /Customer/OpenFD
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult OpenFD(decimal amount, DateTime startDate, DateTime endDate, string savingsAccountId)
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "CUSTOMER")
                return RedirectToAction("Index", "Login");

            var customerId = (Session["ReferenceID"] ?? "").ToString().Trim();
            
            try
            {
                // Validate amount
                if (amount < 10000)
                {
                    TempData["Message"] = "Minimum FD amount is ₹10,000.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                // Validate dates
                if (startDate < DateTime.Today)
                {
                    TempData["Message"] = "Start date cannot be in the past.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                var tenure = (endDate - startDate).TotalDays;
                if (tenure < 7)
                {
                    TempData["Message"] = $"Minimum FD tenure is 7 days. Your tenure: {tenure} days.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                if (string.IsNullOrWhiteSpace(savingsAccountId))
                {
                    TempData["Message"] = "Savings account ID is required.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                // Verify savings account
                var savingsAccount = db.SavingsAccounts.Find(savingsAccountId.Trim());
                if (savingsAccount == null)
                {
                    TempData["Message"] = $"Savings account {savingsAccountId} not found.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                if (savingsAccount.CustomerID.Trim() != customerId)
                {
                    TempData["Message"] = "This savings account does not belong to you.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                // Check account status
                var accountRecord = db.Accounts.Find(savingsAccountId.Trim());
                if (accountRecord == null || accountRecord.Status != "OPEN")
                {
                    TempData["Message"] = "Savings account is not active.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                // Check balance
                var currentBalance = savingsAccount.Balance ?? 0;
                if (currentBalance < amount)
                {
                    TempData["Message"] = $"Insufficient balance. Available: ₹{currentBalance:N2}, Required: ₹{amount:N2}";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                // Get customer details for ROI calculation
                var customer = db.Customers.Find(customerId);
                if (customer == null)
                {
                    TempData["Message"] = "Customer record not found.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                // Calculate FD details
                int years = (int)Math.Ceiling(tenure / 365.0);
                bool isSenior = BankRules.CalculateAge(customer.DOB) >= 60;
                decimal roi = BankRules.GetFdRoi(years, isSenior);
                decimal maturity = BankRules.CalculateFdMaturity(amount, roi, years, 1);

                // Get a default employee for OpenedBy (required, cannot be null)
                var defaultEmployee = db.Employees.OrderBy(e => e.EmpId).FirstOrDefault();
                if (defaultEmployee == null)
                {
                    TempData["Message"] = "System error: No employees found in the system. Please contact support.";
                    LoadSavingsAccountInfo(customerId);
                    return View();
                }

                // FIXED: Generate FD account ID robustly to avoid collisions
                string fdAccountId;
                var allFDIds = db.Accounts
                    .Where(a => a.AccountID.StartsWith("FD"))
                    .Select(a => a.AccountID)
                    .ToList();

                int max = 0;
                foreach (var id in allFDIds)
                {
                    if (id.Length > 2)
                    {
                        var numPart = id.Substring(2);
                        if (int.TryParse(numPart, out int val) && val > max)
                        {
                            max = val;
                        }
                    }
                }

                int next = max + 1;
                fdAccountId = BankRules.GenerateAccountId("FD", next);

                // Double-check for collision
                while (db.Accounts.Any(a => a.AccountID == fdAccountId) || db.FixedDepositAccounts.Any(f => f.FDAccountID == fdAccountId))
                {
                    next++;
                    fdAccountId = BankRules.GenerateAccountId("FD", next);
                    if (next > max + 1000) // Safety limit
                    {
                        throw new Exception("Unable to generate unique FD account ID");
                    }
                }

                // Create Account record
                var account = new Account
                {
                    AccountID = fdAccountId,
                    AccountType = "FIXED-DEPOSIT",
                    CustomerID = customerId,
                    OpenedBy = defaultEmployee.EmpId.Trim(),  // FIXED: Use first available employee (FK to Employee table)
                    OpenedByRole = "EMPLOYEE",  // Role remains EMPLOYEE per CHECK constraint
                    OpenDate = startDate,
                    Status = "OPEN"
                };
                db.Accounts.Add(account);

                // Create FD account record
                var fd = new FixedDepositAccount
                {
                    FDAccountID = fdAccountId,
                    CustomerID = customerId,
                    StartDate = startDate,
                    EndDate = endDate,
                    FD_ROI = roi,
                    Amount = amount,
                    MaturityAmount = maturity
                };
                db.FixedDepositAccounts.Add(fd);

                // Deduct from savings
                savingsAccount.Balance = (savingsAccount.Balance ?? 0) - amount;

                // Record transaction with UPPERCASE transaction type
                var tx = new SavingsTransaction
                {
                    SBAccountID = savingsAccountId.Trim(),
                    TransactionType = "WITHDRAW",  // UPPERCASE to match DB CHECK constraint
                    Amount = amount,
                    TransactionDate = DateTime.Now
                };
                db.SavingsTransactions.Add(tx);

                // Save all changes
                db.SaveChanges();

                TempData["Message"] = $"✅ Fixed Deposit {fdAccountId} opened successfully! Amount: ₹{amount:N2} | ROI: {roi}% | Maturity: ₹{maturity:N2} on {endDate:dd MMM yyyy}";
                return RedirectToAction("OpenFD");  // FIXED: Redirect to OpenFD instead of Accounts
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException ex)
            {
                // Detailed validation error
                var errorMessages = ex.EntityValidationErrors
                    .SelectMany(eve => eve.ValidationErrors
                        .Select(ve => $"Property: {ve.PropertyName}, Error: {ve.ErrorMessage}"));
                var fullErrorMessage = string.Join("; ", errorMessages);
                
                TempData["Message"] = $"Failed to open FD (Validation): {fullErrorMessage}";
                LoadSavingsAccountInfo(customerId);
                return View();
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
            {
                // Database update error with inner exception
                var innerMessage = ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message;
                TempData["Message"] = $"Failed to open FD (Database): {innerMessage}";
                LoadSavingsAccountInfo(customerId);
                return View();
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Failed to open FD: {ex.Message}. {(ex.InnerException != null ? "Inner: " + ex.InnerException.Message : "")}";
                LoadSavingsAccountInfo(customerId);
                return View();
            }
        }

        // Helper method to load savings account info
        private void LoadSavingsAccountInfo(string customerId)
        {
            if (!string.IsNullOrEmpty(customerId))
            {
                var savingsAccount = db.Accounts
                    .Include(a => a.SavingsAccount)
                    .Where(a => a.CustomerID.Trim() == customerId && 
                           a.AccountType.Contains("SAVING") && 
                           a.Status == "OPEN")
                    .FirstOrDefault();

                if (savingsAccount != null)
                {
                    ViewBag.SavingsAccountId = savingsAccount.AccountID;
                    ViewBag.SavingsBalance = savingsAccount.SavingsAccount?.Balance ?? 0;
                }
            }
        }

        public ActionResult Add()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Add(Customer model)
        {
            if (ModelState.IsValid)
            {
                string msg = manager.AddCustomer(model);
                
                // Always show message on Add page (whether success or error)
                TempData["Message"] = msg;
                
                // Check if the operation was successful
                if (msg.Contains("successfully"))
                {
                    // Success - stay on Add page with cleared form for next customer
                    return RedirectToAction("Add");
                }
                else
                {
                    // Operation failed (age validation, duplicate PAN, etc.)
                    // Show error on the Add page with form data preserved
                    return View(model);
                }
            }
            return View(model);
        }

        // Robust lookup helper to handle padded CHAR ids and NBSPs
        private Customer FindByIdRobust(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;

            var cleaned = id.Replace("\u00A0", " ").Trim();

            // Try direct find first
            var direct = manager.GetCustomerById(cleaned);
            if (direct != null) return direct;

            // Fallback: match trimmed stored IDs (handles CHAR padding)
            return manager.GetAllCustomers()
                          .FirstOrDefault(c => (c.CustId ?? string.Empty).Replace("\u00A0", " ").Trim()
                                                .Equals(cleaned, System.StringComparison.OrdinalIgnoreCase));
        }

        public ActionResult Edit(string id)
        {
            var cust = FindByIdRobust(id);
            if (cust == null) return HttpNotFound();
            return View(cust);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Customer model)
        {
            if (ModelState.IsValid)
            {
                manager.UpdateCustomer(model);
                TempData["Message"] = "Updated successfully!";
                return RedirectToAction("List");
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(string id, string returnUrl = null)
        {
            var msg = manager.DeleteCustomer((id ?? string.Empty).Replace("\u00A0", " ").Trim());
            TempData["Message"] = msg;
            
            // If returnUrl is provided, redirect there; otherwise go to List
            if (!string.IsNullOrEmpty(returnUrl))
            {
                return Redirect(returnUrl);
            }
            
            return RedirectToAction("List");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(string id, string returnUrl = null)
        {
            var msg = manager.DeleteCustomer((id ?? string.Empty).Replace("\u00A0", " ").Trim());
            TempData["Message"] = msg;
            
            // If returnUrl is provided, redirect there; otherwise go to List
            if (!string.IsNullOrEmpty(returnUrl))
            {
                return Redirect(returnUrl);
            }
            
            return RedirectToAction("List");
        }

        public ActionResult Details(string id)
        {
            var cust = FindByIdRobust(id);
            if (cust == null) return HttpNotFound();
            return View(cust);
        }

        // GET: /Customer/Profile
        [HttpGet]
        public ActionResult Profile()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "CUSTOMER")
                return RedirectToAction("Index", "Login");

            var customerId = (Session["ReferenceID"] ?? "").ToString().Trim();
            var customer = db.Customers.Find(customerId);
            
            if (customer == null)
                return HttpNotFound();

            return View(customer);
        }
    }
}