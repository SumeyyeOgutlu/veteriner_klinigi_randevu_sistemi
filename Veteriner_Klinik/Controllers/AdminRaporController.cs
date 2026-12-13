using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminRaporController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
