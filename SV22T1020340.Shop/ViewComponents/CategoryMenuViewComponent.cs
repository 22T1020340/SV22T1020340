using Microsoft.AspNetCore.Mvc;
using SV22T1020340.BusinessLayers;
using SV22T1020340.Models.Common;

namespace SV22T1020340.Shop.ViewComponents
{
    public class CategoryMenuViewComponent : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync()
        {
            var result = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput
            {
                Page = 1, PageSize = 99, SearchValue = ""
            });
            return View(result.DataItems);
        }
    }
}