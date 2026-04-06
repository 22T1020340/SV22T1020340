using Microsoft.AspNetCore.Mvc;
using SV22T1020340.BusinessLayers;
using SV22T1020340.Models.Catalog;
using SV22T1020340.Models.Common;

namespace SV22T1020340.Shop.Controllers
{
    public class HomeController : Controller
    {
        public async Task<IActionResult> Index()
        {
            ViewBag.ActiveMenu = "home";

            // Lấy danh sách loại hàng
            var categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput
            {
                Page = 1, PageSize = 100, SearchValue = ""
            });
            ViewBag.Categories = categories.DataItems;

            // Lấy sản phẩm mới nhất (trang chủ)
            var newProducts = await CatalogDataService.ListProductsAsync(new ProductSearchInput
            {
                Page = 1, PageSize = 8, SearchValue = "", CategoryID = 0
            });
            ViewBag.NewProducts = newProducts.DataItems;

            return View();
        }
    }
}