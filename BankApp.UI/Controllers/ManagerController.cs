using BankApp.BLL;
using BankApp.DAL;
using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;

namespace BankApp.UI.Controllers
{
    public class ManagerController : Controller
    {
        private readonly BankDBEntities1 db = new BankDBEntities1();
        private readonly EmployeeManager empMgr = new EmployeeManager();
        private readonly AccountManager accountMgr = new AccountManager();

        public ActionResult Dashboard()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "MANAGER")
                return RedirectToAction("Index", "Login");

            ViewBag.User = Session["UserName"];

            // Dashboard stats
            ViewBag.TotalCustomers = db.Customers.Count();
            ViewBag.TotalAccounts = db.Accounts.Count();
            ViewBag.TotalSavingsAccounts = db.SavingsAccounts.Count();
            ViewBag.TotalLoans = db.LoanAccounts.Count();
            ViewBag.TotalLoanAmount = db.LoanAccounts.Sum(l => (decimal?)l.LoanAmount) ?? 0;
            ViewBag.TotalDeposits = db.SavingsTransactions
                .Where(t => t.TransactionType == "Deposit" || t.TransactionType == "DEPOSIT")
                .Sum(t => (decimal?)t.Amount) ?? 0;

            ViewBag.RecentCustomers = db.Customers.OrderByDescending(c => c.CustId).Take(5).ToList();
            ViewBag.RecentTransactions = db.SavingsTransactions.OrderByDescending(t => t.TransactionId).Take(5).ToList();

            // Employees for table
            ViewBag.Employees = empMgr.GetAllEmployees();

            // Departments for dropdown (SelectList)
            ViewBag.Departments = new SelectList(db.Departments.OrderBy(d => d.DeptName).ToList(), "DeptId", "DeptName");

            // Customers for embedded dashboard table
            ViewBag.Customers = db.Customers.OrderBy(c => c.CustName).ToList();

