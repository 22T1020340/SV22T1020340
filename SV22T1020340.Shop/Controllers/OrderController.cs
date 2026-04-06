using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020340.BusinessLayers;
using SV22T1020340.Models.Common;
using SV22T1020340.Models.Sales;

namespace SV22T1020340.Shop.Controllers
{
    [Authorize(AuthenticationSchemes = "ShopCookie")]
    public class OrderController : Controller
    {
        private int GetCustomerID()
        {
            var userData = User.GetUserData();
            if (userData == null || string.IsNullOrEmpty(userData.UserId))
                return 0;
            return int.Parse(userData.UserId);
        }

        /// <summary>
        /// Lịch sử đơn hàng
        /// </summary>
        public async Task<IActionResult> History()
        {
            int customerID = GetCustomerID();
            var result = await SalesDataService.ListOrdersAsync(new OrderSearchInput
            {
                Page        = 1,
                PageSize    = 0,
                SearchValue = "",
                Status      = 0
            });
            var orders = result.DataItems
                .Where(o => o.CustomerID == customerID && o.Status != OrderStatusEnum.Cart)
                .ToList();
            return View(orders);
        }

        /// <summary>
        /// Chi tiết đơn hàng
        /// </summary>
        public async Task<IActionResult> Detail(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null || order.CustomerID != GetCustomerID())
                return RedirectToAction("History");
            ViewBag.Details = await SalesDataService.ListDetailsAsync(id);
            return View("Detail", order);
        }

        /// <summary>
        /// Trang đặt hàng
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Checkout(int id)
        {
            var cart = await SalesDataService.GetCartAsync(GetCustomerID());
            if (cart == null || cart.OrderID != id)
                return RedirectToAction("Index", "Cart");
            var details = await SalesDataService.ListDetailsAsync(id);
            if (!details.Any())
                return RedirectToAction("Index", "Cart");
            ViewBag.Details   = details;
            ViewBag.Total     = details.Sum(d => d.Quantity * d.SalePrice);
            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
            return View("Checkout", cart);
        }

        /// <summary>
        /// Xác nhận đặt hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> PlaceOrder(int cartID, string deliveryProvince, string deliveryAddress)
        {
            ModelState.Clear();
            if (string.IsNullOrWhiteSpace(deliveryProvince))
                ModelState.AddModelError("", "Vui lòng chọn Tỉnh/Thành.");
            if (string.IsNullOrWhiteSpace(deliveryAddress))
                ModelState.AddModelError("", "Vui lòng nhập địa chỉ giao hàng.");
            if (!ModelState.IsValid)
            {
                var cart    = await SalesDataService.GetCartAsync(GetCustomerID());
                var details = await SalesDataService.ListDetailsAsync(cartID);
                ViewBag.Details   = details;
                ViewBag.Total     = details.Sum(d => d.Quantity * d.SalePrice);
                ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
                return View("Checkout", cart);
            }
            bool result = await SalesDataService.PlaceOrderAsync(cartID, deliveryProvince, deliveryAddress);
            if (!result)
                return RedirectToAction("Index", "Cart");
            TempData["OrderSuccess"] = cartID;
            return RedirectToAction("Detail", "Order", new { id = cartID });
        }
    }
}