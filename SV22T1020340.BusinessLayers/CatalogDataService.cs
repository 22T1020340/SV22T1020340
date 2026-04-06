using SV22T1020340.DataLayers.Interfaces;
using SV22T1020340.DataLayers.MySQL; 
using SV22T1020340.Models.Catalog;
using SV22T1020340.Models.Common;

namespace SV22T1020340.BusinessLayers
{
    /// <summary>
    /// Cung cấp các chức năng xử lý nghiệp vụ liên quan đến mặt hàng,
    /// bao gồm cả loại hàng, thuộc tính mặt hàng và ảnh mặt hàng
    /// </summary>
    public static class CatalogDataService
    {
        /// <summary>
        /// Repository loại hàng
        /// </summary>
        private static readonly IGenericRepository<Category> categoryDB;

        /// <summary>
        /// Repository mặt hàng (bao gồm thuộc tính và ảnh)
        /// </summary>
        private static readonly IProductRepository productDB;

        /// <summary>
        /// Ctor - khởi tạo các repository dùng chuỗi kết nối từ Configuration
        /// </summary>
        static CatalogDataService()
        {
            categoryDB = new CategoryRepository(Configuration.ConnectionString);
            productDB = new ProductRepository(Configuration.ConnectionString);
        }

        // ===================== CATEGORY =====================

        /// <summary>
        /// Tìm kiếm và lấy danh sách loại hàng dưới dạng phân trang
        /// </summary>
        /// <param name="input">Đầu vào tìm kiếm, phân trang</param>
        /// <returns>Kết quả phân trang danh sách loại hàng</returns>
        public static async Task<PagedResult<Category>> ListCategoriesAsync(PaginationSearchInput input)
        {
            return await categoryDB.ListAsync(input);
        }

        /// <summary>
        /// Lấy thông tin của một loại hàng dựa vào mã loại hàng
        /// </summary>
        /// <param name="categoryID">Mã loại hàng cần lấy</param>
        /// <returns>Thông tin loại hàng hoặc null nếu không tồn tại</returns>
        public static async Task<Category?> GetCategoryAsync(int categoryID)
        {
            return await categoryDB.GetAsync(categoryID);
        }

