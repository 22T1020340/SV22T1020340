using System.Security.Claims;

namespace SV22T1020340.Shop
{
    /// <summary>
    /// Thông tin tài khoản khách hàng được lưu trong phiên đăng nhập (cookie)
    /// </summary>
    public class WebUserData
    {
        public string? UserId      { get; set; }
        public string? UserName    { get; set; }
        public string? DisplayName { get; set; }
        public string? Email       { get; set; }

        private List<Claim> Claims => new List<Claim>()
        {
            new Claim(nameof(UserId),      UserId      ?? ""),
            new Claim(nameof(UserName),    UserName    ?? ""),
            new Claim(nameof(DisplayName), DisplayName ?? ""),
            new Claim(nameof(Email),       Email       ?? ""),
            new Claim(ClaimTypes.Name,     DisplayName ?? ""),
        };

        /// <summary>
        /// Tạo Principal dựa trên thông tin của khách hàng
        /// </summary>
        public ClaimsPrincipal CreatePrincipal()
        {
            var identity = new ClaimsIdentity(Claims, "ShopCookie");
            return new ClaimsPrincipal(identity);
        }
    }

    /// <summary>
    /// Extension methods cho xác thực tài khoản khách hàng
    /// </summary>
    public static class WebUserExtensions
    {
        public static WebUserData? GetUserData(this ClaimsPrincipal principal)
        {
            try
            {
                if (principal == null || principal.Identity == null || !principal.Identity.IsAuthenticated)
                    return null;

                var userData = new WebUserData();
                userData.UserId      = principal.FindFirstValue(nameof(userData.UserId));
                userData.UserName    = principal.FindFirstValue(nameof(userData.UserName));
                userData.DisplayName = principal.FindFirstValue(nameof(userData.DisplayName));
                userData.Email       = principal.FindFirstValue(nameof(userData.Email));
                return userData;
            }
            catch
            {
                return null;
            }
        }
    }
}