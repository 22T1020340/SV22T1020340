using SV22T1020340.DataLayers.Interfaces;
using SV22T1020340.DataLayers.MySQL;
using SV22T1020340.Models.Common;
using SV22T1020340.Models.Sales;

namespace SV22T1020340.BusinessLayers
{
    public static class SalesDataService
    {
        private static readonly IOrderRepository orderDB;

        static SalesDataService()
        {
            orderDB = new OrderRepository(Configuration.ConnectionString);
        }

        #region Order

        public static async Task<PagedResult<OrderViewInfo>> ListOrdersAsync(OrderSearchInput input)
        {
            // Đơn nháp (Cart = 0) không được hiện trong danh sách Admin
            // Nếu Status = 0 (tất cả) thì lọc bỏ Cart, nếu chọn cụ thể thì giữ nguyên
            var result = await orderDB.ListAsync(input);
            if (input.Status == 0)
                result.DataItems = result.DataItems
                    .Where(o => o.Status != OrderStatusEnum.Cart)
                    .ToList();
            return result;
        }

        public static async Task<OrderViewInfo?> GetOrderAsync(int orderID)
        {
            return await orderDB.GetAsync(orderID);
        }

        public static async Task<int> AddOrderAsync(int customerID, string deliveryProvince = "", string deliveryAddress = "")
        {
            Order data = new Order()
            {
                CustomerID       = customerID <= 0 ? (int?)null : customerID,
                DeliveryProvince = deliveryProvince ?? "",
                DeliveryAddress  = deliveryAddress ?? "",
                Status           = OrderStatusEnum.New,
                OrderTime        = DateTime.Now
            };
            return await orderDB.AddAsync(data);
        }

        public static async Task<bool> UpdateOrderAsync(Order data)
        {
            var order = await orderDB.GetAsync(data.OrderID);
            if (order == null) return false;

            if (order.Status != OrderStatusEnum.New)
                throw new InvalidOperationException("Chỉ được cập nhật đơn hàng ở trạng thái chờ duyệt.");

            return await orderDB.UpdateAsync(data);
        }

        public static async Task<bool> DeleteOrderAsync(int orderID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null) return false;

            if (order.Status != OrderStatusEnum.New &&
                order.Status != OrderStatusEnum.Rejected &&
                order.Status != OrderStatusEnum.Cancelled)
                throw new InvalidOperationException("Không thể xóa đơn hàng đã được duyệt hoặc đang giao.");

            return await orderDB.DeleteAsync(orderID);
        }

        #endregion

        #region Order Status Processing

        public static async Task<bool> AcceptOrderAsync(int orderID, int employeeID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.New) return false;

