using BankApp.DAL;
using System;

namespace BankApp.UI.Models
{
    public class AccountCloseViewModel
    {
        public Account Account { get; set; }
        public Customer Customer { get; set; }
        
        // Savings Account Details
        public decimal? SavingsBalance { get; set; }
        
        // Fixed Deposit Details
        public decimal? FDAmount { get; set; }
        public decimal? FDMaturityAmount { get; set; }
        public decimal? FDROI { get; set; }
        public DateTime? FDStartDate { get; set; }
        public DateTime? FDEndDate { get; set; }
        public int? FDRemainingDays { get; set; }
        
        // Loan Account Details
        public decimal? LoanAmount { get; set; }
        public decimal? LoanEMI { get; set; }
        public decimal? LoanROI { get; set; }
        public int? LoanTenureMonths { get; set; }
        public int? LoanRemainingEMIs { get; set; }
        public decimal? LoanOutstanding { get; set; }
        
        public string AccountTypeDisplay
        {
            get
            {
                if (Account == null) return "-";
                var type = Account.AccountType ?? "";
                if (type.Contains("SAV")) return "Savings Account";
                if (type.Contains("FIXED")) return "Fixed Deposit";
                if (type.Contains("LOAN")) return "Loan Account";
                return type;
            }
        }
    }
}
