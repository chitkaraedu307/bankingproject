using BankApp.BLL;
using BankApp.DAL;
using System;
using System.Linq;
using System.Web.Mvc;

namespace BankApp.UI.Controllers
{
    public class LoginController : Controller
    {
        private readonly LoginManager loginManager = new LoginManager();

        // GET: /Login or /Login/Index
        public ActionResult Index()
        {
            // If user is already logged in, redirect to appropriate dashboard
            if (Session["Role"] != null)
            {
                string role = Session["Role"].ToString();

                if (role == "MANAGER")
                    return RedirectToAction("Dashboard", "Manager");
                else if (role == "EMPLOYEE")
                    return RedirectToAction("Dashboard", "Employee");
                else if (role == "CUSTOMER")
                    return RedirectToAction("Dashboard", "Customer");
            }

            return View();
        }

        // POST: /Login/Index
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Message = "Username and password are required.";
                return View();
            }

            var user = loginManager.ValidateUser(username.Trim(), password);

            if (user != null)
            {
                // Set session variables
                Session["UserName"] = user.UserName;
                Session["Role"] = user.Role;
                Session["ReferenceID"] = user.ReferenceID;

                // Redirect based on role
                string role = (user.Role ?? "").ToUpper();

                if (role == "MANAGER")
                    return RedirectToAction("Dashboard", "Manager");
                else if (role == "EMPLOYEE")
                    return RedirectToAction("Dashboard", "Employee");
                else if (role == "CUSTOMER")
                    return RedirectToAction("Dashboard", "Customer");
                else
                {
                    ViewBag.Message = "Invalid role assigned to user.";
                    return View();
                }
            }
            else
            {
                ViewBag.Message = "Invalid username or password.";
                return View();
            }
        }

        // GET: /Login/Logout
        public ActionResult Logout()
        {
            // Clear session
            Session.Clear();
            Session.Abandon();

            // Redirect to login page
            return RedirectToAction("Index");
        }

        // GET: /Login/ForgotPassword (or ResetPassword)
        [HttpGet]
        public ActionResult ForgotPassword()
        {
            return View();
        }

        // POST: /Login/ForgotPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ForgotPassword(string username, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                ViewBag.Message = "Username is required.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(newPassword) || string.IsNullOrWhiteSpace(confirmPassword))
            {
                ViewBag.Message = "Please enter and confirm the new password.";
                return View();
            }

            if (newPassword.Length < 6)
            {
                ViewBag.Message = "Password must be at least 6 characters long.";
                return View();
            }

            if (!newPassword.Equals(confirmPassword))
            {
                ViewBag.Message = "Passwords do not match.";
                return View();
            }

            try
            {
                var userRepo = new Repository<UserLogin>();
                var user = userRepo.GetAll()
                    .FirstOrDefault(u => !string.IsNullOrWhiteSpace(u.UserName) &&
                                         u.UserName.Trim().Equals(username.Trim(), StringComparison.OrdinalIgnoreCase));

                if (user == null)
                {
                    ViewBag.Message = "User not found.";
                    return View();
                }

                // Update password (stored in PasswordHash field)
                user.PasswordHash = newPassword.Trim();

                // Save changes
                userRepo.Update(user);
                userRepo.Save();

                TempData["Message"] = "✅ Password reset successfully! Please login with your new password.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ViewBag.Message = $"Failed to reset password: {ex.Message}";
                return View();
            }
        }

        // Alias for backward compatibility (if navbar links to ResetPassword)
        [HttpGet]
        public ActionResult ResetPassword()
        {
            return ForgotPassword();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ResetPassword(string username, string newPassword, string confirmPassword)
        {
            return ForgotPassword(username, newPassword, confirmPassword);
        }
    }
}