namespace ProductManagementApi.DTOs.V2
{
    public class ProductListV2ResponseDto
    {
        public List<ProductV2ResponseDto> Data { get; set; } = [];

        public PaginationV2Dto Pagination { get; set; } = new();
    }

    public class PaginationV2Dto
    {
        public int CurrentPage { get; set; }

        public int PageSize { get; set; }

        public int TotalRecords { get; set; }

        public int TotalPages { get; set; }
    }
}