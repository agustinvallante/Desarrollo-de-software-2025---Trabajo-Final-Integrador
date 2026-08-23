using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dsw2025Tpi.Application.Dtos;
using Dsw2025Tpi.Application.Exceptions;
using Dsw2025Tpi.Domain.Entities;
using Dsw2025Tpi.Domain.Interfaces;
using static Dsw2025Tpi.Application.Dtos.OrderModel;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Identity;

namespace Dsw2025Tpi.Application.Services
{
    public class OrderManagementService
    {
        private readonly IRepository _repository;
        private readonly ILogger<OrderManagementService> _logger;
        private readonly UserManager<IdentityUser> _userManager;

        public OrderManagementService(IRepository repository, ILogger<OrderManagementService> logger, UserManager<IdentityUser> userManager)
        {
            _repository = repository;
            _logger = logger;
            _userManager = userManager;
        }

        /* CREAR ORDEN (Este estaba bien, pero lo dejo completo) */
        public async Task<OrderModel.OrderResponse> AddOrder(OrderModel.OrderRequest request)
        {
            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null) throw new EntityNotFoundException($"El ID {request.UserId} no pertenece a ningún usuario.");

            if (string.IsNullOrWhiteSpace(request.ShippingAddress) || string.IsNullOrWhiteSpace(request.BillingAddress))
            {
                throw new ArgumentException("Valor inválido ingresado para Address");
            }

            var orderItems = new List<OrderItem>();
            decimal totalAmount = 0;

            foreach (var item in request.OrderItems)
            {
                var product = await _repository.GetById<Product>(item.ProductId);
                if (product == null || product.IsActive == false)
                    throw new EntityNotFoundException($"Producto con ID {item.ProductId} no encontrado.");

                if (!product.StockSufficient(item.Quantity))
                    throw new InvalidOperationException($"Stock insuficiente del producto: {product.Name}.");

                product.DecreaseStock(item.Quantity);
                await _repository.Update(product);

                var orderItem = new OrderItem
                {
                    ProductId = product.Id,
                    Product = product,
                    Quantity = item.Quantity,
                    UnitPrice = product.CurrentUnitPrice
                };
                orderItem.SubTotal = orderItem.CalculateSubTotal();
                totalAmount += orderItem.SubTotal;
                orderItems.Add(orderItem);
            }

            var order = new Order(
                request.ShippingAddress,
                request.BillingAddress,
                request.Notes,
                orderItems,
                totalAmount,
                user.Id);

            await _repository.Add(order); // AQUI FALLABA ANTES SI EL CONTEXTO ESTABA MAL

            return new OrderModel.OrderResponse(
                order.Id,
                order.UserId,
                order.ShippingAddress,
                order.BillingAddress,
                order.Notes,
                orderItems.Select(oi => new OrderModel.OrderItemResponse(
                    oi.ProductId,
                    oi.Product.Name,
                    oi.UnitPrice,
                    oi.Quantity,
                    oi.SubTotal
                )).ToList(),
                order.Status.ToString()
            );
        }

        /* OBTENER ORDEN POR ID */
        public async Task<OrderModel.OrderDetailedResponse?> DetailedOrderById(Guid id)
        {
            // ✅ CORREGIDO: Quitamos "Customer", solo traemos Productos
            var orden = await _repository.GetById<Order>(id, "OrderItems.Product");

            if (orden == null) throw new EntityNotFoundException($"Orden con ID {id} no encontrada.");

            var user = await _userManager.FindByIdAsync(orden.UserId);
            var nombreUsuario = user != null ? user.UserName : "Nombre NO disponible";

            return new OrderModel.OrderDetailedResponse(
                orden.Id,
                orden.UserId,
                nombreUsuario,
                orden.Date,
                orden.ShippingAddress,
                orden.BillingAddress,
                orden.Notes ?? string.Empty,
                orden.OrderItems?.Select(oi => new OrderModel.OrderItemResponse(
                    oi.ProductId,
                    oi.Product?.Name ?? "Producto no disponible",
                    oi.UnitPrice,
                    oi.Quantity,
                    oi.SubTotal
                ))?.ToList() ?? new List<OrderModel.OrderItemResponse>(),
                orden.Status.ToString(),
                orden.TotalAmount
            );
        }

        /* ACTUALIZAR ESTADO */
        public async Task<OrderModel.OrderDetailedResponse?> UpdateOrderStatus(Guid orderId, OrderStatus newStatus)
        {
            // ✅ CORREGIDO: Quitamos "Customer" del Include
            var order = await _repository.GetById<Order>(orderId, "OrderItems.Product");

            if (order == null) throw new EntityNotFoundException($"Orden con ID {orderId} no encontrada");

            if (!IsValidStatusTransition(order.Status, newStatus))
            {
                throw new InvalidOperationException($"Transición no permitida de {order.Status} a {newStatus}");
            }

            order.Status = newStatus;
            await _repository.Update(order);

            // Buscamos el nombre del usuario (opcional, si quieres mostrarlo en la respuesta)
            var user = await _userManager.FindByIdAsync(order.UserId);
            var nombreUsuario = user != null ? user.UserName : "Desconocido";

            return new OrderModel.OrderDetailedResponse(
                order.Id,
                order.UserId,
                nombreUsuario, // Usamos el nombre real
                order.Date,
                order.ShippingAddress,
                order.BillingAddress,
                order.Notes ?? string.Empty,
                order.OrderItems?.Select(oi => new OrderModel.OrderItemResponse(
                    oi.ProductId,
                    oi.Product?.Name ?? "Producto no disponible",
                    oi.UnitPrice,
                    oi.Quantity,
                    oi.SubTotal
                ))?.ToList() ?? new List<OrderModel.OrderItemResponse>(),
                order.Status.ToString(),
                order.TotalAmount
            );
        }