            return View();
        }

        // Reuse existing Customer list view for managers
        public ActionResult Customers(string searchTerm = "")
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "MANAGER")
                return RedirectToAction("Index", "Login");

            var custMgr = new CustomerManager();

            var customers = string.IsNullOrWhiteSpace(searchTerm)
                ? custMgr.GetAllCustomers()
                : custMgr.Search(searchTerm);

            ViewBag.SearchTerm = searchTerm;
            // Pass the return URL for manager context
            ViewBag.ReturnUrl = Url.Action("Customers", "Manager");
            return View("~/Views/Customer/List.cshtml", customers);
        }

        // Open Account UI
        [HttpGet]
        public ActionResult OpenAccount()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "MANAGER")
                return RedirectToAction("Index", "Login");

            // No longer need employees list - manager uses their own ID
            return View();
        }

        // Manage Accounts - lists all accounts with related details (savings/fd/loan)
        [HttpGet]
        public ActionResult ManageAccounts()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "MANAGER")
                return RedirectToAction("Index", "Login");

            // include related entities for display
            var accounts = db.Accounts
                .Include(a => a.Customer)
                .Include(a => a.Employee)
                .Include(a => a.SavingsAccount)
                .Include(a => a.FixedDepositAccount)
                .Include(a => a.LoanAccount)
                .OrderBy(a => a.AccountID)
                .ToList();

            // Provide employees for optional "closer" selection in the view
            ViewBag.Employees = empMgr.GetAllEmployees();

            return View(accounts);
        }

        // Open Savings (by PAN) - Manager always uses their own ID
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult OpenSavings(string pan, decimal initialDeposit)
        {
            if (string.IsNullOrWhiteSpace(pan))
            {
                TempData["Message"] = "PAN is required.";
                return RedirectToAction("OpenAccount");
            }

            var panNorm = pan.Trim().ToUpperInvariant();
            var customer = db.Customers.FirstOrDefault(c => c.Pan != null && c.Pan.Trim().ToUpper() == panNorm);
            if (customer == null)
            {
                TempData["Message"] = "Customer with the provided PAN not found.";
                return RedirectToAction("OpenAccount");
            }

            // FIXED: Check if manager ID exists in Employee table
            string managerId = (Session["ReferenceID"] ?? string.Empty).ToString().Trim();
            
            if (string.IsNullOrEmpty(managerId))
            {
                TempData["Message"] = "Invalid manager session.";
                return RedirectToAction("OpenAccount");
            }

            // Verify manager exists in Employee table (OpenedBy has FK to Employee)
            var managerAsEmployee = db.Employees.Find(managerId);
            if (managerAsEmployee == null)
            {
                // Manager ID doesn't exist in Employee table - use first available employee
                var defaultEmployee = db.Employees.OrderBy(e => e.EmpId).FirstOrDefault();
                if (defaultEmployee == null)
                {
                    TempData["Message"] = "System error: No employees found. Please contact administrator.";
                    return RedirectToAction("OpenAccount");
                }
                managerId = defaultEmployee.EmpId.Trim();
            }

            // Role is always EMPLOYEE per database CHECK constraint
            string openedByRole = "EMPLOYEE";

            var msg = accountMgr.OpenSavings(customer.CustId.Trim(), initialDeposit, managerId, openedByRole);
            TempData["Message"] = msg;
            
            return RedirectToAction("OpenAccount");
        }

        // Open Fixed Deposit - Manager always uses their own ID
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult OpenFixedDeposit(string pan, decimal amount, DateTime startDate, DateTime endDate)
        {
            if (string.IsNullOrWhiteSpace(pan))
            {
                TempData["Message"] = "PAN is required.";
                return RedirectToAction("OpenAccount");
            }

            var panNorm = pan.Trim().ToUpperInvariant();
            var customer = db.Customers.FirstOrDefault(c => c.Pan != null && c.Pan.Trim().ToUpper() == panNorm);
            if (customer == null)
            {
                TempData["Message"] = "Customer with the provided PAN not found.";
                return RedirectToAction("OpenAccount");
            }

            // FIXED: Check if manager ID exists in Employee table
            string managerId = (Session["ReferenceID"] ?? string.Empty).ToString().Trim();
            
            if (string.IsNullOrEmpty(managerId))
            {
                TempData["Message"] = "Invalid manager session.";
                return RedirectToAction("OpenAccount");
            }

            // Verify manager exists in Employee table (OpenedBy has FK to Employee)
            var managerAsEmployee = db.Employees.Find(managerId);
            if (managerAsEmployee == null)
            {
                // Manager ID doesn't exist in Employee table - use first available employee
                var defaultEmployee = db.Employees.OrderBy(e => e.EmpId).FirstOrDefault();
                if (defaultEmployee == null)
                {
                    TempData["Message"] = "System error: No employees found. Please contact administrator.";
                    return RedirectToAction("OpenAccount");
                }
                managerId = defaultEmployee.EmpId.Trim();
            }

            var msg = accountMgr.OpenFixedDeposit(customer.CustId.Trim(), amount, startDate, endDate, managerId);
            TempData["Message"] = msg;
            
            return RedirectToAction("OpenAccount");
        }

        // Open Loan - Manager always uses their own ID
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult OpenLoan(string pan, decimal loanAmount, int tenureMonths, decimal monthlyIncome)
        {
            if (string.IsNullOrWhiteSpace(pan))
            {
                TempData["Message"] = "PAN is required.";
                return RedirectToAction("OpenAccount");
            }

            var panNorm = pan.Trim().ToUpperInvariant();
            var customer = db.Customers.FirstOrDefault(c => c.Pan != null && c.Pan.Trim().ToUpper() == panNorm);
            if (customer == null)
            {
                TempData["Message"] = "Customer with the provided PAN not found.";
                return RedirectToAction("OpenAccount");
            }

            // FIXED: Check if manager ID exists in Employee table
            string managerId = (Session["ReferenceID"] ?? string.Empty).ToString().Trim();
            
            if (string.IsNullOrEmpty(managerId))
            {
                TempData["Message"] = "Invalid manager session.";
                return RedirectToAction("OpenAccount");
            }

            // Verify manager exists in Employee table (OpenedBy has FK to Employee)
            var managerAsEmployee = db.Employees.Find(managerId);
            if (managerAsEmployee == null)
            {
                // Manager ID doesn't exist in Employee table - use first available employee
                var defaultEmployee = db.Employees.OrderBy(e => e.EmpId).FirstOrDefault();
                if (defaultEmployee == null)
                {
                    TempData["Message"] = "System error: No employees found. Please contact administrator.";
                    return RedirectToAction("OpenAccount");
                }
                managerId = defaultEmployee.EmpId.Trim();
            }
            
            var msg = accountMgr.OpenLoan(customer.CustId.Trim(), loanAmount, tenureMonths, monthlyIncome, managerId);
            TempData["Message"] = msg;
            
            return RedirectToAction("OpenAccount");
        }

        [HttpPost]
        public ActionResult AddEmployee(Employee model)
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "MANAGER")
                return RedirectToAction("Index", "Login");

            if (!ModelState.IsValid)
            {
                // Return to AddEmployee page with validation errors
                ViewBag.Departments = new SelectList(db.Departments.OrderBy(d => d.DeptName).ToList(), "DeptId", "DeptName");
                return View(model);
            }

            var mgr = new EmployeeManager();
            var msg = mgr.AddEmployee(model.EmpId, model.EmployeeName, model.Password, model.DeptId, model.Pan);
            TempData["Message"] = msg;
            
            // FIXED: Redirect back to AddEmployee page to show the message
            return RedirectToAction("AddEmployee");
        }

        // POST: manager closing account from ManageAccounts
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CloseAccount(string accountId, string closerEmpId = null, bool forceWriteOff = false)
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "MANAGER")
                return RedirectToAction("Index", "Login");

            if (string.IsNullOrWhiteSpace(accountId))
            {
                TempData["Message"] = "Account id required.";
                return RedirectToAction("ManageAccounts");
            }

            var cleanedAcc = accountId.Trim();

            // resolve closer identity: prefer provided closerEmpId, otherwise use manager ReferenceID
            string closedBy = (closerEmpId ?? (Session["ReferenceID"] ?? string.Empty).ToString()).Trim();

            // Server-side validation for small savings balance write-off
            try
            {
                // load account and savings account
                var acc = db.Accounts.Find(cleanedAcc);
                if (acc == null)
                {
                    TempData["Message"] = "Account not found.";
                    return RedirectToAction("ManageAccounts");
                }

                if (acc.AccountType != null && acc.AccountType.ToUpper().Contains("SAV"))
                {
                    var sb = db.SavingsAccounts.Find(cleanedAcc);
                    var bal = sb?.Balance ?? 0m;
                    if (bal > 0m && bal < 100m && !forceWriteOff)
                    {
                        TempData["Message"] = $"Account {cleanedAcc} has a small balance (₹{bal:N2}). Check the \"Write-off small balance\" box to confirm close.";
                        return RedirectToAction("ManageAccounts");
                    }
                }
            }
            catch
            {
                TempData["Message"] = "Unable to validate account state. Try again or contact administrator.";
                return RedirectToAction("ManageAccounts");
            }

            var msg = accountMgr.CloseAccount(cleanedAcc, closedBy);
            TempData["Message"] = msg;
            return RedirectToAction("ManageAccounts");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RemoveEmployee(string empId)
        {
            if (string.IsNullOrWhiteSpace(empId))
            {
                TempData["Message"] = "Invalid employee id.";
                return RedirectToAction("Dashboard");
            }

            var cleanedId = empId.Trim();

            // Choose a reassign target: prefer the current manager's ReferenceID if it is a valid employee
            string reassignTo = null;
            try
            {
                var mgrRef = (Session["ReferenceID"] ?? string.Empty).ToString().Trim();
                if (!string.IsNullOrEmpty(mgrRef))
                {
                    // ensure mgrRef exists as an employee and is not the same as the one being removed
                    if (db.Employees.Any(e => (e.EmpId ?? string.Empty).Trim().Equals(mgrRef, StringComparison.OrdinalIgnoreCase)
                                             && !(e.EmpId ?? string.Empty).Trim().Equals(cleanedId, StringComparison.OrdinalIgnoreCase)))
                    {
                        reassignTo = mgrRef;
                    }
                }
            }
            catch
            {
                // ignore and proceed without reassign target
            }

            try
            {
                var msg = empMgr.RemoveEmployee(cleanedId, reassignTo);
                TempData["Message"] = msg;
            }
            catch (Exception)
            {
                TempData["Message"] = "Failed to remove employee. Contact administrator.";
            }

            return RedirectToAction("Dashboard");
        }

        // GET: /Manager/AddEmployee  (new dedicated employee add page)
        [HttpGet]
        public ActionResult AddEmployee()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "MANAGER")
                return RedirectToAction("Index", "Login");

            ViewBag.Departments = new SelectList(db.Departments.OrderBy(d => d.DeptName).ToList(), "DeptId", "DeptName");
            return View();
        }

        // GET: /Manager/Add  -> redirect to Customer Add (reuse Customer controller/view)
        [HttpGet]
        public ActionResult Add()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "MANAGER")
                return RedirectToAction("Index", "Login");

            // Redirect to CustomerController.Add so the form and POST logic remain centralized
            return RedirectToAction("Add", "Customer");
        }

        // POST: /Manager/AddCustomer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddCustomer(Customer model)
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "MANAGER")
                return RedirectToAction("Index", "Login");

            if (!ModelState.IsValid)
            {
                // return the same view so validation messages can be shown
                return View(model);
            }

            var custMgr = new CustomerManager();
            var msg = custMgr.AddCustomer(model);
            
            // Always show message on Add page (whether success or error)
            TempData["Message"] = msg;
            
            // Check if the operation was successful
            if (msg.Contains("successfully"))
            {
                // Success - redirect back to Add Customer page for next customer
                return RedirectToAction("Add", "Customer");
            }
            else
            {
                // Operation failed (age validation, duplicate PAN, etc.)
                // Show error on the AddCustomer page
                return View("~/Views/Customer/Add.cshtml", model);
            }
        }

        // Deposit / Withdraw
        [HttpGet]
        public ActionResult DepositWithdraw()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "MANAGER")
                return RedirectToAction("Index", "Login");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DepositWithdraw(string sbAccountId, decimal amount, string actionType)
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "MANAGER")
                return RedirectToAction("Index", "Login");

            if (string.IsNullOrWhiteSpace(sbAccountId))
            {
                TempData["Message"] = "Account id required.";
                return RedirectToAction("DepositWithdraw");
            }

            if (amount <= 0)
            {
                TempData["Message"] = "Amount must be greater than zero.";
                return RedirectToAction("DepositWithdraw");
            }

            string managerId = (Session["ReferenceID"] ?? string.Empty).ToString();
            string msg;

            if (string.Equals(actionType, "Deposit", StringComparison.OrdinalIgnoreCase))
            {
                msg = accountMgr.DepositToSavings(sbAccountId.Trim(), amount, managerId);
            }
            else if (string.Equals(actionType, "Withdraw", StringComparison.OrdinalIgnoreCase))
            {
                msg = accountMgr.WithdrawFromSavings(sbAccountId.Trim(), amount, managerId);
            }
            else
            {
                msg = "Unknown action.";
            }

            TempData["Message"] = msg;
            TempData["LastAccountId"] = sbAccountId.Trim();
            return RedirectToAction("DepositWithdraw");
        }

        // Transactions listing (optionally filter by SB account id)
        [HttpGet]
        public ActionResult Transactions(string sbAccountId = "")
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "MANAGER")
                return RedirectToAction("Index", "Login");

            var q = db.SavingsTransactions.Include(t => t.SavingsAccount).AsQueryable();
            if (!string.IsNullOrWhiteSpace(sbAccountId))
            {
                q = q.Where(t => t.SBAccountID != null && t.SBAccountID.Trim().Equals(sbAccountId.Trim(), StringComparison.OrdinalIgnoreCase));
                ViewBag.FilterAccount = sbAccountId.Trim();
            }

            var txs = q.OrderByDescending(t => t.TransactionDate).ThenByDescending(t => t.TransactionId).Take(200).ToList();
            return View(txs);
        }
    }
}