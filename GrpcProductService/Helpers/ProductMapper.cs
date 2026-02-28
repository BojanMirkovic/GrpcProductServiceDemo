using Google.Protobuf.WellKnownTypes;
using GrpcProductService.Protos;

namespace GrpcProductService.Helpers
{
    public static class ProductMapper
    {
        public static Models.Product ToEntity(CreateProductRequest request)
        {
            return new Models.Product
            {
                Id = Guid.NewGuid(),
                Name = request.Name,
                Description = request.Description,
                Price = request.Price / 100m,// convert cents to decimal
                Created = DateTime.UtcNow
            };
        }

        public static ProductModel ToProto(Models.Product product)
        {
            return new ProductModel
            {
                Id = product.Id.ToString(),
                Name = product.Name,
                Description = product.Description,
                Price = (long)(product.Price * 100),// convert decimal to cents
                CreatedAt = Timestamp.FromDateTime(product.Created.ToUniversalTime())
            };
        }
    }
}