        private bool IsValidStatusTransition(OrderStatus current, OrderStatus newStatus)
        {
            switch (current)
            {
                case OrderStatus.PENDING: return newStatus == OrderStatus.PROCESSING || newStatus == OrderStatus.CANCELLED;
                case OrderStatus.PROCESSING: return newStatus == OrderStatus.SHIPPED || newStatus == OrderStatus.CANCELLED;
                case OrderStatus.SHIPPED: return newStatus == OrderStatus.DELIVERED;
                case OrderStatus.DELIVERED:
                case OrderStatus.CANCELLED: return false;
                default: throw new ArgumentOutOfRangeException(nameof(current));
            }
        }

        /* GET ALL ORDERS */
        public async Task<List<OrderModel.OrderDetailedResponse>> GetAllOrders()
        {
            // ✅ CORREGIDO: Solo Products
            var orders = await _repository.GetAll<Order>("OrderItems.Product");

            var userIds = orders.Select(o => o.UserId).Distinct().ToList();
            var users = _userManager.Users.Where(u => userIds.Contains(u.Id)).ToList();

            return orders.Select(order =>
            {
                var user = users.FirstOrDefault(u => u.Id == order.UserId);
                return new OrderModel.OrderDetailedResponse(
                    order.Id,
                    order.UserId,
                    user?.UserName ?? "UsuarioDesconocido",
                    order.Date,
                    order.ShippingAddress,
                    order.BillingAddress,
                    order.Notes ?? string.Empty,
                    order.OrderItems?.Select(oi => new OrderModel.OrderItemResponse(
                        oi.ProductId,
                        oi.Product?.Name ?? "Producto no disponible",
                        oi.UnitPrice,
                        oi.Quantity,
                        oi.SubTotal
                    ))?.ToList() ?? new List<OrderModel.OrderItemResponse>(),
                    order.Status.ToString(),
                    order.TotalAmount
                );
            }).ToList();
        }

        /* GET ORDERS (PAGINATED & FILTERED) */
        public async Task<OrderModel.ResponsePagination> GetOrders(OrderModel.FilterOrder request)
        {
            _logger.LogInformation("Iniciando GetOrders con filtros");

            OrderStatus? statusFilter = null;
            if (!string.IsNullOrEmpty(request.Status) && request.Status.ToLower() != "all")
            {
                if (Enum.TryParse<OrderStatus>(request.Status, true, out var parsedStatus))
                {
                    statusFilter = parsedStatus;
                }
            }

            // 1. TRAER ÓRDENES FILTRADAS
            var filteredOrders = await _repository.GetFiltered<Order>(o =>
                (statusFilter == null || o.Status == statusFilter)
            // Nota: Búsqueda por nombre de usuario queda pendiente (requiere lógica compleja)
            );

            if (filteredOrders is null || !filteredOrders.Any())
            {
                return new OrderModel.ResponsePagination(new List<OrderModel.OrderResponseEasy>(), 0);
            }

            // 2. APLICAR PAGINACIÓN PRIMERO (Para no buscar usuarios de órdenes que no vamos a mostrar)
            var pagedOrders = filteredOrders
                .OrderByDescending(o => o.Date)
                .Skip(((request.PageNumber ?? 1) - 1) * (request.PageSize ?? 10))
                .Take(request.PageSize ?? 10)
                .ToList(); // Ejecutamos la consulta aquí para tener la lista en memoria

            // 3. OBTENER LOS USUARIOS DE ESTA PÁGINA (Truco de optimización)
            // Sacamos solo los IDs únicos de las 10 órdenes que vamos a mostrar
            var userIds = pagedOrders.Select(o => o.UserId).Distinct().ToList();

            // Buscamos esos usuarios en Identity (1 sola consulta rápida)
            var users = _userManager.Users
                .Where(u => userIds.Contains(u.Id))
                .ToList();

            // 4. MAPEO FINAL (Cruzamos los datos)
            var ordersMapped = pagedOrders.Select(order =>
            {
                // Buscamos el usuario en la lista que acabamos de traer
                var user = users.FirstOrDefault(u => u.Id == order.UserId);

                return new OrderModel.OrderResponseEasy(
                    order.Id,
                    user?.UserName ?? "Usuario Desconocido", // ✅ AQUI PONEMOS EL NOMBRE REAL
                    order.Date,
                    order.Status.ToString(),
                    order.TotalAmount
                );
            }).ToList();

            // Retornamos la lista mapeada y el total de la consulta original para el paginador
            return new OrderModel.ResponsePagination(ordersMapped, filteredOrders.Count());
        }
    }
}