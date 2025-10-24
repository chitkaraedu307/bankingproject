using BankApp.DAL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BankApp.BLL
{
    public class AccountManager
    {
        private readonly Repository<Account> accountRepo = new Repository<Account>();
        private readonly Repository<SavingsAccount> savingsRepo = new Repository<SavingsAccount>();
        private readonly Repository<FixedDepositAccount> fdRepo = new Repository<FixedDepositAccount>();
        private readonly Repository<LoanAccount> loanRepo = new Repository<LoanAccount>();
        private readonly Repository<Customer> custRepo = new Repository<Customer>();

        // canonical transaction type constants (must match DB CHECK constraint)
        private const string TxDeposit = "DEPOSIT";
        private const string TxWithdraw = "WITHDRAW";

        // Open Savings - FIXED: robust ID generation
        public string OpenSavings(string custId, decimal initialDeposit, string openedBy, string openedByRole)
        {
            // validations
            var customer = custRepo.GetById(custId);
            if (customer == null) return "Customer not found.";

            // No customer should have more than 1 savings account
            if (savingsRepo.GetAll().Any(s => (s.CustomerID ?? string.Empty).Trim().Equals(custId.Trim(), StringComparison.OrdinalIgnoreCase)))
                return "Customer already has a savings account.";

            if (initialDeposit < 1000m) return "Initial deposit must be at least ₹1,000.";

            // FIXED: generate a unique AccountID robustly (avoid collisions)
            string accountId;
            try
            {
                // Find max numeric suffix among existing SB accounts
                var allAccountIds = accountRepo.GetAll()
                    .Select(a => a.AccountID ?? string.Empty)
                    .Where(id => id.StartsWith("SB", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                int max = 0;
                foreach (var id in allAccountIds)
                {
                    if (id.Length <= 2) continue;
                    var numPart = id.Substring(2);
                    if (int.TryParse(numPart, out int val) && val > max) max = val;
                }

                int next = max + 1;
                accountId = BankRules.GenerateAccountId("SB", next);

                // If a collision still occurs (race condition or manual DB rows), increment until free
                while (accountRepo.GetById(accountId) != null || savingsRepo.GetById(accountId) != null)
                {
                    next++;
                    accountId = BankRules.GenerateAccountId("SB", next);
                    // defensive cap to avoid infinite loop
                    if (next > max + 10000) break;
                }
            }
            catch (Exception ex)
            {
                return "Failed to generate account id: " + ex.Message;
            }

            // create Account (base)
            var acc = new Account
            {
                AccountID = accountId,
                AccountType = "SAVING",
                CustomerID = custId,
                OpenedBy = openedBy,
                OpenedByRole = openedByRole,
                OpenDate = DateTime.Today,
                Status = "OPEN"
            };
            accountRepo.Insert(acc);

            // create SavingsAccount
            var sb = new SavingsAccount
            {
                SBAccountID = accountId,
                CustomerID = custId,
                Balance = initialDeposit
            };
            savingsRepo.Insert(sb);

            // commit with defensive error handling
            try
            {
                accountRepo.Save();
                savingsRepo.Save();
            }
            catch (Exception ex)
            {
                // attempt to rollback by removing the Account entry if it was inserted
                try
                {
                    var existingAcc = accountRepo.GetById(accountId);
                    if (existingAcc != null)
                    {
                        accountRepo.Delete(accountId);
                        accountRepo.Save();
                    }
                }
                catch { /* ignore rollback errors */ }

                // return friendly message (avoid exposing raw SQL in UI)
                return "Failed to open savings account. " + ex.Message;
            }

            return $"Savings account {accountId} opened successfully with balance ₹{initialDeposit}.";
        }

        // Open Fixed Deposit - FIXED: robust ID generation + Savings account validation
        public string OpenFixedDeposit(string custId, decimal amount, DateTime startDate, DateTime endDate, string openedBy)
        {
            if (amount < 10000m) return "FD minimum deposit is ₹10,000.";
            
            // Validate minimum tenure of 7 days
            var tenure = (endDate - startDate).TotalDays;
            if (tenure < 7) return "FD minimum tenure is 7 days.";
            
            var customer = custRepo.GetById(custId);
            if (customer == null) return "Customer not found.";

            // VALIDATION: Check if customer has a savings account
            var hasSavingsAccount = savingsRepo.GetAll()
                .Any(s => (s.CustomerID ?? string.Empty).Trim().Equals(custId.Trim(), StringComparison.OrdinalIgnoreCase));
            
            if (!hasSavingsAccount)
            {
                return "❌ Customer must have a Savings Account before opening a Fixed Deposit. Please open a Savings Account first.";
            }

            int years = (int)Math.Ceiling((endDate - startDate).TotalDays / 365.0);
            bool isSenior = BankRules.CalculateAge(customer.DOB) >= 60;

            decimal roi = BankRules.GetFdRoi(years, isSenior);
            decimal maturity = BankRules.CalculateFdMaturity(amount, roi, years, 1);

            // FIXED: generate a unique FD AccountID robustly (avoid collisions)
            string accountId;
            try
            {
                // Find max numeric suffix among existing FD accounts
                var allAccountIds = accountRepo.GetAll()
                    .Select(a => a.AccountID ?? string.Empty)
                    .Where(id => id.StartsWith("FD", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                int max = 0;
                foreach (var id in allAccountIds)
                {
                    if (id.Length <= 2) continue;
                    var numPart = id.Substring(2);
                    if (int.TryParse(numPart, out int val) && val > max) max = val;
                }

                int next = max + 1;
                accountId = BankRules.GenerateAccountId("FD", next);

                // If a collision still occurs (race condition or manual DB rows), increment until free
                while (accountRepo.GetById(accountId) != null || fdRepo.GetById(accountId) != null)
                {
                    next++;
                    accountId = BankRules.GenerateAccountId("FD", next);
                    // defensive cap to avoid infinite loop
                    if (next > max + 10000) break;
                }
            }
            catch (Exception ex)
            {
                return "Failed to generate FD account id: " + ex.Message;
            }

            var acc = new Account
            {
                AccountID = accountId,
                AccountType = "FIXED-DEPOSIT",
                CustomerID = custId,
                OpenedBy = openedBy,
                OpenedByRole = "EMPLOYEE",
                OpenDate = startDate,
                Status = "OPEN"
            };
            accountRepo.Insert(acc);

            var fd = new FixedDepositAccount
            {
                FDAccountID = accountId,
                CustomerID = custId,
                StartDate = startDate,
                EndDate = endDate,
                FD_ROI = roi,
                Amount = amount,
                MaturityAmount = maturity
            };
            fdRepo.Insert(fd);

            // Commit with defensive error handling
            try
            {
                accountRepo.Save();
                fdRepo.Save();
            }
            catch (Exception ex)
            {
                // attempt to rollback by removing the Account entry if it was inserted
                try
                {
                    var existingAcc = accountRepo.GetById(accountId);
                    if (existingAcc != null)
                    {
                        accountRepo.Delete(accountId);
                        accountRepo.Save();
                    }
                }
                catch { /* ignore rollback errors */ }

                return "Failed to open FD. " + ex.Message;
            }

            return $"FD {accountId} opened. ROI: {roi}% Maturity Amount: ₹{Math.Round(maturity, 2)}";
        }

        // Open Loan - FIXED: robust ID generation + Savings account validation
        public string OpenLoan(string custId, decimal loanAmount, int tenureMonths, decimal monthlyIncome, string openedBy)
        {
            if (loanAmount < 10000m) return "Minimum loan amount is ₹10,000.";
            var customer = custRepo.GetById(custId);
            if (customer == null) return "Customer not found.";

            // VALIDATION: Check if customer has a savings account
            var hasSavingsAccount = savingsRepo.GetAll()
                .Any(s => (s.CustomerID ?? string.Empty).Trim().Equals(custId.Trim(), StringComparison.OrdinalIgnoreCase));
            
            if (!hasSavingsAccount)
            {
                return "❌ Customer must have a Savings Account before applying for a Loan. Please open a Savings Account first.";
            }

            bool isSenior = BankRules.CalculateAge(customer.DOB) >= 60;
            if (isSenior && loanAmount > 100000m) return "Senior citizens cannot be sanctioned loans greater than ₹1,00,000.";

            decimal roi = BankRules.GetLoanRoi(loanAmount, isSenior);
            decimal emi = BankRules.CalculateEmi(loanAmount, roi, tenureMonths);

            if (emi > monthlyIncome * 0.6m) return $"EMI ₹{Math.Round(emi, 2)} exceeds 60% of monthly income.";

            // FIXED: generate a unique Loan AccountID robustly (avoid collisions)
            string accountId;
            try
            {
                // Find max numeric suffix among existing LN accounts
                var allAccountIds = accountRepo.GetAll()
                    .Select(a => a.AccountID ?? string.Empty)
                    .Where(id => id.StartsWith("LN", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                int max = 0;
                foreach (var id in allAccountIds)
                {
                    if (id.Length <= 2) continue;
                    var numPart = id.Substring(2);
                    if (int.TryParse(numPart, out int val) && val > max) max = val;
                }

                int next = max + 1;
                accountId = BankRules.GenerateAccountId("LN", next);

                // If a collision still occurs (race condition or manual DB rows), increment until free
                while (accountRepo.GetById(accountId) != null || loanRepo.GetById(accountId) != null)
                {
                    next++;
                    accountId = BankRules.GenerateAccountId("LN", next);
                    // defensive cap to avoid infinite loop
                    if (next > max + 10000) break;
                }
            }
            catch (Exception ex)
            {
                return "Failed to generate loan account id: " + ex.Message;
            }

            var acc = new Account
            {
                AccountID = accountId,
                AccountType = "LOAN",
                CustomerID = custId,
                OpenedBy = openedBy,
                OpenedByRole = "EMPLOYEE",
                OpenDate = DateTime.Today,
                Status = "OPEN"
            };
            accountRepo.Insert(acc);

            var loan = new LoanAccount
            {
                LoanAccountID = accountId,
                CustomerID = custId,
                LoanAmount = loanAmount,
                StartDate = DateTime.Today,
                Tenure = tenureMonths,
                LoanROI = roi,
                EMI = emi
            };
            loanRepo.Insert(loan);

            // Commit with defensive error handling
            try
            {
                accountRepo.Save();
                loanRepo.Save();
            }
            catch (Exception ex)
            {
                // attempt to rollback by removing the Account entry if it was inserted
                try
                {
                    var existingAcc = accountRepo.GetById(accountId);
                    if (existingAcc != null)
                    {
                        accountRepo.Delete(accountId);
                        accountRepo.Save();
                    }
                }
                catch { /* ignore rollback errors */ }

                return "Failed to open loan account. " + ex.Message;
            }

            return $"Loan {accountId} created. EMI: ₹{Math.Round(emi, 2)} at ROI {roi}%";
        }

        // Deposit to savings - FIXED: use DB-allowed transaction type
        public string DepositToSavings(string sbAccountId, decimal amount, string performedBy)
        {
            if (string.IsNullOrWhiteSpace(sbAccountId)) return "Account id is required.";
            if (amount <= 0) return "Amount must be greater than zero.";
            if (amount < 100m) return "Minimum deposit amount is ₹100.";

            var sb = savingsRepo.GetById(sbAccountId);
            if (sb == null) return "Savings account not found.";

            sb.Balance = (sb.Balance ?? 0m) + amount;

            savingsRepo.Update(sb);
            savingsRepo.Save();

            var txRepo = new Repository<SavingsTransaction>();
            var tx = new SavingsTransaction
            {
                SBAccountID = sbAccountId,
                TransactionDate = DateTime.Today,
                TransactionType = TxDeposit,
                Amount = amount
            };
            txRepo.Insert(tx);
            txRepo.Save();

            return $"Deposited ₹{Math.Round(amount,2)} to {sbAccountId}. New balance: ₹{Math.Round(sb.Balance ?? 0m, 2)}";
        }

        // Withdraw from savings - FIXED: use DB-allowed transaction type
        public string WithdrawFromSavings(string sbAccountId, decimal amount, string performedBy)
        {
            if (string.IsNullOrWhiteSpace(sbAccountId)) return "Account id is required.";
            if (amount <= 0) return "Amount must be greater than zero.";
            if (amount < 100m) return "Minimum withdrawal amount is ₹100.";

            var sb = savingsRepo.GetById(sbAccountId);
            if (sb == null) return "Savings account not found.";

            decimal balance = sb.Balance ?? 0m;
            if (amount > balance) return $"Insufficient balance. Current balance: ₹{Math.Round(balance, 2)}";
            
            decimal newBalance = balance - amount;
            if (newBalance < 1000m) return $"Withdrawal not allowed. Balance cannot fall below ₹1,000. Current balance: ₹{Math.Round(balance, 2)}";

            sb.Balance = newBalance;
            savingsRepo.Update(sb);
            savingsRepo.Save();

            var txRepo = new Repository<SavingsTransaction>();
            var tx = new SavingsTransaction
            {
                SBAccountID = sbAccountId,
                TransactionDate = DateTime.Today,
                TransactionType = TxWithdraw,
                Amount = amount
            };
            txRepo.Insert(tx);
            txRepo.Save();

            return $"Withdrew ₹{Math.Round(amount,2)} from {sbAccountId}. New balance: ₹{Math.Round(sb.Balance ?? 0m, 2)}";
        }

        // Close account - FIXED: handle DB CHECK constraints properly
        public string CloseAccount(string accountId, string closedBy)
        {
            if (string.IsNullOrWhiteSpace(accountId)) return "Account id required.";

            var acc = accountRepo.GetById(accountId);
            if (acc == null) return "Account not found.";

            if (acc.Status != null && acc.Status.ToUpper() == "CLOSED")
                return "Account already closed.";

            // If it's a savings account, handle balance
            if (acc.AccountType != null && acc.AccountType.ToUpper().Contains("SAV"))
            {
                var sb = savingsRepo.GetById(accountId);
                if (sb != null)
                {
                    decimal bal = sb.Balance ?? 0m;
                    if (bal > 0m)
                    {
                        // DB enforces Amount >= 100 — only insert payout transaction when bal >= 100
                        if (bal >= 100m)
                        {
                            var txRepo = new Repository<SavingsTransaction>();
                            var tx = new SavingsTransaction
                            {
                                SBAccountID = accountId,
                                TransactionDate = DateTime.Today,
                                TransactionType = TxWithdraw,
                                Amount = bal
                            };
                            txRepo.Insert(tx);
                            txRepo.Save();
                        }
                    }

                    // FIXED: set to null instead of 0 to avoid CHECK constraint violation
                    sb.Balance = null;
                    savingsRepo.Update(sb);
                    savingsRepo.Save();
                }
            }

            // Mark account closed
            acc.Status = "CLOSED";
            acc.ClosedDate = DateTime.Today;
            accountRepo.Update(acc);
            accountRepo.Save();

            return $"Account {accountId} closed successfully.";
        }
    }
}