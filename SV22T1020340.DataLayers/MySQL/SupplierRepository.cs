using Dapper;
using MySql.Data.MySqlClient;
using SV22T1020340.DataLayers.Interfaces;
using SV22T1020340.Models.Common;
using SV22T1020340.Models.Partner;

namespace SV22T1020340.DataLayers.MySQL
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu cho Nhà cung cấp trên MySQL
    /// </summary>
    public class SupplierRepository : ISupplierRepository
    {
        private readonly string _connectionString;

        public SupplierRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<Supplier>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new MySqlConnection(_connectionString);
            var parameters = new
            {
                searchValue = $"%{input.SearchValue}%",
                pageSize = input.PageSize,
                offset = (input.Page - 1) * input.PageSize
            };

            var sql = @"SELECT COUNT(*) FROM Suppliers 
                        WHERE (SupplierName LIKE @searchValue) OR (ContactName LIKE @searchValue);

                        SELECT * FROM Suppliers 
                        WHERE (SupplierName LIKE @searchValue) OR (ContactName LIKE @searchValue)
                        ORDER BY SupplierName
                        LIMIT @pageSize OFFSET @offset;";

            using var multi = await connection.QueryMultipleAsync(sql, parameters);
            int rowCount = await multi.ReadFirstAsync<int>();
            var data = (await multi.ReadAsync<Supplier>()).ToList();

            return new PagedResult<Supplier>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = data
            };
        }

        public async Task<Supplier?> GetAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "SELECT * FROM Suppliers WHERE SupplierID = @id";
            return await connection.QueryFirstOrDefaultAsync<Supplier>(sql, new { id });
        }

        public async Task<int> AddAsync(Supplier data)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = @"INSERT INTO Suppliers(SupplierName, ContactName, Province, Address, Phone, Email)
                        VALUES(@SupplierName, @ContactName, @Province, @Address, @Phone, @Email);
                        SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Supplier data)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = @"UPDATE Suppliers 
                        SET SupplierName = @SupplierName, 
                            ContactName  = @ContactName, 
                            Province     = @Province, 
                            Address      = @Address, 
                            Phone        = @Phone, 
                            Email        = @Email
                        WHERE SupplierID = @SupplierID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "DELETE FROM Suppliers WHERE SupplierID = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "SELECT EXISTS(SELECT 1 FROM Products WHERE SupplierID = @id)";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}