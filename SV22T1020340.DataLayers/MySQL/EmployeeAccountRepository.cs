using Dapper;
using MySql.Data.MySqlClient;
using SV22T1020340.DataLayers.Interfaces;
using SV22T1020340.Models.Security;

namespace SV22T1020340.DataLayers.MySQL
{
    public class EmployeeAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public EmployeeAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = @"SELECT CAST(EmployeeID AS CHAR(20)) AS UserId,
                               Email                        AS UserName,
                               FullName                     AS DisplayName,
                               Email,
                               Photo,
                               RoleNames
                        FROM   Employees
                        WHERE  Email     = @userName
                          AND  Password  = @password
                          AND  IsWorking = 1";
                          
            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { userName, password });
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "UPDATE Employees SET Password = @password WHERE Email = @userName";
            int rows = await connection.ExecuteAsync(sql, new { userName, password });
            return rows > 0;
        }
        public async Task<bool> ChangeRoleNamesAsync(string userName, string roleNames)
{
    using var connection = new MySqlConnection(_connectionString);
    var sql = "UPDATE Employees SET RoleNames = @roleNames WHERE Email = @userName";
    int rows = await connection.ExecuteAsync(sql, new { roleNames, userName });
    return rows > 0;
}
    }
}