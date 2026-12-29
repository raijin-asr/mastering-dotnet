using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductManagementApi.DTOs.V2;
using ProductManagementApi.Services;

namespace ProductManagementApi.Controllers
{
    [ApiController]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/Products")]
    [Authorize]
    public class ProductsV2Controller : ControllerBase
    {
        private readonly IProductService _productService;

        public ProductsV2Controller(IProductService productService)
        {
            _productService = productService;
        }

        [HttpGet]
        public async Task<ActionResult<ProductListV2ResponseDto>> GetAll(
            string? search,
            string? sortBy,
            bool descending = false,
            int page = 1,
            int pageSize = 5,
            CancellationToken cancellationToken = default)
        {
            var result = await _productService.GetAllAsync(
                search,
                sortBy,
                descending,
                page,
                pageSize,
                cancellationToken);

            var response = new ProductListV2ResponseDto
            {
                Data = result.Items.Select(p => new ProductV2ResponseDto
                {
                    Id = p.Id,
                    Name = p.ProductName,
                    Price = p.Price,
                    AvailableStock = p.StockLevel
                }).ToList(),

                Pagination = new PaginationV2Dto
                {
                    CurrentPage = result.Page,
                    PageSize = result.PageSize,
                    TotalRecords = result.TotalCount,
                    TotalPages = result.TotalPages
                }
            };

            return Ok(response);
        }
    }
}