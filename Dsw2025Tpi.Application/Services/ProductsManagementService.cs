using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dsw2025Tpi.Application.Dtos;
using Dsw2025Tpi.Application.Exceptions;
using Dsw2025Tpi.Domain.Interfaces;
using Dsw2025Tpi.Domain.Entities;
using Azure.Core;
using Microsoft.Extensions.Logging;

namespace Dsw2025Tpi.Application.Services
{
    public class ProductsManagementService
    {
        private readonly ILogger<ProductsManagementService> _logger;
        private readonly IRepository _repository;


        public ProductsManagementService(IRepository repository, ILogger<ProductsManagementService> logger)
        {
            _repository = repository;
            _logger = logger; // <--- ASIGNAMOS EL VALOR
        }

        public async Task<ProductModel.Response?> GetProductById(Guid id)
        {
            var product = await _repository.GetById<Product>(id);
            return product != null ?
                new ProductModel.Response(product.Id, product.Sku, product.InternalCode, product.Name, product.Description,
                product.CurrentUnitPrice, product.StockQuantity, product.IsActive) : null;
;
        }

       /* public async Task<IEnumerable<ProductModel.Response>?> GetProducts()
        {
            return (await _repository
                .GetFiltered<Product>(p => p.IsActive))?
                .Select(p => new ProductModel.Response(p.Id, p.Sku,p.InternalCode, p.Name, p.Description,
                p.CurrentUnitPrice, p.StockQuantity));
        }*/

        /*Para agregar un nuevo producto*/
        public async Task<ProductModel.Response> AddProduct(ProductModel.Request request)
        {
            if (string.IsNullOrWhiteSpace(request.Sku) ||
                string.IsNullOrWhiteSpace(request.InternalCode) ||
                string.IsNullOrWhiteSpace(request.Name) ||
                request.CurrentUnitPrice <= 0 ||
                request.StockQuantity < 0)
            {
                throw new ArgumentException("Uno o más valores del producto son inválidos.");
            }

            var exist = await _repository.First<Product>(p => p.Sku == request.Sku);
            if (exist != null) throw new DuplicatedEntityException($"Ya existe un producto con el Sku {request.Sku}");
            var product = new Product(request.Sku,request.InternalCode, request.Name,request.Description, request.CurrentUnitPrice, request.StockQuantity); //creo el producto
            await _repository.Add(product);
            return new ProductModel.Response(product.Id, product.Sku, product.InternalCode, product.Name, product.Description, product.CurrentUnitPrice, product.StockQuantity, product.IsActive);
        }

        /*modificar un producto*/
        public async Task<ProductModel.Response> UpdateProduct(Guid id, ProductModel.UpdateRequest request)
        {
            
            if (request == null)
                throw new ArgumentException("La solicitud de actualización no puede ser nula");

            // Obtener producto existente
            var existingProduct = await _repository.GetById<Product>(id);
            if (existingProduct == null)
                throw new EntityNotFoundException($"Producto con ID {id} no encontrado");

            if (string.IsNullOrWhiteSpace(request.Sku) ||
                string.IsNullOrWhiteSpace(request.InternalCode) ||
                string.IsNullOrWhiteSpace(request.Name) ||
                request.CurrentUnitPrice <= 0 ||
                request.StockQuantity < 0)
            {
                throw new ArgumentException("Uno o más valores del producto no son validos.");
            }

            // Validar unicidad de SKU (excluyendo este producto)
            var exist = await _repository.First<Product>(p => p.Sku == request.Sku && p.Id != id);
            if (exist != null) throw new DuplicatedEntityException($"Ya existe un producto con el Sku {request.Sku}");

            // Actualizar propiedades
            existingProduct.Sku = request.Sku;
            existingProduct.InternalCode = request.InternalCode;
            existingProduct.Name = request.Name;
            existingProduct.Description = request.Description;
            existingProduct.CurrentUnitPrice = request.CurrentUnitPrice;
            existingProduct.StockQuantity = request.StockQuantity;

            // Guardar cambios
            var updatedProduct = await _repository.Update(existingProduct);

            // Retornar respuesta
            return new ProductModel.Response(
                updatedProduct.Id,
                updatedProduct.Sku,
                updatedProduct.InternalCode,
                updatedProduct.Name,
                updatedProduct.Description,
                updatedProduct.CurrentUnitPrice,
                updatedProduct.StockQuantity,
                updatedProduct.IsActive
            );
        }

        /*Inhabilitar un producto*/
        public async Task<ProductModel.Response> UpdateProductStatus(Guid id, bool isActive)
        {
            var product = await _repository.GetById<Product>(id);
            if (product == null)
                throw new EntityNotFoundException($"Producto con ID {id} no encontrado");

            product.IsActive = isActive;
            var updatedProduct = await _repository.Update(product);

            return new ProductModel.Response(
                updatedProduct.Id,
                updatedProduct.Sku,
                updatedProduct.InternalCode,
                updatedProduct.Name,
                updatedProduct.Description,
                updatedProduct.CurrentUnitPrice,
                updatedProduct.StockQuantity,
                updatedProduct.IsActive
            );
        }

        public async Task<ProductModel.ResponsePagination?> GetProducts(ProductModel.FilterProduct request)
        {
            var isActive = request.Status == "enabled"
                ? (bool?) true
                : request.Status == "disabled"
                    ? (bool?)false
                    : null;
            _logger.LogInformation("Consulta de productos");
            var activeProducts = await _repository.GetFiltered<Product>(p => (

                (isActive == null || p.IsActive == isActive)
                && string.IsNullOrEmpty(request.Search) || p.Name.Contains(request.Search))
                );
            if (activeProducts is null || !activeProducts.Any())
                throw new NoContentException("No Products were found");

            var products = activeProducts.Select(p => new ProductModel.Response(
                    p.Id,
                    p.Sku,
                    p.InternalCode,
                    p.Name,
                    p.Description,
                    p.CurrentUnitPrice,
                    p.StockQuantity,
                    p.IsActive))
                .OrderBy(p => p.Sku)
                .Skip((request.PageNumber - 1) * request.PageSize ?? 0)
                .Take(request.PageSize ?? activeProducts.Count());

            return new ProductModel.ResponsePagination(products.ToList(), activeProducts.Count());

        }

    }
}
