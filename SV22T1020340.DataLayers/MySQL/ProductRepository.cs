using Dapper;
using MySql.Data.MySqlClient;
using SV22T1020340.DataLayers.Interfaces;
using SV22T1020340.Models.Catalog;
using SV22T1020340.Models.Common;

namespace SV22T1020340.DataLayers.MySQL
{
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;
        public ProductRepository(string connectionString) => _connectionString = connectionString;

        // --- XỬ LÝ MẶT HÀNG ---

        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            using var connection = new MySqlConnection(_connectionString);
            var result = new PagedResult<Product> { Page = input.Page, PageSize = input.PageSize };
            var parameters = new
            {
                searchValue = $"%{input.SearchValue}%",
                categoryID = input.CategoryID,
                supplierID = input.SupplierID,
                minPrice = input.MinPrice,
                maxPrice = input.MaxPrice,
                offset = (input.Page - 1) * input.PageSize,
                limit = input.PageSize
            };

            string sqlCount = @"SELECT COUNT(*) FROM Products 
                                WHERE (ProductName LIKE @searchValue OR ProductDescription LIKE @searchValue)
                                  AND (@categoryID = 0 OR CategoryID = @categoryID)
                                  AND (@supplierID = 0 OR SupplierID = @supplierID)
                                  AND (Price >= @minPrice)
                                  AND (@maxPrice <= 0 OR Price <= @maxPrice)";
            result.RowCount = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);

            string sqlList = @"SELECT * FROM Products 
                               WHERE (ProductName LIKE @searchValue OR ProductDescription LIKE @searchValue)
                                 AND (@categoryID = 0 OR CategoryID = @categoryID)
                                 AND (@supplierID = 0 OR SupplierID = @supplierID)
                                 AND (Price >= @minPrice)
                                 AND (@maxPrice <= 0 OR Price <= @maxPrice)
                               ORDER BY ProductName
                               LIMIT @limit OFFSET @offset";
            result.DataItems = (await connection.QueryAsync<Product>(sqlList, parameters)).ToList();
            return result;
        }

        public async Task<Product?> GetAsync(int productID)
        {
            using var connection = new MySqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<Product>("SELECT * FROM Products WHERE ProductID = @productID", new { productID });
        }

        public async Task<int> AddAsync(Product data)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"INSERT INTO Products(ProductName, ProductDescription, SupplierID, CategoryID, Unit, Price, Photo, IsSelling)
                           VALUES(@ProductName, @ProductDescription, @SupplierID, @CategoryID, @Unit, @Price, @Photo, @IsSelling);
                           SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Product data)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"UPDATE Products 
                           SET ProductName = @ProductName, ProductDescription = @ProductDescription, 
                               SupplierID = @SupplierID, CategoryID = @CategoryID, Unit = @Unit, 
                               Price = @Price, Photo = @Photo, IsSelling = @IsSelling
                           WHERE ProductID = @ProductID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> DeleteAsync(int productID)
        {
            using var connection = new MySqlConnection(_connectionString);
            // Xóa ảnh và thuộc tính trước để tránh lỗi khóa ngoại nếu Database không để Cascade
            await connection.ExecuteAsync("DELETE FROM ProductPhotos WHERE ProductID = @productID", new { productID });
            await connection.ExecuteAsync("DELETE FROM ProductAttributes WHERE ProductID = @productID", new { productID });
            return await connection.ExecuteAsync("DELETE FROM Products WHERE ProductID = @productID", new { productID }) > 0;
        }

        public async Task<bool> IsUsedAsync(int productID)
        {
            using var connection = new MySqlConnection(_connectionString);
            return await connection.ExecuteScalarAsync<bool>("SELECT EXISTS(SELECT 1 FROM OrderDetails WHERE ProductID = @productID)", new { productID });
        }

        // --- XỬ LÝ THUỘC TÍNH ---

        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using var connection = new MySqlConnection(_connectionString);
            return (await connection.QueryAsync<ProductAttribute>("SELECT * FROM ProductAttributes WHERE ProductID = @productID ORDER BY DisplayOrder", new { productID })).ToList();
        }

        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using var connection = new MySqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<ProductAttribute>("SELECT * FROM ProductAttributes WHERE AttributeID = @attributeID", new { attributeID });
        }

        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"INSERT INTO ProductAttributes(ProductID, AttributeName, AttributeValue, DisplayOrder)
                           VALUES(@ProductID, @AttributeName, @AttributeValue, @DisplayOrder);
                           SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"UPDATE ProductAttributes 
                           SET AttributeName = @AttributeName, AttributeValue = @AttributeValue, DisplayOrder = @DisplayOrder
                           WHERE AttributeID = @AttributeID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            using var connection = new MySqlConnection(_connectionString);
            return await connection.ExecuteAsync("DELETE FROM ProductAttributes WHERE AttributeID = @attributeID", new { attributeID }) > 0;
        }

        // --- XỬ LÝ ẢNH ---

        public async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
        {
            using var connection = new MySqlConnection(_connectionString);
            return (await connection.QueryAsync<ProductPhoto>("SELECT * FROM ProductPhotos WHERE ProductID = @productID ORDER BY DisplayOrder", new { productID })).ToList();
        }

        public async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            using var connection = new MySqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<ProductPhoto>("SELECT * FROM ProductPhotos WHERE PhotoID = @photoID", new { photoID });
        }

        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"INSERT INTO ProductPhotos(ProductID, Photo, Description, DisplayOrder, IsHidden)
                           VALUES(@ProductID, @Photo, @Description, @DisplayOrder, @IsHidden);
                           SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"UPDATE ProductPhotos 
                           SET Photo = @Photo, Description = @Description, DisplayOrder = @DisplayOrder, IsHidden = @IsHidden
                           WHERE PhotoID = @PhotoID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            using var connection = new MySqlConnection(_connectionString);
            return await connection.ExecuteAsync("DELETE FROM ProductPhotos WHERE PhotoID = @photoID", new { photoID }) > 0;
        }
    }
}