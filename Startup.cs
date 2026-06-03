using Microsoft.Owin;
using Owin;

[assembly: OwinStartup(typeof(hiddenfile.Startup))]

namespace hiddenfile
{
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            // Custom Auth is handled via FormsAuthentication in Web.config and AuthController
        }
    }
}
