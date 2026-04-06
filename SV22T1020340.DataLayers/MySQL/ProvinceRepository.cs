using Dapper;
using MySql.Data.MySqlClient;
using SV22T1020340.DataLayers.Interfaces;
using SV22T1020340.Models.DataDictionary;

namespace SV22T1020340.DataLayers.MySQL
{
    public class ProvinceRepository : IDataDictionaryRepository<Province>
    {
        private readonly string _connectionString;

        public ProvinceRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<List<Province>> ListAsync()
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = "SELECT ProvinceName FROM Provinces ORDER BY ProvinceName";
            var data = await connection.QueryAsync<Province>(sql);
            return data.ToList();
        }
    }
}