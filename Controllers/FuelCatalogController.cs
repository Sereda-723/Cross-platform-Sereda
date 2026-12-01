using Microsoft.AspNetCore.Mvc;

namespace FuelQualitySereda.Controllers
{
    public class FuelCatalogController : Controller
    {
        public IActionResult Index()
        {
            ViewData["Message"] = "Справочник марок топлива на АЗС";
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
