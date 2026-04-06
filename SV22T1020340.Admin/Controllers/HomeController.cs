using Microsoft.AspNetCore.Mvc;

namespace SV22T1020340.Admin.Controllers
{
    /// <summary>
    /// Trang chủ 
    /// </summary>
    public class HomeController : Controller
    {
        /// <summary>
        /// Trang chủ (Dashboard)
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            return View();
        }
        
    }
}