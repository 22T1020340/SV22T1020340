using SV22T1020340.Models.Partner;

namespace SV22T1020340.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu liên quan đến người giao hàng
    /// </summary>
    public interface ISupplierRepository : IGenericRepository<Supplier>
    {
        // Kế thừa toàn bộ các hàm ListAsync, GetAsync, AddAsync, UpdateAsync, DeleteAsync, IsUsedAsync
    }
}