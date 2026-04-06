using Dapper;
using MySql.Data.MySqlClient;
using SV22T1020340.DataLayers.Interfaces;
using SV22T1020340.Models.Common;
using SV22T1020340.Models.HR;

namespace SV22T1020340.DataLayers.MySQL
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly string _connectionString;

        public EmployeeRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<Employee>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new MySqlConnection(_connectionString);
            var parameters = new
            {
                searchValue = $"%{input.SearchValue}%",
                pageSize = input.PageSize,
                offset = (input.Page - 1) * input.PageSize
            };

            var sql = @"SELECT COUNT(*) FROM Employees 
                        WHERE (FullName LIKE @searchValue) OR (Email LIKE @searchValue);

                        SELECT * FROM Employees 
                        WHERE (FullName LIKE @searchValue) OR (Email LIKE @searchValue)
                        ORDER BY FullName
                        LIMIT @pageSize OFFSET @offset;";

            using var multi = await connection.QueryMultipleAsync(sql, parameters);
            int rowCount = await multi.ReadFirstAsync<int>();
            var data = (await multi.ReadAsync<Employee>()).ToList();

            return new PagedResult<Employee>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = data
            };
        }

        public async Task<Employee?> GetAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "SELECT * FROM Employees WHERE EmployeeID = @id";
            return await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { id });
        }

        public async Task<int> AddAsync(Employee data)
        {
            using var connection = new MySqlConnection(_connectionString);
            
            // ĐÃ SỬA: Thay @Password và @RoleNames bằng chuỗi rỗng ''
            var sql = @"INSERT INTO Employees(FullName, BirthDate, Address, Phone, Email, Photo, IsWorking, Password, RoleNames)
                        VALUES(@FullName, @BirthDate, @Address, @Phone, @Email, @Photo, @IsWorking, '', '');
                        SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Employee data)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = @"UPDATE Employees 
                        SET FullName = @FullName, 
                            BirthDate = @BirthDate, 
                            Address = @Address, 
                            Phone = @Phone, 
                            Email = @Email, 
                            Photo = @Photo, 
                            IsWorking = @IsWorking
                        WHERE EmployeeID = @EmployeeID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "DELETE FROM Employees WHERE EmployeeID = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "SELECT EXISTS(SELECT 1 FROM Orders WHERE EmployeeID = @id)";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "SELECT EXISTS(SELECT 1 FROM Employees WHERE Email = @email AND EmployeeID <> @id)";
            bool isUsed = await connection.ExecuteScalarAsync<bool>(sql, new { email, id });
            return !isUsed;
        }
        public async Task<List<string>> GetRoleNamesAsync(int id)
{
    using var connection = new MySqlConnection(_connectionString);
    var sql = "SELECT RoleNames FROM Employees WHERE EmployeeID = @id";
    // Lấy chuỗi từ DB (ví dụ: "admin,sales")
    string? roles = await connection.ExecuteScalarAsync<string>(sql, new { id });
    
    if (string.IsNullOrEmpty(roles)) return new List<string>();

    // Tách chuỗi thành danh sách, chấp nhận cả dấu phẩy và dấu chấm phẩy
    return roles.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(r => r.Trim())
                .ToList();
}
    }
}