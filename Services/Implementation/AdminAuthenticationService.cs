using System;

namespace hiddenfile.Services.Implementation
{
    public class AdminAuthenticationService
    {
        public bool AuthenticateAdmin(string username, string password)
        {
            return App_Start.SecureAdminCredentials.VerifyAdminCredentials(username, password);
        }
    }
}
