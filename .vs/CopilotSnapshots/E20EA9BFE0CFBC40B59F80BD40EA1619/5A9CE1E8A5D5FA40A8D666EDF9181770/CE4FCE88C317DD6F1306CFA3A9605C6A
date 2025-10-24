using BankApp.DAL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace BankApp.BLL
{
    public class CustomerManager
    {
        private readonly Repository<Customer> repo = new Repository<Customer>();

        public IEnumerable<Customer> GetAllCustomers()
        {
            return repo.GetAll().OrderByDescending(c => c.CustId);
        }

        public Customer GetCustomerById(string id)
        {
            return repo.GetById(id);
        }

        public string AddCustomer(Customer cust)
        {
            // Normalize and validate PAN
            var normalizedPan = (cust?.Pan ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(normalizedPan))
                return "PAN is required.";

            // Check existing customers
            if (repo.GetAll().Any(c => !string.IsNullOrWhiteSpace(c.Pan) &&
                                       string.Equals(c.Pan.Trim(), normalizedPan, StringComparison.OrdinalIgnoreCase)))
                return "Customer with this PAN already exists.";

            // Validate minimum age of 18 years
            int age = BankRules.CalculateAge(cust.DOB);
            if (age < 18)
                return "Customer must be at least 18 years old.";

            // Cross-entity check: employees
            var empRepo = new Repository<Employee>();
            if (empRepo.GetAll().Any(e => !string.IsNullOrWhiteSpace(e.Pan) &&
                                         string.Equals(e.Pan.Trim(), normalizedPan, StringComparison.OrdinalIgnoreCase)))
                return "An employee with this PAN already exists. Employees cannot be customers.";

            // Cross-entity check: managers
            var mgrRepo = new Repository<Manager>();
            if (mgrRepo.GetAll().Any(m => !string.IsNullOrWhiteSpace(m.PAN) &&
                                         string.Equals(m.PAN.Trim(), normalizedPan, StringComparison.OrdinalIgnoreCase)))
                return "A manager with this PAN already exists. Managers cannot be customers.";

            if (string.IsNullOrWhiteSpace(cust.Password))
            {
                cust.Password = "Pass@123";
            }

            cust.Pan = normalizedPan;
            cust.CustId = GenerateCustomerId();
            repo.Insert(cust);
            repo.Save();

            // Create corresponding UserLogin record (set Role and ReferenceID)
            try
            {
                var userRepo = new Repository<UserLogin>();
                bool exists = userRepo.GetAll().Any(u => !string.IsNullOrWhiteSpace(u.UserID) &&
                                                         u.UserID.Trim().Equals(cust.CustId, StringComparison.OrdinalIgnoreCase));
                if (!exists)
                {
                    var user = new UserLogin
                    {
                        UserID = cust.CustId,
                        UserName = cust.CustId,   // set username to CustId
                        PasswordHash = cust.Password,    // replace with a hash in production
                        Role = "CUSTOMER",
                        ReferenceID = cust.CustId
                    };
                    userRepo.Insert(user);
                    userRepo.Save();
                }
            }
            catch
            {
                // log in real app; do not break primary operation
            }

            return "Customer created successfully.";
        }

        public string UpdateCustomer(Customer cust)
        {
            repo.Update(cust);
            repo.Save();
            return "Customer updated successfully.";
        }

        // FIXED: Option A - comprehensive delete that cleans up ALL related records
        public string DeleteCustomer(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return "Invalid customer id.";

            var cleanedId = id.Replace("\u00A0", " ").Trim();

            try
            {
                // Step 1: Check for OPEN accounts - these MUST be closed first
                var accountRepo = new Repository<Account>();
                var openAccounts = accountRepo.GetAll()
                    .Where(a => (a.CustomerID ?? string.Empty).Trim().Equals(cleanedId, StringComparison.OrdinalIgnoreCase)
                                && (a.Status ?? string.Empty).Trim().Equals("OPEN", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (openAccounts.Any())
                {
                    var groups = openAccounts
                        .GroupBy(a => (a.AccountType ?? "UNKNOWN").Trim())
                        .Select(g => $"{g.Count()} {g.Key} (IDs: {string.Join(", ", g.Select(x => x.AccountID))})");

                    var summary = string.Join("; ", groups);
                    return $"Cannot delete customer {cleanedId}. There are {openAccounts.Count} OPEN account(s): {summary}. You must CLOSE all open accounts first.";
                }

                // Step 2: Get all CLOSED accounts for this customer
                var allAccounts = accountRepo.GetAll()
                    .Where(a => (a.CustomerID ?? string.Empty).Trim().Equals(cleanedId, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                // Step 3: Delete related records in correct order (child -> parent)
                
                // 3a. Delete SavingsTransactions first
                var txRepo = new Repository<SavingsTransaction>();
                foreach (var acc in allAccounts.Where(a => (a.AccountType ?? "").ToUpper().Contains("SAV")))
                {
                    var transactions = txRepo.GetAll()
                        .Where(t => (t.SBAccountID ?? "").Trim().Equals((acc.AccountID ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                        .ToList();
                
                    foreach (var tx in transactions)
                    {
                        txRepo.Delete(tx.TransactionId);
                    }
                }
                if (txRepo.GetAll().Any()) // only save if we actually deleted something
                    txRepo.Save();

                // 3b. Delete SavingsAccounts
                var savingsRepo = new Repository<SavingsAccount>();
                var savingsAccounts = savingsRepo.GetAll()
                    .Where(s => (s.CustomerID ?? string.Empty).Trim().Equals(cleanedId, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                
                foreach (var sa in savingsAccounts)
                {
                    savingsRepo.Delete(sa.SBAccountID);
                }
                if (savingsAccounts.Any())
                    savingsRepo.Save();

                // 3c. Delete FDTransactions
                var fdTxRepo = new Repository<FDTransaction>();
                foreach (var acc in allAccounts.Where(a => (a.AccountType ?? "").ToUpper().Contains("FIXED")))
                {
                    var fdTransactions = fdTxRepo.GetAll()
                        .Where(t => (t.FDAccountID ?? "").Trim().Equals((acc.AccountID ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                        .ToList();
                
                    foreach (var fdtx in fdTransactions)
                    {
                        fdTxRepo.Delete(fdtx.TransactionID);
                    }
                }
                if (fdTxRepo.GetAll().Any())
                    fdTxRepo.Save();

                // 3d. Delete FixedDepositAccounts
                var fdRepo = new Repository<FixedDepositAccount>();
                var fdAccounts = fdRepo.GetAll()
                    .Where(f => (f.CustomerID ?? string.Empty).Trim().Equals(cleanedId, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                
                foreach (var fd in fdAccounts)
                {
                    fdRepo.Delete(fd.FDAccountID);
                }
                if (fdAccounts.Any())
                    fdRepo.Save();

                // 3e. Delete LoanTransactions
                var loanTxRepo = new Repository<LoanTransaction>();
                foreach (var acc in allAccounts.Where(a => (a.AccountType ?? "").ToUpper().Contains("LOAN")))
                {
                    var loanTransactions = loanTxRepo.GetAll()
                        .Where(t => (t.LoanAccountID ?? "").Trim().Equals((acc.AccountID ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                        .ToList();
                
                    foreach (var ltx in loanTransactions)
                    {
                        loanTxRepo.Delete(ltx.TransactionNo);
                    }
                }
                if (loanTxRepo.GetAll().Any())
                    loanTxRepo.Save();

                // 3f. Delete LoanAccounts
                var loanRepo = new Repository<LoanAccount>();
                var loanAccounts = loanRepo.GetAll()
                    .Where(l => (l.CustomerID ?? string.Empty).Trim().Equals(cleanedId, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                
                foreach (var loan in loanAccounts)
                {
                    loanRepo.Delete(loan.LoanAccountID);
                }
                if (loanAccounts.Any())
                    loanRepo.Save();

                // Step 4: Delete parent Account records
                foreach (var acc in allAccounts)
                {
                    accountRepo.Delete(acc.AccountID);
                }
                if (allAccounts.Any())
                    accountRepo.Save();

                // Step 5: Delete UserLogin
                try
                {
                    var userRepo = new Repository<UserLogin>();
                    var user = userRepo.GetAll().FirstOrDefault(u => (u.ReferenceID ?? string.Empty).Trim().Equals(cleanedId, StringComparison.OrdinalIgnoreCase));
                    if (user != null)
                    {
                        userRepo.Delete(user.UserID);
                        userRepo.Save();
                    }
                }
                catch (Exception userEx)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to delete UserLogin: {userEx.Message}");
                }

                // Step 6: Finally delete the Customer record
                repo.Delete(cleanedId);
                repo.Save();

                var recordCount = allAccounts.Count + savingsAccounts.Count + fdAccounts.Count + loanAccounts.Count;
                return $"Customer deleted successfully. Removed customer and {recordCount} associated account record(s).";
            }
            catch (Exception ex)
            {
                var innerMsg = ex.InnerException != null ? " Inner: " + ex.InnerException.Message : "";
                return $"Failed to delete customer. {ex.Message}{innerMsg}";
            }
        }

        public IEnumerable<Customer> Search(string keyword)
        {
            return repo.GetAll()
                .Where(c => (c.CustName ?? string.Empty).Contains(keyword) || (c.Pan ?? string.Empty).Contains(keyword))
                .OrderBy(c => c.CustName);
        }

        private string GenerateCustomerId()
        {
            // New format: MLA + 4 digits (e.g. MLA0001)
            // Strategy: parse numeric portions from existing CustId values and pick max + 1.
            // Handles existing IDs with or without MLA prefix, trims NBSPs.
            var allIds = repo.GetAll().Select(c => (c.CustId ?? string.Empty).Replace("\u00A0", " ").Trim());

            int max = 0;
            var rxMla = new Regex(@"MLA\s*(\d+)", RegexOptions.IgnoreCase);
            var rxAnyDigits = new Regex(@"\d+");

            foreach (var raw in allIds)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;

                // Prefer MLA-prefixed numbers
                var m = rxMla.Match(raw);
                if (m.Success && int.TryParse(m.Groups[1].Value, out int valMla))
                {
                    if (valMla > max) max = valMla;
                    continue;
                }

                // Fallback: any digits in the id (take the last matched group)
                var matches = rxAnyDigits.Matches(raw);
                if (matches.Count > 0)
                {
                    var last = matches[matches.Count - 1].Value;
                    if (int.TryParse(last, out int valAny) && valAny > max)
                        max = valAny;
                }
            }

            int next = max + 1;
            if (next > 9999) // expand digits if needed
            {
                return "MLA" + next.ToString();
            }
            return "MLA" + next.ToString("0000");
        }
    }
}