using Dapper;
using MySql.Data.MySqlClient;
using SV22T1020340.DataLayers.Interfaces;
using SV22T1020340.Models.Common;
using SV22T1020340.Models.Partner;

namespace SV22T1020340.DataLayers.MySQL
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu cho Shipper trên MySQL
    /// </summary>
    public class ShipperRepository : IShipperRepository
    {
        private readonly string _connectionString;

        public ShipperRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<Shipper>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new MySqlConnection(_connectionString);
            var parameters = new
            {
                searchValue = $"%{input.SearchValue}%",
                pageSize = input.PageSize,
                offset = (input.Page - 1) * input.PageSize
            };

            var sql = @"SELECT COUNT(*) FROM Shippers 
                        WHERE (ShipperName LIKE @searchValue) OR (Phone LIKE @searchValue);

                        SELECT * FROM Shippers 
                        WHERE (ShipperName LIKE @searchValue) OR (Phone LIKE @searchValue)
                        ORDER BY ShipperName
                        LIMIT @pageSize OFFSET @offset;";

            using var multi = await connection.QueryMultipleAsync(sql, parameters);
            int rowCount = await multi.ReadFirstAsync<int>();
            var data = (await multi.ReadAsync<Shipper>()).ToList();

            return new PagedResult<Shipper>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = data
            };
        }

        public async Task<Shipper?> GetAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "SELECT * FROM Shippers WHERE ShipperID = @id";
            return await connection.QueryFirstOrDefaultAsync<Shipper>(sql, new { id });
        }

        public async Task<int> AddAsync(Shipper data)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = @"INSERT INTO Shippers(ShipperName, Phone)
                        VALUES(@ShipperName, @Phone);
                        SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Shipper data)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = @"UPDATE Shippers 
                        SET ShipperName = @ShipperName, 
                            Phone = @Phone
                        WHERE ShipperID = @ShipperID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "DELETE FROM Shippers WHERE ShipperID = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            // Kiểm tra xem Shipper có đang giao đơn hàng nào không
            var sql = "SELECT EXISTS(SELECT 1 FROM Orders WHERE ShipperID = @id)";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}