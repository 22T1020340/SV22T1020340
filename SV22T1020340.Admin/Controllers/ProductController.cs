using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020340.BusinessLayers;
using SV22T1020340.Models.Common;
using SV22T1020340.Models.Catalog;
using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace SV22T1020340.Admin.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.Administrator},{WebUserRoles.DataManager}")]
    public class ProductController : Controller
    {
        private const int PAGESIZE = 20;
        private const string PRODUCT_SEARCH = "SearchProduct";

        private async Task LoadSelectListsAsync()
        {
            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(
                new PaginationSearchInput() { Page = 1, PageSize = 10, SearchValue = "" });
            ViewBag.Suppliers = await PartnerDataService.ListSuppliersAsync(
                new PaginationSearchInput() { Page = 1, PageSize = 99, SearchValue = "" });
        }

        #region Product (Mặt hàng)

       public async Task<IActionResult> Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1, PageSize = PAGESIZE, SearchValue = "",
                    CategoryID = 0, SupplierID = 0, MinPrice = 0, MaxPrice = 0
                };
            }
            await LoadSelectListsAsync(); 
            return View(input);
        }

        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung Mặt hàng";
            await LoadSelectListsAsync();
            var model = new Product() { ProductID = 0, IsSelling = true, Photo = "nophoto.jpg" };
            return View("Edit", model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin Mặt hàng";
            await LoadSelectListsAsync();

            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(data.ProductName))
                    ModelState.AddModelError(nameof(data.ProductName), "Vui lòng nhập tên mặt hàng");
                if (data.CategoryID == 0)
                    ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");
                if (data.SupplierID == 0)
                    ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");
                if (data.Price <= 0)
                    ModelState.AddModelError(nameof(data.Price), "Giá bán phải lớn hơn 0");

                if (!ModelState.IsValid)
                {
                    ViewBag.Title = data.ProductID == 0 ? "Bổ sung Mặt hàng" : "Cập nhật thông tin Mặt hàng";
                    await LoadSelectListsAsync();
                    return View("Edit", data);
                }

                if (uploadPhoto != null)
                {
                    string fileName = $"{DateTime.Now.Ticks}_{uploadPhoto.FileName}";
                    string folder = Path.Combine(ApplicationContext.WWWRootPath, "images", "products");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                    string filePath = Path.Combine(folder, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await uploadPhoto.CopyToAsync(stream);
                    data.Photo = fileName;
                }

                if (data.ProductID == 0)
                    await CatalogDataService.AddProductAsync(data);
                else
                    await CatalogDataService.UpdateProductAsync(data);

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                await LoadSelectListsAsync();
                return View("Edit", data);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                bool isUsed = await CatalogDataService.IsUsedProductAsync(id);
                if (isUsed)
                {
                    TempData["ErrorMessage"] = "Không thể xóa mặt hàng này vì đã có dữ liệu liên quan!";
                    return RedirectToAction("Delete", new { id });
                }
                await CatalogDataService.DeleteProductAsync(id);
                return RedirectToAction("Index");
            }

            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.AllowDelete = !(await CatalogDataService.IsUsedProductAsync(id));
            return View(model);
        }

        #endregion

        #region Product Attributes (Thuộc tính)

        [HttpGet]
        public async Task<IActionResult> CreateAttribute(int id)
        {
            ViewBag.Title = "Bổ sung Thuộc tính Mặt hàng";
            // Tự động gợi ý thứ tự tiếp theo
            var existing  = await CatalogDataService.ListAttributesAsync(id);
            int nextOrder = existing.Any() ? existing.Max(a => a.DisplayOrder) + 1 : 1;
            var model = new ProductAttribute() { ProductID = id, DisplayOrder = nextOrder };
            return View("EditAttribute", model);
        }

        [HttpGet]
        public async Task<IActionResult> EditAttribute(int id, long attributeId)
        {
            ViewBag.Title = "Cập nhật Thuộc tính Mặt hàng";
            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            if (model == null) return RedirectToAction("Edit", new { id });
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            if (string.IsNullOrWhiteSpace(data.AttributeName))
                ModelState.AddModelError(nameof(data.AttributeName), "Vui lòng nhập tên thuộc tính");

            // Validate thứ tự không trùng trong cùng sản phẩm
            var existing   = await CatalogDataService.ListAttributesAsync(data.ProductID);
            bool orderUsed = existing.Any(a =>
                a.DisplayOrder == data.DisplayOrder &&
                a.AttributeID  != data.AttributeID);
            if (orderUsed)
                ModelState.AddModelError(nameof(data.DisplayOrder),
                    $"Thứ tự {data.DisplayOrder} đã được sử dụng. Vui lòng chọn thứ tự khác.");

            if (!ModelState.IsValid) return View("EditAttribute", data);

            if (data.AttributeID == 0)
                await CatalogDataService.AddAttributeAsync(data);
            else
                await CatalogDataService.UpdateAttributeAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        public async Task<IActionResult> DeleteAttribute(int id, long attributeId)
        {
            await CatalogDataService.DeleteAttributeAsync(attributeId);
            return RedirectToAction("Edit", new { id });
        }

        #endregion

        #region Product Photos (Ảnh phụ)

        [HttpGet]
        public async Task<IActionResult> CreatePhoto(int id)
        {
            ViewBag.Title = "Bổ sung Ảnh Mặt hàng";
            // Tự động gợi ý thứ tự tiếp theo
            var existing  = await CatalogDataService.ListPhotosAsync(id);
            int nextOrder = existing.Any() ? existing.Max(p => p.DisplayOrder) + 1 : 1;
            var model = new ProductPhoto() { ProductID = id, DisplayOrder = nextOrder, IsHidden = false };
            return View("EditPhoto", model);
        }

        [HttpGet]
        public async Task<IActionResult> EditPhoto(int id, long photoId)
        {
            ViewBag.Title = "Cập nhật Ảnh Mặt hàng";
            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null) return RedirectToAction("Edit", new { id });
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            if (uploadPhoto != null)
            {
                string fileName = $"{DateTime.Now.Ticks}_{uploadPhoto.FileName}";
                string filePath = Path.Combine(ApplicationContext.WWWRootPath, "images", "products", fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                    await uploadPhoto.CopyToAsync(stream);
                data.Photo = fileName;
            }

            if (string.IsNullOrEmpty(data.Photo))
                ModelState.AddModelError(nameof(data.Photo), "Vui lòng chọn file ảnh");

            // ← THÊM: validate Description không được rỗng
            if (string.IsNullOrWhiteSpace(data.Description))
                ModelState.AddModelError(nameof(data.Description), "Vui lòng nhập mô tả ảnh");

            if (data.DisplayOrder <= 0)
                ModelState.AddModelError(nameof(data.DisplayOrder), "Thứ tự phải lớn hơn 0");

            // Validate thứ tự không trùng trong cùng sản phẩm
            var existing   = await CatalogDataService.ListPhotosAsync(data.ProductID);
            bool orderUsed = existing.Any(p =>
                p.DisplayOrder == data.DisplayOrder &&
                p.PhotoID      != data.PhotoID);
            if (orderUsed)
                ModelState.AddModelError(nameof(data.DisplayOrder),
                    $"Thứ tự {data.DisplayOrder} đã được sử dụng. Vui lòng chọn thứ tự khác.");

            if (!ModelState.IsValid) return View("EditPhoto", data);

            if (data.PhotoID == 0)
                await CatalogDataService.AddPhotoAsync(data);
            else
                await CatalogDataService.UpdatePhotoAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        public async Task<IActionResult> DeletePhoto(int id, long photoId)
        {
            await CatalogDataService.DeletePhotoAsync(photoId);
            return RedirectToAction("Edit", new { id });
        }

        #endregion
    }
}