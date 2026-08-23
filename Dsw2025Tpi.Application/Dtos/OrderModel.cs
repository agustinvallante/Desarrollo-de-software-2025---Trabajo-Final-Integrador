using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dsw2025Tpi.Domain.Entities;

namespace Dsw2025Tpi.Application.Dtos
{
    public record OrderModel
    {
        public record OrderRequest(
         string UserId,
         string ShippingAddress,
         string BillingAddress,
         string? Notes,
         List<OrderItemRequest> OrderItems
         );
        public record OrderResponse(
            Guid Id,
            string UserId,
            string ShippingAddress,
            string BillingAddress,
            string Notes,
            List<OrderItemResponse> OrderItems,
            string OrderStatus
            );

        public record OrderItemRequest(Guid ProductId, int Quantity);

        public record OrderItemResponse(
            Guid ProductId,
            string ProductName,
            decimal UnitPrice,
            int Quantity,
            decimal SubTotal
        );

        public record OrderDetailedResponse(
            Guid Id,
            string UserId,
            string UserName,
            DateTime Date,
            string ShippingAddress,
            string BillingAddress,
            string Notes,
            List<OrderItemResponse> OrderItems,
            string OrderStatus,
            decimal TotalAmount
        );

        public record UpdateStatusRequest(OrderStatus status);

        public record OrderResponseEasy(
            Guid Id,
            string CustomerName,    // Nombre del cliente
            DateTime Date,          // Fecha
            string OrderStatus,     // Estado
            decimal TotalAmount     // Total ($)                           
        );

        public record ResponsePagination(List<OrderResponseEasy> OrderItems, int Total);

        public record FilterOrder(string? Status, string? Search, int? PageNumber, int? PageSize);

    }
}
