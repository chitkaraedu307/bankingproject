using System;

namespace BankApp.BLL
{
    public static class BankRules
    {
        // Generate account ids: prefixes e.g. SB00001, FD00001, LN00001
        public static string GenerateAccountId(string prefix, int nextNumber)
        {
            return $"{prefix}{nextNumber:D5}"; // e.g. SB00001
        }

        public static int CalculateAge(DateTime dob)
        {
            var today = DateTime.Today;
            int age = today.Year - dob.Year;
            if (dob > today.AddYears(-age)) age--;
            return age;
        }

        // FD ROI - Updated per new requirements
        // Minimum Deposit: Rs. 10,000
        // Interest Rates:
        //   - 6% for up to 1 year (0-365 days)
        //   - 7% for 1 to 2 years (366-730 days)
        //   - 8% for more than 2 years (731+ days)
        // Senior citizens (60+) get additional 0.5% interest
        public static decimal GetFdRoi(int tenureYears, bool isSenior)
        {
            decimal roi;
            if (tenureYears <= 1) 
                roi = 6m;      // Up to 1 year: 6%
            else if (tenureYears <= 2) 
                roi = 7m;      // 1 to 2 years: 7%
            else 
                roi = 8m;      // More than 2 years: 8%
            
            // Senior citizens get 0.5% additional interest
            if (isSenior) 
                roi += 0.5m;
            
            return roi;
        }

        // Overload: Calculate FD ROI based on tenure in days (more precise)
        public static decimal GetFdRoiByDays(int tenureDays, bool isSenior)
        {
            decimal roi;
            if (tenureDays <= 365) 
                roi = 6m;      // Up to 1 year (0-365 days): 6%
            else if (tenureDays <= 730) 
                roi = 7m;      // 1 to 2 years (366-730 days): 7%
            else 
                roi = 8m;      // More than 2 years (731+ days): 8%
            
            // Senior citizens get 0.5% additional interest
            if (isSenior) 
                roi += 0.5m;
            
            return roi;
        }

        // Loan ROI
        public static decimal GetLoanRoi(decimal loanAmount, bool isSenior)
        {
            if (isSenior)
                return 9.5m; // as per rules for seniors, and limit check elsewhere
            if (loanAmount <= 500000m) return 10m;
            if (loanAmount <= 1000000m) return 9.5m;
            return 9m;
        }

        // EMI formula: EMI = [P * r * (1+r)^n] / [(1+r)^n - 1]
        // r = monthly interest rate (decimal), n = number of months
        public static decimal CalculateEmi(decimal principal, decimal annualRoiPercent, int tenureMonths)
        {
            if (tenureMonths <= 0) return 0;
            decimal monthlyR = annualRoiPercent / 100m / 12m;
            double r = (double)monthlyR;
            double P = (double)principal;
            double n = (double)tenureMonths;
            double emi = (P * r * Math.Pow(1 + r, n)) / (Math.Pow(1 + r, n) - 1);
            return (decimal)emi;
        }

        // FD maturity compound interest (Annually compounding for simplicity)
        public static decimal CalculateFdMaturity(decimal principal, decimal annualRoiPercent, int tenureYears, int compoundingPerYear = 1)
        {
            double P = (double)principal;
            double r = (double)annualRoiPercent / 100.0;
            double n = tenureYears * compoundingPerYear;
            double amount = P * Math.Pow(1 + r / compoundingPerYear, n);
            return (decimal)amount;
        }
    }
}
