using Microsoft.AspNetCore.Mvc;

namespace ArmWrestlingSereda.Controllers
{
    public class ArmWrestlingController : Controller
    {
        public IActionResult Index()
        {
            ViewData["Message"] = "База данных спортсменов по армрестлингу";
            return View();
        }
        public IActionResult Welcome(string name, int numTimes = 1)
        {
            ViewData["Message"] = "Привет, " + name;
            ViewData["NumTimes"] = numTimes;

            return View();
        }
    }
}
