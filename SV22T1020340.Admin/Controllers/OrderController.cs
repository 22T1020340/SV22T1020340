using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020340.BusinessLayers;
using SV22T1020340.Models.Catalog;
using SV22T1020340.Models.Common;
using SV22T1020340.Models.Partner;
using SV22T1020340.Models.Sales;

namespace SV22T1020340.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến quản lý đơn hàng.
    /// </summary>
    [Authorize(Roles = $"{WebUserRoles.Sales},{WebUserRoles.Administrator}")]
    public class OrderController : Controller
    {
        public const string SEARCH_ORDER = "SearchOrder";
        private const string SEARCH_PRODUCT = "SearchProductToSale";

        #region Tìm kiếm đơn hàng

        [HttpGet]
        public async Task<IActionResult> GetCustomers(string term = "")
        {
            var input = new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 50,
                SearchValue = term ?? ""
            };
            var result = await PartnerDataService.ListCustomersAsync(input);
            var data = result.DataItems.Select(c => new
            {
                id = c.CustomerID,
                text = $"{c.CustomerName} - {c.Phone} ({c.Address})"
            });
            return Json(new { results = data });
        }

        /// <summary>
        /// Giao diện nhập đầu vào tìm kiếm đơn hàng
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>(SEARCH_ORDER);
            if (input == null)
                input = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    Status = 0,
                    DateFrom = null,
                    DateTo = null
                };
            return View(input);
        }

        /// <summary>
        /// Tìm kiếm và hiển thị danh sách đơn hàng dưới dạng phân trang
        /// </summary>
        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            if (input.DateFrom.HasValue)
                input.DateFrom = DateTime.SpecifyKind(input.DateFrom.Value, DateTimeKind.Unspecified);
            if (input.DateTo.HasValue)
                input.DateTo = DateTime.SpecifyKind(input.DateTo.Value, DateTimeKind.Unspecified);

            var result = await SalesDataService.ListOrdersAsync(input);

            // Lọc bỏ giỏ hàng (Cart = 0) khỏi danh sách Admin
            result.DataItems = result.DataItems
                .Where(o => o.Status != (int)OrderStatusEnum.Cart)
                .ToList();

            ApplicationContext.SetSessionData(SEARCH_ORDER, input);
            return View(result);
        }

        #endregion

        #region Lập đơn hàng mới

        /// <summary>
        /// Giao diện tích hợp các chức năng để tạo đơn hàng
        /// </summary>
        [HttpGet]
        public IActionResult Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(SEARCH_PRODUCT);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 3,
                    CategoryID = 0,
                    MaxPrice = 0,
                    MinPrice = 0,
                    SearchValue = ""
                };
            }
            return View(input);
        }

        /// <summary>
        /// Tìm mặt hàng cần bán
        /// </summary>
        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(SEARCH_PRODUCT, input);
            return View(result);
        }

        /// <summary>
        /// Hiển thị giỏ hàng
        /// </summary>
        public IActionResult ShowCart()
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            return View(cart);
        }

        /// <summary>
        /// Thêm một mặt hàng vào giỏ hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productID, int quantity, decimal salePrice)
        {
            var product = await CatalogDataService.GetProductAsync(productID);
            if (product == null)
                return Json(new ApiResult(0, "Mặt hàng không tồn tại"));

            var item = new OrderDetailViewInfo()
            {
                ProductID = productID,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? "nophoto.png",
                Quantity = quantity,
                SalePrice = salePrice
            };
            ShoppingCartHelper.AddItemToCart(item);
            return Json(new ApiResult(1, ""));
        }

        /// <summary>
        /// Partial view form cập nhật chi tiết giỏ hàng
        /// </summary>
        [HttpGet]
        public IActionResult EditCartItem(int productId = 0)
        {
            var item = ShoppingCartHelper.GetCartItem(productId);
            return PartialView(item);
        }

        /// <summary>
        /// Cập nhật mặt hàng trong giỏ
        /// </summary>
        public IActionResult UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            ShoppingCartHelper.UpdateCartItem(productID, quantity, salePrice);
            return Json(new ApiResult(1, ""));
        }

        /// <summary>
        /// Xóa 1 mặt hàng khỏi giỏ hàng
        /// </summary>
        [AcceptVerbs("GET", "POST")]
        public IActionResult DeleteCartItem(int productId = 0)
        {
            if (Request.Method == "POST")
            {
                ShoppingCartHelper.RemoveItemFromCart(productId);
                return Json(new ApiResult(1, ""));
            }

            ViewBag.ProductID = productId;
            return PartialView();
        }

        /// <summary>
        /// Xóa toàn bộ giỏ hàng
        /// </summary>
        [AcceptVerbs("GET", "POST")]
        public IActionResult ClearCart()
        {
            if (Request.Method == "POST")
            {
                ShoppingCartHelper.ClearCart();
                return Json(new ApiResult(1, ""));
            }
            return PartialView();
        }

        /// <summary>
        /// Tạo đơn hàng mới từ giỏ hàng hiện tại.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            if (cart.Count == 0)
                return Json(new ApiResult(0, "Giỏ hàng đang trống, không tạo được đơn hàng"));

            var userData = User.GetUserData();
            int employeeID = 0;
            if (userData != null && int.TryParse(userData.UserId, out int parsedId))
                employeeID = parsedId;

            int orderID = await SalesDataService.AddOrderAsync(customerID, province, address);

            foreach (var item in cart)
            {
                await SalesDataService.AddDetailAsync(new OrderDetail()
                {
                    OrderID = orderID,
                    ProductID = item.ProductID,
                    Quantity = item.Quantity,
                    SalePrice = item.SalePrice
                });
            }

            ShoppingCartHelper.ClearCart();
            return Json(new ApiResult(orderID, ""));
        }

        #endregion

        #region Customer API

        [HttpGet]
        public async Task<IActionResult> GetTopCustomers()
        {
            var result = await PartnerDataService.ListCustomersAsync(new PaginationSearchInput
            {
                Page = 1,
                PageSize = 50,
                SearchValue = ""
            });
            var data = result.DataItems.Select(c => new
            {
                c.CustomerID,
                c.CustomerName,
                c.ContactName,
                c.Phone,
                c.Email,
                c.Province,
                c.Address
            });
            return Json(data);
        }

        [HttpGet]
        public async Task<IActionResult> SearchCustomers(string q = "")
        {
            var result = await PartnerDataService.ListCustomersAsync(new PaginationSearchInput
            {
                Page = 1,
                PageSize = 99,
                SearchValue = q
            });
            var data = result.DataItems.Select(c => new
            {
                c.CustomerID,
                c.CustomerName,
                c.ContactName,
                c.Phone,
                c.Email,
                c.Province,
                c.Address,
                c.IsLocked
            });
            return Json(data);
        }

        [HttpGet]
        public async Task<IActionResult> GetCustomer(int id)
        {
            var customer = await PartnerDataService.GetCustomerAsync(id);
            if (customer == null)
                return Json(null);
            return Json(new
            {
                customer.CustomerID,
                customer.CustomerName,
                customer.ContactName,
                customer.Phone,
                customer.Email,
                customer.Province,
                customer.Address,
                customer.IsLocked
            });
        }

        [HttpPost]
        public async Task<IActionResult> CreateCustomerFromModal(
            string customerName, string contactName, string phone,
            string email, string province, string address)
        {
            if (string.IsNullOrWhiteSpace(customerName))
                return Json(new { code = 0, message = "Tên khách hàng không được để trống." });
            if (string.IsNullOrWhiteSpace(email))
                return Json(new { code = 0, message = "Email không được để trống." });
            if (string.IsNullOrWhiteSpace(province))
                return Json(new { code = 0, message = "Vui lòng chọn Tỉnh/Thành." });

            bool emailExists = await PartnerDataService.ValidateCustomerEmailAsync(email);
            if (emailExists)
                return Json(new { code = 0, message = "Email này đã được sử dụng bởi khách hàng khác." });

            try
            {
                var newCustomer = new Customer()
                {
                    CustomerName = customerName,
                    ContactName  = contactName ?? "",
                    Phone        = phone ?? "",
                    Email        = email,
                    Province     = province,
                    Address      = address ?? "",
                    IsLocked     = false
                };
                int newId = await PartnerDataService.AddCustomerAsync(newCustomer);
                var created = await PartnerDataService.GetCustomerAsync(newId);
                return Json(new
                {
                    code = 1,
                    message = "",
                    data = new
                    {
                        created!.CustomerID,
                        created.CustomerName,
                        created.ContactName,
                        created.Phone,
                        created.Email,
                        created.Province,
                        created.Address
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new { code = 0, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateOrderCustomer(int orderID, int customerID)
        {
            try
            {
                bool result = await SalesDataService.UpdateOrderCustomerAsync(
                    orderID,
                    customerID <= 0 ? (int?)null : customerID);
                return Json(result ? new ApiResult(1, "") : new ApiResult(0, "Không thể cập nhật khách hàng."));
            }
            catch (Exception ex)
            {
                return Json(new ApiResult(0, ex.Message));
            }
        }

        #endregion

        #region Shipper API

        [HttpGet]
        public async Task<IActionResult> GetAllShippers()
        {
            var result = await PartnerDataService.ListShippersAsync(new PaginationSearchInput
            {
                Page = 1,
                PageSize = 99,
                SearchValue = ""
            });
            var data = result.DataItems.Select(s => new
            {
                s.ShipperID,
                s.ShipperName,
                s.Phone
            });
            return Json(data);
        }

        [HttpPost]
        public async Task<IActionResult> CreateShipperFromModal(string shipperName, string phone)
        {
            if (string.IsNullOrWhiteSpace(shipperName))
                return Json(new { code = 0, message = "Tên người giao hàng không được để trống." });

            try
            {
                var newShipper = new Shipper()
                {
                    ShipperName = shipperName,
                    Phone = phone ?? ""
                };
                int newId = await PartnerDataService.AddShipperAsync(newShipper);
                var created = await PartnerDataService.GetShipperAsync(newId);
                return Json(new
                {
                    code = 1,
                    message = "",
                    data = new
                    {
                        created!.ShipperID,
                        created.ShipperName,
                        created.Phone
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new { code = 0, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateOrderShipperDelivery(int orderID, int shipperID,
            string deliveryProvince, string deliveryAddress)
        {
            try
            {
                bool result = await SalesDataService.UpdateOrderShipperDeliveryAsync(
                    orderID,
                    shipperID == 0 ? null : shipperID,
                    deliveryProvince ?? "",
                    deliveryAddress ?? "");
                return Json(result ? new ApiResult(1, "") : new ApiResult(0, "Không thể cập nhật thông tin giao hàng."));
            }
            catch (Exception ex)
            {
                return Json(new ApiResult(0, ex.Message));
            }
        }

        #endregion

        #region Xem và xử lý đơn hàng

        public async Task<IActionResult> Detail(int id)
        {
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Details = await SalesDataService.ListDetailsAsync(id);
            ViewBag.Title = $"Chi tiết đơn hàng #{id}";
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Accept(int id)
        {
            var model = await SalesDataService.GetOrderAsync(id);
            return PartialView(model);
        }

        [HttpPost]
        [ActionName("Accept")]
        public async Task<IActionResult> AcceptPost(int id)
        {
            var userData = User.GetUserData();
            int employeeID = 0;
            if (userData != null && int.TryParse(userData.UserId, out int parsedId))
                employeeID = parsedId;

            await SalesDataService.AcceptOrderAsync(id, employeeID);
            return RedirectToAction("Detail", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Shipping(int id)
        {
            var model = await SalesDataService.GetOrderAsync(id);
            var shippers = await PartnerDataService.ListShippersAsync(new PaginationSearchInput
            {
                Page = 1,
                PageSize = 0,
                SearchValue = ""
            });
            ViewBag.Shippers = shippers.DataItems;
            return PartialView(model);
        }

        [HttpPost]
        [ActionName("Shipping")]
        public async Task<IActionResult> ShippingPost(int id, int shipperID)
        {
            try
            {
                await SalesDataService.ShipOrderAsync(id, shipperID);
                return RedirectToAction("Detail", new { id });
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Detail", new { id });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Finish(int id)
        {
            var model = await SalesDataService.GetOrderAsync(id);
            return PartialView(model);
        }

        [HttpPost]
        [ActionName("Finish")]
        public async Task<IActionResult> FinishPost(int id)
        {
            await SalesDataService.CompleteOrderAsync(id);
            return RedirectToAction("Detail", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Reject(int id)
        {
            var model = await SalesDataService.GetOrderAsync(id);
            return PartialView(model);
        }

        [HttpPost]
        [ActionName("Reject")]
        public async Task<IActionResult> RejectPost(int id)
        {
            var userData = User.GetUserData();
            int employeeID = 0;
            if (userData != null && int.TryParse(userData.UserId, out int parsedId))
                employeeID = parsedId;

            await SalesDataService.RejectOrderAsync(id, employeeID);
            return RedirectToAction("Detail", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Cancel(int id)
        {
            var model = await SalesDataService.GetOrderAsync(id);
            return PartialView(model);
        }

        [HttpPost]
        [ActionName("Cancel")]
        public async Task<IActionResult> CancelPost(int id)
        {
            var userData = User.GetUserData();
            int employeeID = 0;
            if (userData != null && int.TryParse(userData.UserId, out int parsedId))
                employeeID = parsedId;

            await SalesDataService.CancelOrderAsync(id, employeeID);
            return RedirectToAction("Detail", new { id });
        }

        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                try { await SalesDataService.DeleteOrderAsync(id); } catch { }
                return RedirectToAction("Index");
            }

            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return PartialView(model);
        }

        #endregion

        #region Quản lý mặt hàng trong đơn hàng

        [HttpGet]
        public async Task<IActionResult> LoadOrderDetails(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return Content("");

            var details = await SalesDataService.ListDetailsAsync(id);
            ViewBag.OrderID = id;
            ViewBag.OrderStatus = order.Status;
            return PartialView("_OrderDetails", details);
        }

        [HttpGet]
        public async Task<IActionResult> AddOrderItem(int id)
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>("SearchProductInDetail")
                        ?? new ProductSearchInput { Page = 1, PageSize = 5, SearchValue = "" };
            ViewBag.OrderID = id;
            var products = await CatalogDataService.ListProductsAsync(input);
            return PartialView(products);
        }

        [HttpGet]
        public async Task<IActionResult> SearchProductInDetail(int orderID, string searchValue = "",
            int pageSize = 5, int page = 1)
        {
            var input = new ProductSearchInput
            {
                Page = page,
                PageSize = pageSize,
                SearchValue = searchValue
            };
            ApplicationContext.SetSessionData("SearchProductInDetail", input);
            var result = await CatalogDataService.ListProductsAsync(input);
            ViewBag.OrderID = orderID;
            return PartialView("_SearchProductInDetail", result);
        }

        /// <summary>
        /// POST: Thêm hoặc cập nhật mặt hàng vào đơn hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> AddOrderItem(int orderID, int productID, int quantity, decimal salePrice)
        {
            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng phải lớn hơn 0"));
            if (salePrice < 0)
                return Json(new ApiResult(0, "Giá bán không được âm"));

            try
            {
                // Kiểm tra mặt hàng đã tồn tại trong đơn chưa
                var existing = await SalesDataService.GetDetailAsync(orderID, productID);

                bool result;
                if (existing != null)
                {
                    // Nếu đã có thì cộng dồn số lượng và cập nhật giá
                    result = await SalesDataService.UpdateDetailAsync(new OrderDetail()
                    {
                        OrderID   = orderID,
                        ProductID = productID,
                        Quantity  = existing.Quantity + quantity,
                        SalePrice = salePrice
                    });
                }
                else
                {
                    // Chưa có thì thêm mới
                    result = await SalesDataService.AddDetailAsync(new OrderDetail()
                    {
                        OrderID   = orderID,
                        ProductID = productID,
                        Quantity  = quantity,
                        SalePrice = salePrice
                    });
                }

                return Json(result ? new ApiResult(1, "") : new ApiResult(0, "Không thể thêm mặt hàng"));
            }
            catch (Exception ex)
            {
                return Json(new ApiResult(0, ex.Message));
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditOrderItem(int id, int productId)
        {
            var detail = await SalesDataService.GetDetailAsync(id, productId);
            return PartialView(detail);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateOrderItem(int orderID, int productID, int quantity, decimal salePrice)
        {
            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng phải lớn hơn 0"));
            if (salePrice < 0)
                return Json(new ApiResult(0, "Giá bán không được âm"));

            try
            {
                var result = await SalesDataService.UpdateDetailAsync(new OrderDetail()
                {
                    OrderID   = orderID,
                    ProductID = productID,
                    Quantity  = quantity,
                    SalePrice = salePrice
                });
                return Json(result ? new ApiResult(1, "") : new ApiResult(0, "Không thể cập nhật mặt hàng"));
            }
            catch (Exception ex)
            {
                return Json(new ApiResult(0, ex.Message));
            }
        }

        [AcceptVerbs("GET", "POST")]
        public async Task<IActionResult> DeleteOrderItem(int id, int productId)
        {
            if (Request.Method == "POST")
            {
                try
                {
                    var result = await SalesDataService.DeleteDetailAsync(id, productId);
                    return Json(result ? new ApiResult(1, "") : new ApiResult(0, "Không thể xóa mặt hàng"));
                }
                catch (Exception ex)
                {
                    return Json(new ApiResult(0, ex.Message));
                }
            }

            var detail = await SalesDataService.GetDetailAsync(id, productId);
            ViewBag.OrderID = id;
            return PartialView(detail);
        }

        #endregion
    }
}