using Dapper;
using MySql.Data.MySqlClient;
using SV22T1020340.DataLayers.Interfaces;
using SV22T1020340.Models.Security;
using System.Security.Cryptography;
using System.Text;

namespace SV22T1020340.DataLayers.MySQL
{
    public class CustomerAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public CustomerAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private static string ToMD5(string input)
        {
            using var md5 = MD5.Create();
            var bytes = md5.ComputeHash(Encoding.UTF8.GetBytes(input));
            return BitConverter.ToString(bytes).Replace("-", "").ToLower();
        }

        public async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = @"SELECT CAST(CustomerID AS CHAR(20)) AS UserId,
                               Email         AS UserName,
                               CustomerName  AS DisplayName,
                               Email,
                               ''            AS Photo,
                               ''            AS RoleNames
                        FROM   Customers
                        WHERE  Email    = @userName
                          AND  Password = @password
                          AND  IsLocked = 0";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql,
                new { userName, password = ToMD5(password) });
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = "UPDATE Customers SET Password = @password WHERE Email = @userName";
            return await connection.ExecuteAsync(sql,
                new { userName, password = ToMD5(password) }) > 0;
        }

        public async Task<bool> ChangeRoleNamesAsync(string userName, string roleNames)
        {
            return await Task.FromResult(false);
        }
    }
}