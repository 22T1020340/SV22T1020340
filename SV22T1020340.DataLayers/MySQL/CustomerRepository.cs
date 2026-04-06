using Dapper;
using MySql.Data.MySqlClient;
using SV22T1020340.DataLayers.Interfaces;
using SV22T1020340.Models.Common;
using SV22T1020340.Models.Partner;

namespace SV22T1020340.DataLayers.MySQL
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu cho khách hàng trên MySQL
    /// </summary>
    public class CustomerRepository : ICustomerRepository
    {
        private readonly string _connectionString;

        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new MySqlConnection(_connectionString);
            var parameters = new
            {
                searchValue = $"%{input.SearchValue}%",
                pageSize = input.PageSize,
                offset = (input.Page - 1) * input.PageSize
            };

            var sql = @"SELECT COUNT(*) FROM Customers 
                        WHERE (CustomerName LIKE @searchValue)
                           OR (ContactName  LIKE @searchValue)
                           OR (Email        LIKE @searchValue);

                        SELECT * FROM Customers 
                        WHERE (CustomerName LIKE @searchValue)
                           OR (ContactName  LIKE @searchValue)
                           OR (Email        LIKE @searchValue)
                        ORDER BY CustomerName
                        LIMIT @pageSize OFFSET @offset;";

            using var multi = await connection.QueryMultipleAsync(sql, parameters);
            int rowCount = await multi.ReadFirstAsync<int>();
            var data = (await multi.ReadAsync<Customer>()).ToList();

            return new PagedResult<Customer>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = data
            };
        }

        public async Task<Customer?> GetAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "SELECT * FROM Customers WHERE CustomerID = @id";
            return await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { id });
        }

        public async Task<int> AddAsync(Customer data)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = @"INSERT INTO Customers(CustomerName, ContactName, Province, Address, Phone, Email, IsLocked)
                        VALUES(@CustomerName, @ContactName, @Province, @Address, @Phone, @Email, @IsLocked);
                        SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Customer data)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = @"UPDATE Customers 
                        SET CustomerName = @CustomerName, 
                            ContactName  = @ContactName, 
                            Province     = @Province, 
                            Address      = @Address, 
                            Phone        = @Phone, 
                            Email        = @Email, 
                            IsLocked     = @IsLocked
                        WHERE CustomerID = @CustomerID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "DELETE FROM Customers WHERE CustomerID = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "SELECT EXISTS(SELECT 1 FROM Orders WHERE CustomerID = @id)";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "SELECT EXISTS(SELECT 1 FROM Customers WHERE Email = @email AND CustomerID <> @id)";
            return await connection.ExecuteScalarAsync<bool>(sql, new { email, id });
        }
    }
}