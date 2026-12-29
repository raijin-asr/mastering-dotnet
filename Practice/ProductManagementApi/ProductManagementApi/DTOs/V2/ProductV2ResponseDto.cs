namespace ProductManagementApi.DTOs.V2
{
    public class ProductV2ResponseDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public int AvailableStock { get; set; }
    }
}