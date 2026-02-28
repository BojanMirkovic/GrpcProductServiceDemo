using GrpcProductService.Data;
using GrpcProductService.Protos;
using Grpc.Core;
using GrpcProductService.Helpers;
using System.Runtime.CompilerServices;
using Microsoft.Identity.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.HttpOverrides;
using Google.Protobuf.WellKnownTypes;

namespace GrpcProductService.Services
{
    public class ProductsService(ILogger<ProductsService> logger, AppDbContext dbContext) : Product.ProductBase
    {
        public override async Task<ProductModel> CreateProduct(CreateProductRequest request, ServerCallContext context)
        {
            if (request == null)
            { throw new RpcException(new Status(StatusCode.InvalidArgument, "Request cannot be null")); }

            if (string.IsNullOrWhiteSpace(request.Name))
            { throw new RpcException(new Status(StatusCode.InvalidArgument, "Product name cannot be empty")); }

            if (string.IsNullOrWhiteSpace(request.Description))
            { throw new RpcException(new Status(StatusCode.InvalidArgument, "Product description cannot be empty")); }

            var product = ProductMapper.ToEntity(request);

            await dbContext.Products.AddAsync(product);
            await dbContext.SaveChangesAsync();

            var response = ProductMapper.ToProto(product);

            return response;
        }

        public override async Task<ProductModel> GetProduct(GetProductRequest request, ServerCallContext context)
        {
            if (string.IsNullOrWhiteSpace(request.Id))
            { throw new RpcException(new Status(StatusCode.InvalidArgument, "Request must have Id")); }

            if (!Guid.TryParse(request.Id, out var productId))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid product Id format"));
            }

            var product = await dbContext.Products
                         .AsNoTracking()
                         .FirstOrDefaultAsync(p => p.Id == productId, context.CancellationToken);

            if (product == null)
            { throw new RpcException(new Status(StatusCode.NotFound, $"Product with Id:{request.Id} has not been found in the system")); }

            var response = ProductMapper.ToProto(product);
            return response;
        }

        public override async Task GetAllProducts(GetAllProductsRequest request, IServerStreamWriter<ProductModel> responseStream, ServerCallContext context)
        {
            var queryProducts = dbContext.Products
                        .AsNoTracking()
                        .OrderBy(p => p.Created)
                        .AsAsyncEnumerable()
                        .WithCancellation(context.CancellationToken);

            await foreach (var product in queryProducts)                                      
            {
                await responseStream.WriteAsync(ProductMapper.ToProto(product));
            }
        }

        public override async Task<GetAllProductsPaginationResponse> GetAllProductsPagination(
                                                                     GetAllProductsPaginationRequest request,
                                                                     ServerCallContext context)
        {
            if (request.PageNumber <= 0)
                throw new RpcException(new Status(StatusCode.InvalidArgument, "PageNumber must be greater than zero"));

            if (request.PageSize <= 0 || request.PageSize > 100)
                throw new RpcException(new Status(StatusCode.InvalidArgument, "PageSize must be between 1 and 100"));

            var totalItems = await dbContext.Products
                .CountAsync(context.CancellationToken);

            var products = await dbContext.Products
                .AsNoTracking()
                .OrderBy(p => p.Created)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync(context.CancellationToken);

            var response = new GetAllProductsPaginationResponse
            {
                TotalCount = totalItems,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize
            };

            response.Products.AddRange(products.Select(ProductMapper.ToProto));

            return response;
        }

        public override async Task<ProductModel> UpdateProduct(UpdateProductRequest request, ServerCallContext context)
        {
            if (request == null)
            { throw new RpcException(new Status(StatusCode.InvalidArgument, "Request cannot be null")); }
            if (string.IsNullOrWhiteSpace(request.Id))
            { throw new RpcException(new Status(StatusCode.InvalidArgument, "Request must have Id")); }

            var product = await dbContext.Products.FirstOrDefaultAsync(p => p.Id.ToString() == request.Id);
            if (product == null)
            { throw new RpcException(new Status(StatusCode.NotFound, $"Product with Id:{request.Id} has not been found in the system")); }

            // Update fields
            product.Name = request.Name ?? product.Name;
            product.Description = request.Description ?? product.Description;
            product.Price = request.Price > 0 ? request.Price / 100m : product.Price; // Convert cents to decimal
            product.Updated = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();

            var response = ProductMapper.ToProto(product);

            return response;
        }

        public override async Task<Empty> DeleteProduct(DeleteProductRequest request, ServerCallContext context)
        {
            if (string.IsNullOrWhiteSpace(request.Id))
            { throw new RpcException(new Status(StatusCode.InvalidArgument, "Request must have Id")); }

            var product = await dbContext.Products.FirstOrDefaultAsync(p => p.Id.ToString() == request.Id);

            if (product == null) {
                throw new RpcException(new Status(StatusCode.NotFound, $"Product with Id:{request.Id} has not been found in the system"));
            }

             dbContext.Products.Remove(product);
             await dbContext.SaveChangesAsync();

            return new Empty();
        }
    }
}
