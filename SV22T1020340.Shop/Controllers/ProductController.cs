using Microsoft.AspNetCore.Mvc;
using SV22T1020340.BusinessLayers;
using SV22T1020340.Models.Catalog;
using SV22T1020340.Models.Common;

namespace SV22T1020340.Shop.Controllers
{
    public class ProductController : Controller
    {
        private const int PAGE_SIZE = 12;

        public async Task<IActionResult> Index(int categoryID = 0, int supplierID = 0,
            decimal minPrice = 0, decimal maxPrice = 0, string searchValue = "",
            int page = 1, int pageSize = 0)
        {
            if (pageSize == 0) pageSize = PAGE_SIZE;

            var input = new ProductSearchInput
            {
                Page        = page,
                PageSize    = pageSize,
                SearchValue = searchValue,
                CategoryID  = categoryID,
                SupplierID  = supplierID,
                MinPrice    = minPrice,
                MaxPrice    = maxPrice
            };

            var categories = await CatalogDataService.ListCategoriesAsync(
                new PaginationSearchInput { Page = 1, PageSize = 100, SearchValue = "" });
            ViewBag.Categories = categories.DataItems;

            return View(input);
        }

        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            if (input.PageSize == 0) input.PageSize = PAGE_SIZE;
            var result = await CatalogDataService.ListProductsAsync(input);
            return View(result);
        }

        public async Task<IActionResult> Detail(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction("Index");

            var photos     = await CatalogDataService.ListPhotosAsync(id);
            var attributes = await CatalogDataService.ListAttributesAsync(id);
            var related    = await CatalogDataService.ListProductsAsync(new ProductSearchInput
            {
                Page        = 1,
                PageSize    = 8,
                SearchValue = "",
                CategoryID  = product.CategoryID ?? 0
            });

            ViewBag.Photos     = photos;
            ViewBag.Attributes = attributes;
            ViewBag.Related    = related.DataItems.Where(p => p.ProductID != id).Take(6).ToList();

            return View(product);
        }
    }
}