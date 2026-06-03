using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Threading.Tasks;
using hiddenfile.Services.Implementation;

namespace hiddenfile.Controllers
{
    public class HomeController : Controller
    {
        public async Task<ActionResult> Index()
        {
            ViewBag.Title = "Home Page";

            // Trigger notification email in the background without awaiting to prevent slow page loads
            var visitorIp = Request.UserHostAddress;
            var userAgent = Request.UserAgent;
            var time = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss UTC");
            
            System.Web.Hosting.HostingEnvironment.QueueBackgroundWorkItem(async ct => 
            {
                try 
                {
                    var emailService = new EmailService();
                    await emailService.SendSiteVisitAlertAsync($"IP: {visitorIp}<br/>User Agent: {userAgent}<br/>Time: {time}");
                }
                catch { /* Ignore errors to avoid crashing */ }
            });

            return View();
        }

        public ActionResult Privacy()
        {
            ViewBag.Title = "Privacy Policy";
            return View();
        }

        public ActionResult Terms()
        {
            ViewBag.Title = "Terms of Service";
            return View();
        }

        // GET: /Home/Contact
        public ActionResult Contact()
        {
            ViewBag.Title = "Contact Us";
            return View();
        }

        // POST: /Home/Contact
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Contact(string name, string email, string subject, string message)
        {
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(message))
            {
                ViewBag.ErrorMessage = "Please fill in all required fields.";
                return View();
            }

            // Trigger SMTP dispatch in background to prevent browser thread blocking
            System.Web.Hosting.HostingEnvironment.QueueBackgroundWorkItem(async ct => 
            {
                try 
                {
                    var emailService = new EmailService();
                    string body = $"<h3>New Contact Message Received</h3>" +
                                  $"<p><b>Name:</b> {name}</p>" +
                                  $"<p><b>Email:</b> {email}</p>" +
                                  $"<p><b>Subject:</b> {subject ?? "No Subject"}</p>" +
                                  $"<p><b>Message:</b></p>" +
                                  $"<p>{message.Replace("\n", "<br/>")}</p>";
                    await emailService.SendSiteVisitAlertAsync(body);
                }
                catch { /* Ignore background email failures */ }
            });

            ViewBag.SuccessMessage = "Your message has been sent successfully! We will get back to you shortly.";
            return View();
        }
    }
}
