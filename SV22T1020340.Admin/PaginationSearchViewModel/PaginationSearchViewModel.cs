using SV22T1020340.Models.Common;
namespace SV22T1020340.Admin.Models
{
    public class PaginationSearchViewModel<T> where T : class
    {
        public required PaginationSearchInput Input {get;set;}
        public required PagedResult<T> Result {get;set;}
    }
}