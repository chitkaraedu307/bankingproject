using BankApp.DAL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BankApp.BLL
{
    public class EmployeeManager
    {
        private readonly Repository<Employee> repo = new Repository<Employee>();

        public string AddEmployee(string empId, string name, string password, string deptId, string pan)
        {
            // Normalize and validate PAN
            var normalizedPan = (pan ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(normalizedPan))
                return "PAN is required.";

            // --- Validate required fields ---
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(deptId))
                return "Name and Department are required.";

            // --- Duplicate PAN check among employees ---
            if (repo.GetAll().Any(emp => !string.IsNullOrWhiteSpace(emp.Pan) &&
                                        string.Equals(emp.Pan.Trim(), normalizedPan, StringComparison.OrdinalIgnoreCase)))
                return "Employee with this PAN already exists.";

            // --- Duplicate PAN check among customers (cross-entity) ---
            var custRepo = new Repository<Customer>();
            if (custRepo.GetAll().Any(c => !string.IsNullOrWhiteSpace(c.Pan) &&
                                          string.Equals(c.Pan.Trim(), normalizedPan, StringComparison.OrdinalIgnoreCase)))
                return "A customer with this PAN already exists.";

            // --- Auto-generate unique EmpId if not provided ---
            string newEmpId = string.IsNullOrWhiteSpace(empId) ? GenerateEmployeeId() : empId.Trim();

            // --- Default Password if missing ---
            if (string.IsNullOrWhiteSpace(password))
                password = "Emp@123";

            var newEmp = new Employee
            {
                EmpId = newEmpId,
                EmployeeName = name.Trim(),
                Password = password.Trim(),
                DeptId = deptId.Trim(),
                Pan = normalizedPan
            };

            repo.Insert(newEmp);
            repo.Save();

            var userMgr = new UserManager();
            string userMsg;
            var created = userMgr.CreateUserLogin(newEmp.EmpId, "EMPLOYEE", newEmp.Password, out userMsg);

            return $"Employee {newEmp.EmployeeName} added successfully. ID: {newEmp.EmpId}";
        }
        


        // 🔹 Helper function to generate unique 5-digit Employee ID
        private string GenerateEmployeeId()
        {
            var allEmployees = repo.GetAll().ToList();
            if (!allEmployees.Any())
                return "26001"; // First employee

            int maxId = allEmployees
                .Select(e => int.TryParse(e.EmpId, out int idNum) ? idNum : 26000)
                .Max();

            return (maxId + 1).ToString();
        }


        // Updated: will auto-pick a reassign target if none supplied (when possible)
        public string RemoveEmployee(string empId, string reassignToEmpId = null)
        {
            if (string.IsNullOrWhiteSpace(empId))
                return "Invalid employee id.";

            var cleanedId = empId.Trim();

            // Find accounts opened by this employee
            try
            {
                var accountRepo = new Repository<Account>();
                var accounts = accountRepo.GetAll()
                    .Where(a => (a.OpenedBy ?? string.Empty).Trim().Equals(cleanedId, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (accounts.Any())
                {
                    string reassignClean = (reassignToEmpId ?? string.Empty).Trim();

                    // If no reassign target provided, try to pick another employee automatically
                    if (string.IsNullOrWhiteSpace(reassignClean))
                    {
                        var empRepoForPick = new Repository<Employee>();
                        var other = empRepoForPick.GetAll()
                                    .FirstOrDefault(e => !((e.EmpId ?? string.Empty).Trim().Equals(cleanedId, StringComparison.OrdinalIgnoreCase)));
                        if (other != null)
                        {
                            reassignClean = (other.EmpId ?? string.Empty).Trim();
                        }
                        else
                        {
                            return $"Cannot remove employee {cleanedId}. There are {accounts.Count} account(s) opened by this employee and no other employee exists to reassign them.";
                        }
                    }

                    // Verify reassign target exists
                    var empRepo = new Repository<Employee>();
                    var targetExists = empRepo.GetAll().Any(e => (e.EmpId ?? string.Empty).Trim().Equals(reassignClean, StringComparison.OrdinalIgnoreCase));
                    if (!targetExists)
                    {
                        return $"Reassign target '{reassignClean}' does not exist.";
                    }

                    // Reassign accounts
                    foreach (var a in accounts)
                    {
                        a.OpenedBy = reassignClean;
                        accountRepo.Update(a);
                    }
                    accountRepo.Save();

                    // proceed with deletion after reassignment
                    // remove user login if present, delete employee below
                    // return a message that includes reassign info after deletion
                    try
                    {
                        var userRepo = new Repository<UserLogin>();
                        var user = userRepo.GetAll().FirstOrDefault(u => (u.UserID ?? string.Empty).Trim().Equals(cleanedId, StringComparison.OrdinalIgnoreCase));
                        if (user != null)
                        {
                            userRepo.Delete(user.UserID);
                            userRepo.Save();
                        }
                    }
                    catch
                    {
                        // continue with deletion
                    }

                    repo.Delete(cleanedId);
                    repo.Save();

                    return $"Employee removed. {accounts.Count} account(s) reassigned to {reassignClean}.";
                }
            }
            catch (Exception)
            {
                return "Failed to verify or reassign employee accounts. Try again or contact an administrator.";
            }

            // No dependent accounts — safe to delete
            try
            {
                var userRepo = new Repository<UserLogin>();
                var user = userRepo.GetAll().FirstOrDefault(u => (u.UserID ?? string.Empty).Trim().Equals(cleanedId, StringComparison.OrdinalIgnoreCase));
                if (user != null)
                {
                    userRepo.Delete(user.UserID);
                    userRepo.Save();
                }
            }
            catch
            {
                // log if required; continue with employee deletion
            }

            repo.Delete(cleanedId);
            repo.Save();
            return "Employee removed.";
        }

        public IEnumerable<Employee> GetAll() => repo.GetAll();

        public List<Employee> GetAllEmployees()
        {
            return repo.GetAll().OrderBy(e => e.EmployeeName).ToList();
        }
    }
}