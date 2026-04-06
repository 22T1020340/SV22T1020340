namespace SV22T1020340.BusinessLayers
{
    /// <summary>
    /// Khởi tạo và lưu trữ các thông tin cấu hình sử dụng cho BusinessLayers
    /// </summary>
    public static class Configuration
    {
        private static string _connectionString;
        /// <summary>
        /// Khởi tạo cấu hình cho BusinessLayer (Hàm này phải được gọi trước khi chạy ứng dụng)
        /// </summary>
        /// <param name="connectionString">chuỗi tham số kết nối đến cơ sở dữ liệu</param>
        public static void Initialize(String connectionString)
        {
            _connectionString = connectionString;
        }
        /// <summary>
        /// chuỗi tham số kết nối đến cơ sở dữ liệu
        /// </summary>
        public static string ConnectionString => _connectionString;
    }
}