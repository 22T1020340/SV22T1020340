using Dapper;
using MySql.Data.MySqlClient;
using SV22T1020340.DataLayers.Interfaces;
using SV22T1020340.Models.Catalog;
using SV22T1020340.Models.Common;

namespace SV22T1020340.DataLayers.MySQL
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu liên quan đến loại hàng trên MySQL
    /// </summary>
    public class CategoryRepository : ICategoryRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Ctor
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến CSDL MySQL</param>
        public CategoryRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Tìm kiếm và lấy danh sách loại hàng dưới dạng phân trang
        /// </summary>
        public async Task<PagedResult<Category>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new MySqlConnection(_connectionString);
            
            // Đảm bảo SearchValue không bị null để tránh lỗi tìm kiếm
            string searchValue = input.SearchValue ?? "";

            var parameters = new
            {
                searchValue = $"%{searchValue}%",
                pageSize = input.PageSize,
                offset = (input.Page - 1) * input.PageSize
            };

            // 1. Lấy tổng số dòng (Tách riêng để an toàn trên mọi hệ điều hành)
            var sqlCount = "SELECT COUNT(*) FROM Categories WHERE CategoryName LIKE @searchValue";
            int rowCount = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);

            // 2. Lấy dữ liệu phân trang
            var sqlData = @"SELECT CategoryID, CategoryName, Description
                            FROM Categories
                            WHERE CategoryName LIKE @searchValue
                            ORDER BY CategoryName
                            LIMIT @pageSize OFFSET @offset";
            
            var data = (await connection.QueryAsync<Category>(sqlData, parameters)).ToList();

            return new PagedResult<Category>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = data
            };
        }

        /// <summary>
        /// Lấy thông tin 1 loại hàng theo mã ID
        /// </summary>
        public async Task<Category?> GetAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "SELECT CategoryID, CategoryName, Description FROM Categories WHERE CategoryID = @id";
            return await connection.QueryFirstOrDefaultAsync<Category>(sql, new { id });
        }

        /// <summary>
        /// Bổ sung một loại hàng mới
        /// </summary>
        public async Task<int> AddAsync(Category data)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = @"INSERT INTO Categories (CategoryName, Description)
                        VALUES (@CategoryName, @Description);
                        SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin loại hàng
        /// </summary>
        public async Task<bool> UpdateAsync(Category data)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = @"UPDATE Categories 
                        SET CategoryName = @CategoryName,
                            Description  = @Description
                        WHERE CategoryID = @CategoryID";
            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Xóa loại hàng
        /// </summary>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "DELETE FROM Categories WHERE CategoryID = @id";
            int rows = await connection.ExecuteAsync(sql, new { id });
            return rows > 0;
        }

        /// <summary>
        /// Kiểm tra xem loại hàng có đang được sử dụng ở bảng Sản phẩm (Products) không
        /// </summary>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "SELECT EXISTS(SELECT 1 FROM Products WHERE CategoryID = @id)";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}