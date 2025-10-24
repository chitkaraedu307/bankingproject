using System;
using System.Linq;
using BankApp.DAL;

namespace BankApp.BLL
{
    public class LoginManager
    {
        private readonly Repository<UserLogin> loginRepo = new Repository<UserLogin>();

        public UserLogin ValidateUser(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return null;

            username = username.Trim();
            password = password.Trim();

            var user = loginRepo.GetAll()
                .FirstOrDefault(u =>
                    !string.IsNullOrWhiteSpace(u.UserName) &&
                    u.UserName.Trim().Equals(username, StringComparison.OrdinalIgnoreCase) &&
                    (u.PasswordHash ?? string.Empty).Trim() == password);

            if (user == null) return null;

            var role = (user.Role ?? string.Empty).ToUpperInvariant();
            var referenceTrim = (user.ReferenceID ?? string.Empty).Trim();

                switch (role)
            {
                case "MANAGER":
                {
                    var mgrRepo = new Repository<Manager>();
                    return mgrRepo.GetAll().Any(m =>
                        !string.IsNullOrWhiteSpace(m.ManagerID) &&
                        m.ManagerID.Trim().Equals(referenceTrim, StringComparison.OrdinalIgnoreCase))
                        ? user : null;
                }
                case "EMPLOYEE":
                {
                    var empRepo = new Repository<Employee>();
                    return empRepo.GetAll().Any(e =>
                        !string.IsNullOrWhiteSpace(e.EmpId) &&
                        e.EmpId.Trim().Equals(referenceTrim, StringComparison.OrdinalIgnoreCase))
                        ? user : null;
                }
                case "CUSTOMER":
                {
                    var custRepo = new Repository<Customer>();
                    return custRepo.GetAll().Any(c =>
                        !string.IsNullOrWhiteSpace(c.CustId) &&
                        c.CustId.Trim().Equals(referenceTrim, StringComparison.OrdinalIgnoreCase))
                        ? user : null;
                }
                default:
                    return null;
            }
        }
    }
}