        /// <summary>
        /// Bổ sung một loại hàng mới.
        /// Kiểm tra: CategoryName không được rỗng.
        /// </summary>
        /// <param name="data">Dữ liệu loại hàng cần bổ sung</param>
        /// <returns>Mã loại hàng được bổ sung</returns>
        /// <exception cref="ArgumentException">Ném ra khi dữ liệu không hợp lệ</exception>
        public static async Task<int> AddCategoryAsync(Category data)
        {
            if (string.IsNullOrWhiteSpace(data.CategoryName))
                throw new ArgumentException("Tên loại hàng không được để trống.");

            data.CategoryName = data.CategoryName.Trim();
            return await categoryDB.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin của một loại hàng.
        /// Kiểm tra: CategoryName không được rỗng.
        /// </summary>
        /// <param name="data">Dữ liệu loại hàng cần cập nhật</param>
        /// <returns>true nếu cập nhật thành công</returns>
        /// <exception cref="ArgumentException">Ném ra khi dữ liệu không hợp lệ</exception>
        public static async Task<bool> UpdateCategoryAsync(Category data)
        {
            if (string.IsNullOrWhiteSpace(data.CategoryName))
                throw new ArgumentException("Tên loại hàng không được để trống.");

            data.CategoryName = data.CategoryName.Trim();
            return await categoryDB.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa một loại hàng dựa vào mã loại hàng.
        /// Không thể xóa nếu loại hàng đang được tham chiếu bởi mặt hàng nào đó.
        /// </summary>
        /// <param name="categoryID">Mã loại hàng cần xóa</param>
        /// <returns>true nếu xóa thành công, false nếu loại hàng đang được sử dụng</returns>
        public static async Task<bool> DeleteCategoryAsync(int categoryID)
        {
            if (await categoryDB.IsUsedAsync(categoryID))
                return false;
            return await categoryDB.DeleteAsync(categoryID);
        }

        /// <summary>
        /// Kiểm tra xem một loại hàng có đang được tham chiếu bởi mặt hàng nào không
        /// </summary>
        /// <param name="categoryID">Mã loại hàng cần kiểm tra</param>
        /// <returns>true nếu đang được sử dụng, false nếu chưa</returns>
        public static async Task<bool> IsUsedCategoryAsync(int categoryID)
        {
            return await categoryDB.IsUsedAsync(categoryID);
        }

        // ===================== PRODUCT =====================

        /// <summary>
        /// Tìm kiếm và lấy danh sách mặt hàng dưới dạng phân trang
        /// </summary>
        /// <param name="input">Đầu vào tìm kiếm, phân trang (có thể lọc theo loại hàng, nhà cung cấp, khoảng giá)</param>
        /// <returns>Kết quả phân trang danh sách mặt hàng</returns>
        public static async Task<PagedResult<Product>> ListProductsAsync(ProductSearchInput input)
        {
            return await productDB.ListAsync(input);
        }

        /// <summary>
        /// Lấy thông tin của một mặt hàng dựa vào mã mặt hàng
        /// </summary>
        /// <param name="productID">Mã mặt hàng cần lấy</param>
        /// <returns>Thông tin mặt hàng hoặc null nếu không tồn tại</returns>
        public static async Task<Product?> GetProductAsync(int productID)
        {
            return await productDB.GetAsync(productID);
        }

        /// <summary>
        /// Bổ sung một mặt hàng mới.
        /// Kiểm tra: ProductName, Unit không được rỗng; Price phải lớn hơn 0.
        /// </summary>
        /// <param name="data">Dữ liệu mặt hàng cần bổ sung</param>
        /// <returns>Mã mặt hàng được bổ sung</returns>
        /// <exception cref="ArgumentException">Ném ra khi dữ liệu không hợp lệ</exception>
        public static async Task<int> AddProductAsync(Product data)
        {
            if (string.IsNullOrWhiteSpace(data.ProductName))
                throw new ArgumentException("Tên mặt hàng không được để trống.");
            if (string.IsNullOrWhiteSpace(data.Unit))
                throw new ArgumentException("Đơn vị tính không được để trống.");
            if (data.Price < 0)
                throw new ArgumentException("Giá mặt hàng không được âm.");

            data.ProductName = data.ProductName.Trim();
            data.Unit = data.Unit.Trim();
            return await productDB.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin của một mặt hàng.
        /// Kiểm tra: ProductName, Unit không được rỗng; Price phải lớn hơn hoặc bằng 0.
        /// </summary>
        /// <param name="data">Dữ liệu mặt hàng cần cập nhật</param>
        /// <returns>true nếu cập nhật thành công</returns>
        /// <exception cref="ArgumentException">Ném ra khi dữ liệu không hợp lệ</exception>
        public static async Task<bool> UpdateProductAsync(Product data)
        {
            if (string.IsNullOrWhiteSpace(data.ProductName))
                throw new ArgumentException("Tên mặt hàng không được để trống.");
            if (string.IsNullOrWhiteSpace(data.Unit))
                throw new ArgumentException("Đơn vị tính không được để trống.");
            if (data.Price < 0)
                throw new ArgumentException("Giá mặt hàng không được âm.");

            data.ProductName = data.ProductName.Trim();
            data.Unit = data.Unit.Trim();
            return await productDB.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa một mặt hàng dựa vào mã mặt hàng.
        /// Không thể xóa nếu mặt hàng đã xuất hiện trong đơn hàng nào đó.
        /// </summary>
        /// <param name="productID">Mã mặt hàng cần xóa</param>
        /// <returns>true nếu xóa thành công, false nếu mặt hàng đang được sử dụng</returns>
        public static async Task<bool> DeleteProductAsync(int productID)
        {
            if (await productDB.IsUsedAsync(productID))
                return false;
            return await productDB.DeleteAsync(productID);
        }

        /// <summary>
        /// Kiểm tra xem một mặt hàng có đang được tham chiếu trong đơn hàng không
        /// </summary>
        /// <param name="productID">Mã mặt hàng cần kiểm tra</param>
        /// <returns>true nếu đang được sử dụng, false nếu chưa</returns>
        public static async Task<bool> IsUsedProductAsync(int productID)
        {
            return await productDB.IsUsedAsync(productID);
        }

        // ===================== PRODUCT ATTRIBUTES =====================

        /// <summary>
        /// Lấy danh sách thuộc tính của một mặt hàng
        /// </summary>
        /// <param name="productID">Mã mặt hàng</param>
        /// <returns>Danh sách thuộc tính sắp xếp theo thứ tự hiển thị</returns>
        public static async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            return await productDB.ListAttributesAsync(productID);
        }

        /// <summary>
        /// Lấy thông tin của một thuộc tính mặt hàng
        /// </summary>
        /// <param name="attributeID">Mã thuộc tính</param>
        /// <returns>Thông tin thuộc tính hoặc null nếu không tồn tại</returns>
        public static async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            return await productDB.GetAttributeAsync(attributeID);
        }

        /// <summary>
        /// Bổ sung một thuộc tính mới cho mặt hàng.
        /// Kiểm tra: AttributeName, AttributeValue không được rỗng.
        /// </summary>
        /// <param name="data">Dữ liệu thuộc tính cần bổ sung</param>
        /// <returns>Mã thuộc tính được bổ sung</returns>
        /// <exception cref="ArgumentException">Ném ra khi dữ liệu không hợp lệ</exception>
        public static async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            if (string.IsNullOrWhiteSpace(data.AttributeName))
                throw new ArgumentException("Tên thuộc tính không được để trống.");
            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                throw new ArgumentException("Giá trị thuộc tính không được để trống.");

            data.AttributeName = data.AttributeName.Trim();
            data.AttributeValue = data.AttributeValue.Trim();
            return await productDB.AddAttributeAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin của một thuộc tính mặt hàng.
        /// Kiểm tra: AttributeName, AttributeValue không được rỗng.
        /// </summary>
        /// <param name="data">Dữ liệu thuộc tính cần cập nhật</param>
        /// <returns>true nếu cập nhật thành công</returns>
        /// <exception cref="ArgumentException">Ném ra khi dữ liệu không hợp lệ</exception>
        public static async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            if (string.IsNullOrWhiteSpace(data.AttributeName))
                throw new ArgumentException("Tên thuộc tính không được để trống.");
            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                throw new ArgumentException("Giá trị thuộc tính không được để trống.");

            data.AttributeName = data.AttributeName.Trim();
            data.AttributeValue = data.AttributeValue.Trim();
            return await productDB.UpdateAttributeAsync(data);
        }

        /// <summary>
        /// Xóa một thuộc tính của mặt hàng
        /// </summary>
        /// <param name="attributeID">Mã thuộc tính cần xóa</param>
        /// <returns>true nếu xóa thành công, false nếu không tìm thấy</returns>
        public static async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            return await productDB.DeleteAttributeAsync(attributeID);
        }

