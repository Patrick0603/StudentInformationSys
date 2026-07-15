using Microsoft.AspNetCore.Mvc;
using StudentInformationSys.Models;
using System.Diagnostics;

namespace StudentInformationSys.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("SuperAdmin")) return RedirectToAction("Index", "SuperAdmin");
                if (User.IsInRole("Admin") || User.IsInRole("GlobalAdmin")) return RedirectToAction("Index", "Admin");
                if (User.IsInRole("Faculty"))    return RedirectToAction("Index", "Faculty");
                if (User.IsInRole("Student"))    return RedirectToAction("Index", "Student");
            }
            return RedirectToAction("Login", "Account");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
