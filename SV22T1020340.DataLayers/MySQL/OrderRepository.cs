using Dapper;
using MySql.Data.MySqlClient;
using SV22T1020340.DataLayers.Interfaces;
using SV22T1020340.Models.Common;
using SV22T1020340.Models.Sales;

namespace SV22T1020340.DataLayers.MySQL
{
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;
        public OrderRepository(string connectionString) => _connectionString = connectionString;

        public async Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input)
        {
            using var connection = new MySqlConnection(_connectionString);
            var result = new PagedResult<OrderViewInfo> { Page = input.Page, PageSize = input.PageSize };

            var parameters = new {
                searchValue = $"%{input.SearchValue}%",
                status      = input.Status,
                dateFrom    = input.DateFrom,
                dateTo      = input.DateTo,
                offset      = input.PageSize <= 0 ? 0 : (input.Page - 1) * input.PageSize,
                limit       = input.PageSize <= 0 ? int.MaxValue : input.PageSize
            };

            string sqlCount = @"SELECT COUNT(*) 
                                FROM Orders as o
                                LEFT JOIN Customers as c ON o.CustomerID = c.CustomerID
                                WHERE (@status = 0 OR o.Status = @status)
                                  AND (@dateFrom IS NULL OR o.OrderTime >= @dateFrom)
                                  AND (@dateTo IS NULL OR o.OrderTime < DATE_ADD(@dateTo, INTERVAL 1 DAY))
                                  AND (c.CustomerName LIKE @searchValue OR o.DeliveryAddress LIKE @searchValue)";

            result.RowCount = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);

            string sqlList = @"SELECT o.*, 
                                      c.CustomerName as CustomerName,
                                      c.Phone as CustomerPhone,
                                      s.ShipperName as ShipperName,
                                      e.FullName as EmployeeName,
                                      COALESCE((SELECT SUM(od.Quantity * od.SalePrice)
                                                FROM OrderDetails od
                                                WHERE od.OrderID = o.OrderID), 0) as SumOfPrice
                               FROM Orders as o
                               LEFT JOIN Customers as c ON o.CustomerID = c.CustomerID
                               LEFT JOIN Shippers as s ON o.ShipperID = s.ShipperID
                               LEFT JOIN Employees as e ON o.EmployeeID = e.EmployeeID
                               WHERE (@status = 0 OR o.Status = @status)
                                 AND (@dateFrom IS NULL OR o.OrderTime >= @dateFrom)
                                 AND (@dateTo IS NULL OR o.OrderTime < DATE_ADD(@dateTo, INTERVAL 1 DAY))
                                 AND (c.CustomerName LIKE @searchValue OR o.DeliveryAddress LIKE @searchValue)
                               ORDER BY o.OrderTime DESC 
                               LIMIT @limit OFFSET @offset";

            result.DataItems = (await connection.QueryAsync<OrderViewInfo>(sqlList, parameters)).ToList();
            return result;
        }

        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"SELECT o.*, 
                                  c.CustomerName, c.ContactName, c.Address as CustomerAddress, 
                                  c.Phone as CustomerPhone, c.Email as CustomerEmail,
                                  s.ShipperName, s.Phone as ShipperPhone,
                                  e.FullName as EmployeeName
                           FROM Orders as o
                           LEFT JOIN Customers as c ON o.CustomerID = c.CustomerID
                           LEFT JOIN Shippers as s ON o.ShipperID = s.ShipperID
                           LEFT JOIN Employees as e ON o.EmployeeID = e.EmployeeID
                           WHERE o.OrderID = @orderID";
            return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { orderID });
        }

        public async Task<int> AddAsync(Order data)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"INSERT INTO Orders(CustomerID, OrderTime, DeliveryProvince, DeliveryAddress, 
                                              EmployeeID, AcceptTime, ShipperID, ShippedTime, FinishedTime, Status)
                           VALUES(@CustomerID, @OrderTime, @DeliveryProvince, @DeliveryAddress, 
                                  @EmployeeID, @AcceptTime, @ShipperID, @ShippedTime, @FinishedTime, @Status);
                           SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Order data)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"UPDATE Orders 
                           SET CustomerID        = @CustomerID, 
                               OrderTime         = @OrderTime, 
                               DeliveryProvince  = @DeliveryProvince, 
                               DeliveryAddress   = @DeliveryAddress, 
                               EmployeeID        = @EmployeeID, 
                               AcceptTime        = @AcceptTime, 
                               ShipperID         = @ShipperID, 
                               ShippedTime       = @ShippedTime, 
                               FinishedTime      = @FinishedTime, 
                               Status            = @Status
                           WHERE OrderID = @OrderID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> DeleteAsync(int orderID)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = "DELETE FROM Orders WHERE OrderID = @orderID";
            return await connection.ExecuteAsync(sql, new { orderID }) > 0;
        }

        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"SELECT od.*, p.ProductName, p.Unit, p.Photo
                           FROM OrderDetails as od
                           JOIN Products as p ON od.ProductID = p.ProductID
                           WHERE od.OrderID = @orderID";
            return (await connection.QueryAsync<OrderDetailViewInfo>(sql, new { orderID })).ToList();
        }

        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"SELECT od.*, p.ProductName, p.Unit, p.Photo
                           FROM OrderDetails as od
                           JOIN Products as p ON od.ProductID = p.ProductID
                           WHERE od.OrderID = @orderID AND od.ProductID = @productID";
            return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(sql, new { orderID, productID });
        }

        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"INSERT INTO OrderDetails(OrderID, ProductID, Quantity, SalePrice)
                           VALUES(@OrderID, @ProductID, @Quantity, @SalePrice)";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"UPDATE OrderDetails 
                           SET Quantity = @Quantity, SalePrice = @SalePrice 
                           WHERE OrderID = @OrderID AND ProductID = @ProductID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = "DELETE FROM OrderDetails WHERE OrderID = @orderID AND ProductID = @productID";
            return await connection.ExecuteAsync(sql, new { orderID, productID }) > 0;
        }

        public async Task<List<TopSellingProduct>> GetTopSellingProductsAsync(int top = 5)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"SELECT p.ProductName, SUM(od.Quantity) as TotalQuantity
                           FROM OrderDetails od
                           JOIN Products p ON od.ProductID = p.ProductID
                           JOIN Orders o ON od.OrderID = o.OrderID
                           WHERE o.Status = 4
                           GROUP BY od.ProductID, p.ProductName
                           ORDER BY TotalQuantity DESC
                           LIMIT @top";
            return (await connection.QueryAsync<TopSellingProduct>(sql, new { top })).ToList();
        }

        public async Task<bool> UpdateOrderCustomerAsync(int orderID, int? customerID)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = "UPDATE Orders SET CustomerID = @customerID WHERE OrderID = @orderID";
            return await connection.ExecuteAsync(sql, new { orderID, customerID }) > 0;
        }

        public async Task<bool> UpdateOrderShipperDeliveryAsync(int orderID, int? shipperID,
            string deliveryProvince, string deliveryAddress)
        {
            using var connection = new MySqlConnection(_connectionString);
            string sql = @"UPDATE Orders 
                           SET ShipperID        = @shipperID,
                               DeliveryProvince = @deliveryProvince,
                               DeliveryAddress  = @deliveryAddress
                           WHERE OrderID = @orderID";
            return await connection.ExecuteAsync(sql, new { orderID, shipperID, deliveryProvince, deliveryAddress }) > 0;
        }
        public async Task<OrderViewInfo?> GetCartAsync(int customerID)
        {
        using var connection = new MySqlConnection(_connectionString);
        string sql = @"SELECT o.*,
                            c.CustomerName, c.ContactName, c.Address as CustomerAddress,
                            c.Phone as CustomerPhone, c.Email as CustomerEmail
                    FROM Orders o
                    LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                    WHERE o.CustomerID = @customerID AND o.Status = 0
                    LIMIT 1";
        return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { customerID });
        }
    }
}