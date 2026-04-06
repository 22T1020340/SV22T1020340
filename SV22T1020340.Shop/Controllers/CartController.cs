using Microsoft.AspNetCore.Mvc;
using SV22T1020340.BusinessLayers;
using SV22T1020340.Models.Catalog;
using SV22T1020340.Models.Sales;

namespace SV22T1020340.Shop.Controllers
{
    public class CartController : Controller
    {
        private int GetCustomerID()
        {
            var userData = User.GetUserData();
            return userData != null ? int.Parse(userData.UserId!) : 0;
        }

        /// <summary>
        /// Hiển thị giỏ hàng (tự động cập nhật giá nếu admin đã sửa)
        /// </summary>
        public async Task<IActionResult> Index()
        {
            int customerID = GetCustomerID();
            if (customerID == 0)
                return RedirectToAction("Login", "Account",
                    new { returnUrl = Url.Action("Index", "Cart") });

            var cart = await SalesDataService.GetCartAsync(customerID);
            if (cart == null)
            {
                ViewBag.Details = new List<OrderDetailViewInfo>();
                ViewBag.Total   = 0m;
                ViewBag.CartID  = 0;
                return View();
            }

            var details = await SalesDataService.ListDetailsAsync(cart.OrderID);

            // Cập nhật giá nếu admin đã sửa
            foreach (var item in details)
            {
                var product = await CatalogDataService.GetProductAsync(item.ProductID);
                if (product != null && product.Price != item.SalePrice)
                {
                    await SalesDataService.UpdateDetailAsync(new OrderDetail
                    {
                        OrderID   = cart.OrderID,
                        ProductID = item.ProductID,
                        Quantity  = item.Quantity,
                        SalePrice = product.Price
                    });
                    item.SalePrice = product.Price;
                }
            }

            ViewBag.Details = details;
            ViewBag.Total   = details.Sum(d => d.Quantity * d.SalePrice);
            ViewBag.CartID  = cart.OrderID;
            return View(cart);
        }

        /// <summary>
        /// Thêm sản phẩm vào giỏ hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> AddItem([FromBody] AddCartItemRequest req)
        {
            int customerID = GetCustomerID();
            if (customerID == 0)
                return Json(new { code = 0, message = "Vui lòng đăng nhập để thêm vào giỏ hàng." });

            if (req.ProductID <= 0 || req.Quantity <= 0)
                return Json(new { code = 0, message = "Thông tin không hợp lệ." });

            try
            {
                int cartID = await SalesDataService.GetOrCreateCartAsync(customerID);

                var existing = await SalesDataService.GetDetailAsync(cartID, req.ProductID);
                if (existing != null)
                {
                    await SalesDataService.UpdateDetailAsync(new OrderDetail
                    {
                        OrderID   = cartID,
                        ProductID = req.ProductID,
                        Quantity  = existing.Quantity + req.Quantity,
                        SalePrice = req.SalePrice
                    });
                }
                else
                {
                    await SalesDataService.AddDetailAsync(new OrderDetail
                    {
                        OrderID   = cartID,
                        ProductID = req.ProductID,
                        Quantity  = req.Quantity,
                        SalePrice = req.SalePrice
                    });
                }

                var details = await SalesDataService.ListDetailsAsync(cartID);
                return Json(new
                {
                    code      = 1,
                    cartCount = details.Count,
                    totalQty  = details.Sum(d => d.Quantity),
                    message   = ""
                });
            }
            catch (Exception ex)
            {
                return Json(new { code = 0, message = ex.Message });
            }
        }

        /// <summary>
        /// Cập nhật số lượng sản phẩm trong giỏ
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> UpdateItem(int productID, int quantity)
        {
            int customerID = GetCustomerID();
            if (customerID == 0)
                return Json(new { code = 0, message = "Chưa đăng nhập." });

            try
            {
                var cart = await SalesDataService.GetCartAsync(customerID);
                if (cart == null)
                    return Json(new { code = 0, message = "Giỏ hàng không tồn tại." });

                if (quantity <= 0)
                {
                    await SalesDataService.DeleteDetailAsync(cart.OrderID, productID);
                }
                else
                {
                    var item = await SalesDataService.GetDetailAsync(cart.OrderID, productID);
                    if (item == null)
                        return Json(new { code = 0, message = "Sản phẩm không có trong giỏ." });

                    await SalesDataService.UpdateDetailAsync(new OrderDetail
                    {
                        OrderID   = cart.OrderID,
                        ProductID = productID,
                        Quantity  = quantity,
                        SalePrice = item.SalePrice
                    });
                }

                var details = await SalesDataService.ListDetailsAsync(cart.OrderID);
                return Json(new
                {
                    code      = 1,
                    cartCount = details.Count,
                    totalQty  = details.Sum(d => d.Quantity),
                    total     = details.Sum(d => d.Quantity * d.SalePrice).ToString("N0") + " đ"
                });
            }
            catch (Exception ex)
            {
                return Json(new { code = 0, message = ex.Message });
            }
        }

        /// <summary>
        /// Xoá toàn bộ giỏ hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ClearCart()
        {
            int customerID = GetCustomerID();
            if (customerID == 0)
                return Json(new { code = 0, message = "Chưa đăng nhập." });

            try
            {
                var cart = await SalesDataService.GetCartAsync(customerID);
                if (cart == null)
                    return Json(new { code = 0, message = "Giỏ hàng không tồn tại." });

                var details = await SalesDataService.ListDetailsAsync(cart.OrderID);
                foreach (var item in details)
                    await SalesDataService.DeleteDetailAsync(cart.OrderID, item.ProductID);

                return Json(new { code = 1 });
            }
            catch (Exception ex)
            {
                return Json(new { code = 0, message = ex.Message });
            }
        }

        /// <summary>
        /// Xoá một sản phẩm khỏi giỏ hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> RemoveItem(int productID)
        {
            int customerID = GetCustomerID();
            if (customerID == 0)
                return Json(new { code = 0, message = "Chưa đăng nhập." });

            try
            {
                var cart = await SalesDataService.GetCartAsync(customerID);
                if (cart == null)
                    return Json(new { code = 0, message = "Giỏ hàng không tồn tại." });

                await SalesDataService.DeleteDetailAsync(cart.OrderID, productID);

                var details = await SalesDataService.ListDetailsAsync(cart.OrderID);
                return Json(new
                {
                    code      = 1,
                    cartCount = details.Count,
                    totalQty  = details.Sum(d => d.Quantity),
                    total     = details.Sum(d => d.Quantity * d.SalePrice).ToString("N0") + " đ"
                });
            }
            catch (Exception ex)
            {
                return Json(new { code = 0, message = ex.Message });
            }
        }
    }

    public class AddCartItemRequest
    {
        public int     ProductID { get; set; }
        public int     Quantity  { get; set; }
        public decimal SalePrice { get; set; }
    }
}