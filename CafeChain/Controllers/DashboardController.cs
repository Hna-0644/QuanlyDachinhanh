using Microsoft.AspNetCore.Mvc;

namespace CafeChain.Controllers
{
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}