using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020340.BusinessLayers;
using System.Security.Claims;

namespace SV22T1020340.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến tài khoản người dùng (đăng nhập, đăng xuất, đổi mật khẩu)
    /// </summary>
    [Authorize]
    public class AccountController : Controller
    {
        #region Login / Logout

        /// <summary>
        /// Hiển thị form đăng nhập
        /// </summary>
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            // Nếu đã đăng nhập thì chuyển về trang chủ
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View();
        }

        /// <summary>
        /// Xử lý yêu cầu đăng nhập
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken] // Bảo mật chống CSRF
        public async Task<IActionResult> Login(string username, string password)
        {
            ViewBag.Username = username;

            // 1. Kiểm tra đầu vào
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ thông tin");
                return View();
            }

            try
            {
                // 2. Mã hóa mật khẩu MD5 trước khi so sánh
                string hashedPassword = CryptHelper.HashMD5(password);

                // 3. Xác thực từ Database thông qua SecurityDataService
                var userAccount = await SecurityDataService.AuthorizeEmployeeAsync(username, hashedPassword);

                if (userAccount == null)
                {
                    ModelState.AddModelError("Error", "Đăng nhập thất bại. Sai email hoặc mật khẩu.");
                    return View();
                }

                // 4. Tạo WebUserData và xử lý Roles (tách dấu , hoặc ;)
                var webUserData = new WebUserData()
                {
                    UserId = userAccount.UserId,
                    UserName = userAccount.UserName,
                    DisplayName = userAccount.DisplayName,
                    Email = userAccount.Email,
                    Photo = userAccount.Photo,
                    Roles = userAccount.RoleNames
                                    .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                                    .Select(r => r.Trim())
                                    .ToList()
                };

                // 5. Ghi nhận phiên đăng nhập (SignIn) vào Cookie
                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    webUserData.CreatePrincipal()
                );

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("Error", $"Lỗi hệ thống: {ex.Message}");
                return View();
            }
        }

        /// <summary>
        /// Đăng xuất
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        #endregion

        #region Change Password

        /// <summary>
        /// Hiển thị giao diện đổi mật khẩu
        /// </summary>
        [HttpGet]
        public IActionResult ChangePassword()
        {
            ViewBag.Title = "Đổi mật khẩu";
            return View();
        }

        /// <summary>
        /// Xử lý đổi mật khẩu
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            ViewBag.Title = "Đổi mật khẩu";

            // Lấy thông tin User hiện tại từ Extension đã viết
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login");

            // Kiểm tra tính hợp lệ
            if (string.IsNullOrWhiteSpace(oldPassword))
                ModelState.AddModelError("oldPassword", "Nhập mật khẩu cũ");
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
                ModelState.AddModelError("newPassword", "Mật khẩu mới phải từ 6 ký tự");
            if (newPassword != confirmPassword)
                ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp");

            if (!ModelState.IsValid) return View();

            try
            {
                // Kiểm tra mật khẩu cũ có đúng không
                string hashedOld = CryptHelper.HashMD5(oldPassword);
                var check = await SecurityDataService.AuthorizeEmployeeAsync(userData.UserName!, hashedOld);
                if (check == null)
                {
                    ModelState.AddModelError("oldPassword", "Mật khẩu cũ không đúng");
                    return View();
                }

                // Thực hiện đổi mật khẩu
                string hashedNew = CryptHelper.HashMD5(newPassword);
                bool result = await SecurityDataService.ChangeEmployeePasswordAsync(userData.UserName!, hashedNew);
                
                if (result)
                {
                    // Đổi thành công thì đăng xuất bắt đăng nhập lại
                    await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return RedirectToAction("Login");
                }
                
                ModelState.AddModelError("", "Đổi mật khẩu thất bại");
                return View();
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View();
            }
        }

        #endregion

        /// <summary>
        /// Trang báo lỗi khi không đủ quyền truy cập vào chức năng
        /// </summary>
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            ViewBag.Title = "Từ chối truy cập";
            return View();
        }
    }
}