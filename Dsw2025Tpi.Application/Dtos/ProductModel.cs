using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Dsw2025Tpi.Application.Dtos
{
    public record ProductModel
    {
        public record Request(string Sku, string InternalCode, string Name, string Description, decimal CurrentUnitPrice, int StockQuantity);

        public record Response(Guid Id, string? Sku, string? InternalCode, string? Name, string? Description,
            decimal? CurrentUnitPrice, int? StockQuantity, bool IsActive);

        
        public record UpdateRequest(string Sku, string InternalCode, string Name,string Description, decimal CurrentUnitPrice, int StockQuantity);
        public record PatchRequest
        {
            public bool? IsActive { get; init; }
        }

        public record ResponsePagination(List<Response> ProductItems, int Total);
        public record FilterProduct(string? Status, string? Search, int? PageNumber, int? PageSize);
    }
}
