namespace GrpcProductService.Models
{
    public class Product
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Description { get; set; }
        public decimal Price { get; set; }
        public DateTime Created {  get; set; } = DateTime.UtcNow;
        public DateTime Updated { get; set; }
        public string Tags { get; set; } = "Default";
    }
}
