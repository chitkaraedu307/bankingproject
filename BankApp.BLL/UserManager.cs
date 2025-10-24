


using BankApp.DAL;
using System;
using System.Linq;

namespace BankApp.BLL
{
    public class UserManager
    {
        private readonly Repository<UserLogin> userRepo = new Repository<UserLogin>();

        // Create a UserLogin if one does not already exist for the given userId/userName.
        // Returns true if created (or already exists for same username), false on error with message.
        public bool CreateUserLogin(string userId, string role, string password, out string message)
        {
            message = null;
            if (string.IsNullOrWhiteSpace(userId))
            {
                message = "User id is required.";
                return false;
            }

            var idTrim = userId.Trim();
            var uname = idTrim;

            // normalize inputs
            role = (role ?? string.Empty).Trim().ToUpperInvariant();
            password = (password ?? string.Empty).Trim();

            // check existing by UserID or UserName (case-insensitive)
            var exists = userRepo.GetAll().Any(u =>
                (!string.IsNullOrWhiteSpace(u.UserID) && u.UserID.Trim().Equals(idTrim, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(u.UserName) && u.UserName.Trim().Equals(uname, StringComparison.OrdinalIgnoreCase)));

            if (exists)
            {
                message = "Login already exists for this id.";
                return true; // treat as success (already present)
            }

            var user = new UserLogin
            {
                UserID = idTrim,
                UserName = uname,
                PasswordHash = password, // keep current plain-text behavior; switch to hashed in future
                Role = role,
                ReferenceID = idTrim
            };

            try
            {
                userRepo.Insert(user);
                userRepo.Save();
                message = "User login created.";
                return true;
            }
            catch (Exception ex)
            {
                message = "Failed to create user login: " + ex.Message;
                return false;
            }
        }
    }
}