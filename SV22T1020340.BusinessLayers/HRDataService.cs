using SV22T1020340.DataLayers.Interfaces;
using SV22T1020340.DataLayers.MySQL;
using SV22T1020340.Models.Common;
using SV22T1020340.Models.HR;

namespace SV22T1020340.BusinessLayers
{
    public static class HRDataService
    {
        private static readonly IEmployeeRepository employeeDB;

        static HRDataService()
        {
            employeeDB = new EmployeeRepository(Configuration.ConnectionString);
        }

        public static async Task<PagedResult<Employee>> ListEmployeesAsync(PaginationSearchInput input)
        {
            return await employeeDB.ListAsync(input);
        }

        public static async Task<Employee?> GetEmployeeAsync(int employeeID)
        {
            return await employeeDB.GetAsync(employeeID);
        }

        public static async Task<int> AddEmployeeAsync(Employee data)
        {
            if (string.IsNullOrWhiteSpace(data.FullName))
                throw new ArgumentException("Họ và tên không được để trống.");
            return await employeeDB.AddAsync(data);
        }

        public static async Task<bool> UpdateEmployeeAsync(Employee data)
        {
            return await employeeDB.UpdateAsync(data);
        }

        public static async Task<bool> DeleteEmployeeAsync(int employeeID)
        {
            return await employeeDB.DeleteAsync(employeeID);
        }

        public static async Task<bool> IsUsedEmployeeAsync(int employeeID)
        {
            return await employeeDB.IsUsedAsync(employeeID);
        }

        public static async Task<bool> ValidateEmployeeEmailAsync(string email, int employeeID = 0)
        {
            return await employeeDB.ValidateEmailAsync(email, employeeID);
        }

        
        public static async Task<List<string>> GetEmployeeRoleNamesAsync(int employeeID)
        {
            return await employeeDB.GetRoleNamesAsync(employeeID);
        }
    }
}