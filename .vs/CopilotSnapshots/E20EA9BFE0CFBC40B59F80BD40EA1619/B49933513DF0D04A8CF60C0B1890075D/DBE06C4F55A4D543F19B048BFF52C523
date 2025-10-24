using BankApp.BLL;
using BankApp.DAL;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace BankApp.UI.Controllers
{
    public class EmployeeController : Controller
    {
        private readonly BankDBEntities1 db = new BankDBEntities1();
        private readonly AccountManager accountMgr = new AccountManager();

        // GET: Employee/Dashboard
        public ActionResult Dashboard()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "EMPLOYEE")
            {
                return RedirectToAction("Index", "Login");
            }

            ViewBag.User = Session["UserName"];
            return View();
        }

        // Open Account UI for employee
        [HttpGet]
        public ActionResult OpenAccount()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "EMPLOYEE")
                return RedirectToAction("Index", "Login");

            return View();
        }

        // Open Savings (employee) - FIXED: redirect back to OpenAccount to show message
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult OpenSavings(string pan, decimal initialDeposit)
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "EMPLOYEE")
                return RedirectToAction("Index", "Login");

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

            if (initialDeposit <= 0)
            {
                TempData["Message"] = "Initial deposit must be greater than zero.";
                return RedirectToAction("OpenAccount");
            }

            string empId = (Session["ReferenceID"] ?? string.Empty).ToString().Trim();
            if (string.IsNullOrEmpty(empId))
            {
                TempData["Message"] = "Invalid employee session.";
                return RedirectToAction("OpenAccount");
            }

            var msg = accountMgr.OpenSavings(customer.CustId.Trim(), initialDeposit, empId, "EMPLOYEE");
            TempData["Message"] = msg;
            return RedirectToAction("OpenAccount"); // FIXED: was "Dashboard"
        }

        // Open Fixed Deposit (employee) - FIXED: redirect back to OpenAccount
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult OpenFixedDeposit(string pan, decimal amount, DateTime startDate, DateTime endDate)
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "EMPLOYEE")
                return RedirectToAction("Index", "Login");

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

            if (amount <= 0)
            {
                TempData["Message"] = "Amount must be greater than zero.";
                return RedirectToAction("OpenAccount");
            }

            string empId = (Session["ReferenceID"] ?? string.Empty).ToString().Trim();
            if (string.IsNullOrEmpty(empId))
            {
                TempData["Message"] = "Invalid employee session.";
                return RedirectToAction("OpenAccount");
            }

            var msg = accountMgr.OpenFixedDeposit(customer.CustId.Trim(), amount, startDate, endDate, empId);
            TempData["Message"] = msg;
            return RedirectToAction("OpenAccount"); // FIXED: was "Dashboard"
        }

        // Open Loan (employee) - FIXED: redirect back to OpenAccount
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult OpenLoan(string pan, decimal loanAmount, int tenureMonths, decimal monthlyIncome)
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "EMPLOYEE")
                return RedirectToAction("Index", "Login");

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

            if (loanAmount <= 0 || tenureMonths <= 0 || monthlyIncome < 0)
            {
                TempData["Message"] = "Invalid loan parameters.";
                return RedirectToAction("OpenAccount");
            }

            string empId = (Session["ReferenceID"] ?? string.Empty).ToString().Trim();
            if (string.IsNullOrEmpty(empId))
            {
                TempData["Message"] = "Invalid employee session.";
                return RedirectToAction("OpenAccount");
            }

            var msg = accountMgr.OpenLoan(customer.CustId.Trim(), loanAmount, tenureMonths, monthlyIncome, empId);
            TempData["Message"] = msg;
            return RedirectToAction("OpenAccount"); // FIXED: was "Dashboard"
        }

        // List open accounts (savings/loans/FD) for possible closure
        [HttpGet]
        public ActionResult AccountClose()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "EMPLOYEE")
                return RedirectToAction("Index", "Login");

            var accounts = db.Accounts
                .Include(a => a.Customer)
                .Include(a => a.SavingsAccount)
                .Include(a => a.FixedDepositAccount)
                .Include(a => a.LoanAccount)
                .Where(a => a.Status == "OPEN")
                .OrderBy(a => a.AccountID)
                .ToList();

            // Build detailed view models
            var viewModels = new List<BankApp.UI.Models.AccountCloseViewModel>();
            
            foreach (var acc in accounts)
            {
                var vm = new BankApp.UI.Models.AccountCloseViewModel
                {
                    Account = acc,
                    Customer = acc.Customer
                };

                // Populate Savings Account details
                if (acc.SavingsAccount != null)
                {
                    vm.SavingsBalance = acc.SavingsAccount.Balance;
                }

                // Populate Fixed Deposit details
                if (acc.FixedDepositAccount != null)
                {
                    var fd = acc.FixedDepositAccount;
                    vm.FDAmount = fd.Amount;
                    vm.FDMaturityAmount = fd.MaturityAmount;
                    vm.FDROI = fd.FD_ROI;
                    vm.FDStartDate = fd.StartDate;
                    vm.FDEndDate = fd.EndDate;
                    
                    var remainingDays = (fd.EndDate - DateTime.Today).TotalDays;
                    vm.FDRemainingDays = remainingDays > 0 ? (int)Math.Ceiling(remainingDays) : 0;
                }

                // Populate Loan Account details
                if (acc.LoanAccount != null)
                {
                    var loan = acc.LoanAccount;
                    vm.LoanAmount = loan.LoanAmount;
                    vm.LoanEMI = loan.EMI;
                    vm.LoanROI = loan.LoanROI;
                    vm.LoanTenureMonths = loan.Tenure;
                    
                    // Calculate remaining EMIs and outstanding amount
                    var paidEmis = db.LoanTransactions
                        .Where(t => t.LoanAccountID == acc.AccountID)
                        .Count();
                    
                    vm.LoanRemainingEMIs = loan.Tenure - paidEmis;
                    vm.LoanOutstanding = (loan.EMI ?? 0) * (loan.Tenure - paidEmis);
                }

                viewModels.Add(vm);
            }

            return View(viewModels);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CloseAccount(string accountId)
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "EMPLOYEE")
                return RedirectToAction("Index", "Login");

            if (string.IsNullOrWhiteSpace(accountId))
            {
                TempData["Message"] = "Account id required.";
                return RedirectToAction("AccountClose");
            }

            var empId = (Session["ReferenceID"] ?? string.Empty).ToString();
            var msg = accountMgr.CloseAccount(accountId.Trim(), empId);
            TempData["Message"] = msg;
            return RedirectToAction("AccountClose");
        }

        // Transactions listing (optionally filter by SB account id)
        [HttpGet]
        public ActionResult Transactions(string sbAccountId = "")
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "EMPLOYEE")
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

        // Deposit / Withdraw
        [HttpGet]
        public ActionResult DepositWithdraw()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "EMPLOYEE")
                return RedirectToAction("Index", "Login");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DepositWithdraw(string sbAccountId, decimal amount, string actionType)
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "EMPLOYEE")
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

            string empId = (Session["ReferenceID"] ?? string.Empty).ToString();
            string msg;

            if (string.Equals(actionType, "Deposit", StringComparison.OrdinalIgnoreCase))
            {
                msg = accountMgr.DepositToSavings(sbAccountId.Trim(), amount, empId);
            }
            else if (string.Equals(actionType, "Withdraw", StringComparison.OrdinalIgnoreCase))
            {
                msg = accountMgr.WithdrawFromSavings(sbAccountId.Trim(), amount, empId);
            }
            else
            {
                msg = "Unknown action.";
            }

            TempData["Message"] = msg;
            TempData["LastAccountId"] = sbAccountId.Trim();
            return RedirectToAction("DepositWithdraw");
        }

        // GET: /Employee/AddCustomer - render the existing Customer add view for employees
        [HttpGet]
        public ActionResult AddCustomer()
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "EMPLOYEE")
                return RedirectToAction("Index", "Login");

            // reuse the shared Customer/Add view
            return View("~/Views/Customer/Add.cshtml");
        }

        // POST: /Employee/AddCustomer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddCustomer(Customer model)
        {
            if (Session["Role"] == null || Session["Role"].ToString() != "EMPLOYEE")
                return RedirectToAction("Index", "Login");

            if (!ModelState.IsValid)
            {
                // re-render the shared view with model so validation messages appear
                return View("~/Views/Customer/Add.cshtml", model);
            }

            var custMgr = new CustomerManager();
            var msg = custMgr.AddCustomer(model);
            
            // Always show message on Add page (whether success or error)
            TempData["Message"] = msg;
            
            // Check if the operation was successful
            if (msg.Contains("successfully"))
            {
                // Success - redirect back to AddCustomer page for next customer
                return RedirectToAction("AddCustomer");
            }
            else
            {
                // Operation failed (age validation, duplicate PAN, etc.)
                // Show error on the AddCustomer page, not Dashboard
                return View("~/Views/Customer/Add.cshtml", model);
            }
        }
    }
}