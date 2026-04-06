using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020340.BusinessLayers;
using SV22T1020340.Models.Partner;

namespace SV22T1020340.Shop.Controllers
{
    public class AccountController : Controller
    {
        #region Đăng nhập

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string? email, string? password, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "Vui lòng nhập email và mật khẩu.");
                return View();
            }

            var userAccount = await SecurityDataService.AuthorizeCustomerAsync(email, password);
            if (userAccount == null)
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
                return View();
            }

            var customer = await PartnerDataService.GetCustomerAsync(int.Parse(userAccount.UserId));
            if (customer == null)
            {
                ModelState.AddModelError("", "Tài khoản không tồn tại.");
                return View();
            }

            if (customer.IsLocked)
            {
                ModelState.AddModelError("", "Tài khoản của bạn đã bị khóa.");
                return View();
            }

            var webUserData = new WebUserData()
            {
                UserId      = customer.CustomerID.ToString(),
                UserName    = customer.Email,
                DisplayName = customer.CustomerName,
                Email       = customer.Email,
            };

            await HttpContext.SignInAsync("ShopCookie", webUserData.CreatePrincipal(),
                new AuthenticationProperties { IsPersistent = true });

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        #endregion

        #region Đăng xuất

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("ShopCookie");
            return RedirectToAction("Index", "Home");
        }

        #endregion

        #region Đăng ký

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(string? customerName, string? contactName,
            string? email, string? password, string? confirmPassword,
            string? phone, string? province, string? address)
        {
            ModelState.Clear();

            if (string.IsNullOrWhiteSpace(customerName))
                ModelState.AddModelError("", "Vui lòng nhập họ tên.");
            if (string.IsNullOrWhiteSpace(email))
                ModelState.AddModelError("", "Vui lòng nhập email.");
            if (string.IsNullOrWhiteSpace(password))
                ModelState.AddModelError("", "Vui lòng nhập mật khẩu.");
            if (!string.IsNullOrWhiteSpace(password) && password != confirmPassword)
                ModelState.AddModelError("", "Mật khẩu xác nhận không khớp.");
            if (!string.IsNullOrWhiteSpace(phone))
            {
                var digits = phone.Replace(" ", "").Replace("+", "").Replace("-", "");
                if (!digits.All(char.IsDigit))
                    ModelState.AddModelError("", "Số điện thoại chỉ được chứa chữ số.");
                else if (digits.Length < 9 || digits.Length > 11)
                    ModelState.AddModelError("", "Số điện thoại không hợp lệ (9-11 chữ số).");
            }

            if (!ModelState.IsValid)
                return View();

            bool emailExists = await PartnerDataService.ValidateCustomerEmailAsync(email!);
            if (emailExists)
            {
                ModelState.AddModelError("", "Email này đã được sử dụng bởi tài khoản khác.");
                return View();
            }

            try
            {
                var customer = new Customer
                {
                    CustomerName = customerName!,
                    ContactName  = string.IsNullOrWhiteSpace(contactName) ? customerName! : contactName,
                    Email        = email!,
                    Phone        = phone ?? "",
                    Province     = string.IsNullOrEmpty(province) ? null : province,
                    Address      = address ?? "",
                    IsLocked     = false
                };

                int newID = await PartnerDataService.AddCustomerAsync(customer);
                if (newID <= 0)
                {
                    ModelState.AddModelError("", "Đăng ký thất bại, vui lòng thử lại.");
                    return View();
                }

                await SecurityDataService.ChangeCustomerPasswordAsync(email!, password!);
                TempData["RegisterSuccess"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Lỗi: " + ex.Message);
                return View();
            }
        }

        #endregion

        #region Thông tin cá nhân

        [Authorize(AuthenticationSchemes = "ShopCookie")]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login");

            var customer = await PartnerDataService.GetCustomerAsync(int.Parse(userData.UserId!));
            if (customer == null) return RedirectToAction("Logout");

            return View(customer);
        }

        [Authorize(AuthenticationSchemes = "ShopCookie")]
        [HttpPost]
        public async Task<IActionResult> Profile(string? customerName, string? contactName,
            string? phone, string? province, string? address)
        {
            var userData = User.GetUserData();
            if (userData == null)
                return Json(new { success = false, message = "Phiên đăng nhập hết hạn." });

            var customer = await PartnerDataService.GetCustomerAsync(int.Parse(userData.UserId!));
            if (customer == null)
                return Json(new { success = false, message = "Tài khoản không tồn tại." });

            if (string.IsNullOrWhiteSpace(customerName))
                return Json(new { success = false, message = "Vui lòng nhập họ tên." });

            if (!string.IsNullOrWhiteSpace(phone))
            {
                var digits = phone.Replace(" ", "").Replace("+", "").Replace("-", "");
                if (!digits.All(char.IsDigit) || digits.Length < 9 || digits.Length > 11)
                    return Json(new { success = false, message = "Số điện thoại không hợp lệ (9-11 chữ số)." });
            }

            customer.CustomerName = customerName!;
            customer.ContactName  = contactName ?? "";
            customer.Phone        = phone ?? "";
            customer.Province     = string.IsNullOrEmpty(province) ? null : province;
            customer.Address      = address ?? "";

            bool result = await PartnerDataService.UpdateCustomerAsync(customer);

            return Json(new
            {
                success = result,
                message = result ? "Cập nhật thông tin thành công!" : "Cập nhật thất bại, vui lòng thử lại."
            });
        }

        #endregion

        #region Đổi mật khẩu

        [Authorize(AuthenticationSchemes = "ShopCookie")]
        [HttpGet]
        public IActionResult ChangePassword() => View();

        [Authorize(AuthenticationSchemes = "ShopCookie")]
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string? oldPassword, string? newPassword, string? confirmPassword)
        {
            var userData = User.GetUserData();
            if (userData == null)
                return Json(new { success = false, message = "Phiên đăng nhập hết hạn." });

            if (string.IsNullOrWhiteSpace(oldPassword))
                return Json(new { success = false, message = "Vui lòng nhập mật khẩu hiện tại." });
            if (string.IsNullOrWhiteSpace(newPassword))
                return Json(new { success = false, message = "Vui lòng nhập mật khẩu mới." });
            if (newPassword != confirmPassword)
                return Json(new { success = false, message = "Mật khẩu xác nhận không khớp." });

            var customer = await PartnerDataService.GetCustomerAsync(int.Parse(userData.UserId!));
            if (customer == null)
                return Json(new { success = false, message = "Tài khoản không tồn tại." });

            var check = await SecurityDataService.AuthorizeCustomerAsync(customer.Email ?? "", oldPassword!);
            if (check == null)
                return Json(new { success = false, message = "Mật khẩu hiện tại không đúng." });

            bool result = await SecurityDataService.ChangeCustomerPasswordAsync(customer.Email ?? "", newPassword!);

            return Json(new
            {
                success = result,
                message = result ? "Đổi mật khẩu thành công!" : "Đổi mật khẩu thất bại."
            });
        }

        #endregion

        public IActionResult AccessDenied() => View();
    }
}