            order.EmployeeID = employeeID;
            order.AcceptTime = DateTime.Now;
            order.Status     = OrderStatusEnum.Accepted;
            return await orderDB.UpdateAsync(order);
        }

        public static async Task<bool> RejectOrderAsync(int orderID, int employeeID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.New) return false;

            order.EmployeeID   = employeeID;
            order.FinishedTime = DateTime.Now;
            order.Status       = OrderStatusEnum.Rejected;
            return await orderDB.UpdateAsync(order);
        }

        /// <summary>
        /// Hủy đơn hàng (New/Accepted/Shipping → Cancelled)
        /// </summary>
        /// <param name="orderID"></param>
        /// <param name="employeeID"></param>
        /// <returns></returns>
        public static async Task<bool> CancelOrderAsync(int orderID, int employeeID = 0)
        {
        var order = await orderDB.GetAsync(orderID);
        if (order == null) return false;

        // Cho phép hủy ở 3 trạng thái: chờ duyệt, đã duyệt, đang giao (khách boom hàng)
        if (order.Status != OrderStatusEnum.New &&
            order.Status != OrderStatusEnum.Accepted &&
            order.Status != OrderStatusEnum.Shipping)
            return false;

        if (employeeID > 0) order.EmployeeID = employeeID;
        order.FinishedTime = DateTime.Now;
        order.Status       = OrderStatusEnum.Cancelled;
        return await orderDB.UpdateAsync(order);
        }

        public static async Task<bool> ShipOrderAsync(int orderID, int shipperID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.Accepted) return false;

            order.ShipperID   = shipperID;
            order.ShippedTime = DateTime.Now;
            order.Status      = OrderStatusEnum.Shipping;
            return await orderDB.UpdateAsync(order);
        }

        public static async Task<bool> CompleteOrderAsync(int orderID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.Shipping) return false;

            order.FinishedTime = DateTime.Now;
            order.Status       = OrderStatusEnum.Completed;
            return await orderDB.UpdateAsync(order);
        }

        #endregion

        #region Order Detail

        public static async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            return await orderDB.ListDetailsAsync(orderID);
        }

        public static async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            return await orderDB.GetDetailAsync(orderID, productID);
        }

        public static async Task<bool> AddDetailAsync(OrderDetail data)
        {
            var order = await orderDB.GetAsync(data.OrderID);
            if (order == null) return false;

            // Cho phép cả Cart và New
            if (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Cart)
                throw new InvalidOperationException("Chỉ được thêm mặt hàng vào đơn hàng ở trạng thái chờ duyệt hoặc giỏ hàng.");
            if (data.Quantity <= 0)
                throw new ArgumentException("Số lượng phải lớn hơn 0.");

            return await orderDB.AddDetailAsync(data);
        }

        public static async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            var order = await orderDB.GetAsync(data.OrderID);
            if (order == null) return false;

            // Cho phép cả Cart và New
            if (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Cart)
                throw new InvalidOperationException("Chỉ được cập nhật mặt hàng khi đơn hàng ở trạng thái chờ duyệt hoặc giỏ hàng.");
            if (data.Quantity <= 0)
                throw new ArgumentException("Số lượng phải lớn hơn 0.");

            return await orderDB.UpdateDetailAsync(data);
        }

        public static async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null) return false;

            // Cho phép cả Cart và New
            if (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Cart)
                throw new InvalidOperationException("Chỉ được xóa mặt hàng khỏi đơn hàng ở trạng thái chờ duyệt hoặc giỏ hàng.");

            return await orderDB.DeleteDetailAsync(orderID, productID);
        }

        #endregion

        #region Cart (Giỏ hàng - đơn nháp Status = 0)

        public static async Task<OrderViewInfo?> GetCartAsync(int customerID)
        {
            return await orderDB.GetCartAsync(customerID);
        }

        public static async Task<int> GetOrCreateCartAsync(int customerID)
        {
            var cart = await orderDB.GetCartAsync(customerID);
            if (cart != null) return cart.OrderID;

            var order = new Order()
            {
                CustomerID = customerID,
                OrderTime  = DateTime.Now,
                Status     = OrderStatusEnum.Cart
            };
            return await orderDB.AddAsync(order);
        }

        public static async Task<bool> PlaceOrderAsync(int orderID,
            string deliveryProvince, string deliveryAddress)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.Cart) return false;

            order.DeliveryProvince = deliveryProvince ?? "";
            order.DeliveryAddress  = deliveryAddress ?? "";
            order.Status           = OrderStatusEnum.New;
            order.OrderTime        = DateTime.Now;
            return await orderDB.UpdateAsync(order);
        }

        #endregion

        #region Extra

        public static async Task<List<TopSellingProduct>> GetTopSellingProductsAsync(int top = 5)
        {
            return await orderDB.GetTopSellingProductsAsync(top);
        }

        public static async Task<bool> UpdateOrderCustomerAsync(int orderID, int? customerID)
        {
            return await orderDB.UpdateOrderCustomerAsync(orderID, customerID);
        }

        public static async Task<bool> UpdateOrderShipperDeliveryAsync(int orderID, int? shipperID,
            string deliveryProvince, string deliveryAddress)
        {
            return await orderDB.UpdateOrderShipperDeliveryAsync(orderID, shipperID, deliveryProvince, deliveryAddress);
        }

        #endregion
    }
}