        // ===================== PRODUCT PHOTOS =====================

        /// <summary>
        /// Lấy danh sách ảnh của một mặt hàng
        /// </summary>
        /// <param name="productID">Mã mặt hàng</param>
        /// <returns>Danh sách ảnh sắp xếp theo thứ tự hiển thị</returns>
        public static async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
        {
            return await productDB.ListPhotosAsync(productID);
        }

        /// <summary>
        /// Lấy thông tin của một ảnh mặt hàng
        /// </summary>
        /// <param name="photoID">Mã ảnh</param>
        /// <returns>Thông tin ảnh hoặc null nếu không tồn tại</returns>
        public static async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            return await productDB.GetPhotoAsync(photoID);
        }

        /// <summary>
        /// Bổ sung một ảnh mới cho mặt hàng.
        /// Kiểm tra: Photo (tên file) và Description không được rỗng.
        /// </summary>
        /// <param name="data">Dữ liệu ảnh cần bổ sung</param>
        /// <returns>Mã ảnh được bổ sung</returns>
        /// <exception cref="ArgumentException">Ném ra khi dữ liệu không hợp lệ</exception>
        public static async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            if (string.IsNullOrWhiteSpace(data.Photo))
                throw new ArgumentException("Tên file ảnh không được để trống.");

            data.Photo = data.Photo.Trim();
            return await productDB.AddPhotoAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin của một ảnh mặt hàng.
        /// Kiểm tra: Photo (tên file) không được rỗng.
        /// </summary>
        /// <param name="data">Dữ liệu ảnh cần cập nhật</param>
        /// <returns>true nếu cập nhật thành công</returns>
        /// <exception cref="ArgumentException">Ném ra khi dữ liệu không hợp lệ</exception>
        public static async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            if (string.IsNullOrWhiteSpace(data.Photo))
                throw new ArgumentException("Tên file ảnh không được để trống.");

            data.Photo = data.Photo.Trim();
            return await productDB.UpdatePhotoAsync(data);
        }

        /// <summary>
        /// Xóa một ảnh của mặt hàng
        /// </summary>
        /// <param name="photoID">Mã ảnh cần xóa</param>
        /// <returns>true nếu xóa thành công, false nếu không tìm thấy</returns>
        public static async Task<bool> DeletePhotoAsync(long photoID)
        {
            return await productDB.DeletePhotoAsync(photoID);
        }
    }
}