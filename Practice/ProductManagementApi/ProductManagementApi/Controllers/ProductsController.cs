using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductManagementApi.DTOs;
using ProductManagementApi.Exceptions;
using ProductManagementApi.Services;

namespace ProductManagementApi.Controllers
{
    [Authorize]
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class ProductsController : ControllerBase
    {

        private readonly IProductService _productService; //Inject service instead of AppDbContext      

        private readonly ILogger<ProductsController> _logger;  //Logging service


        // constructor dependency injection
        public ProductsController(IProductService productService,
            ILogger<ProductsController> logger)
        {
            _productService = productService;
            _logger = logger;
        }


        [HttpGet]
        public async Task<ActionResult<ProductListResponseDto>> GetAll(
            [FromQuery] string? search,
            [FromQuery] string? sortBy,
            [FromQuery] bool descending = false,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            CancellationToken cancellationToken = default) //here controller receives cancellationtoken after Browser or API client sends GET request
        {
            
            var response = await _productService.GetAllAsync(
                search, sortBy, descending, page, pageSize,cancellationToken);

            return Ok(response);
        }



        [HttpGet("{id:int}")]  // -> /api/v1/Products/id
        public async Task<ActionResult<ProductResponseDto>> GetById(
            int id,
            CancellationToken cancellationToken)
        {
            var product = await _productService.GetByIdAsync(id, cancellationToken); //comunicate with service instead of directly to dbcontext

            if (product is null)
            {
                //Creating consistent 404 response
                return Problem(
                    detail: $"Product with ID {id} was not found",
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Product Not Found"
                    );
            }

            return Ok(_productService.ToResponseDto(product));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]  //api/v1/products
        public async Task<ActionResult<ProductResponseDto>> Create(
            CreateProductDto dto,
            CancellationToken cancellationToken)
        {
            try
            {
                var response = await _productService.CreateAsync(dto, cancellationToken);

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = response.Id },
                    response
                );

            }
            catch (DuplicateProductNameException ex)
            {
                return Problem(
                    detail: ex.Message,
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Duplicate Product Name"
                    );
            }
        }

        [Authorize(Policy = "CanManagePrices")]  //Policy to Update price by Admin
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(
            int id,
            UpdateProductDto dto,
            CancellationToken cancellationToken)
        {
            try
            {
                var updated = await _productService.UpdateAsync(id, dto, cancellationToken);

                if (!updated)
                {
                    return Problem(
                        detail: $"Product with ID {id} was not found.",
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Product Not Found");
                }

                return NoContent();
            }
            catch (DuplicateProductNameException ex) 
            {
                return Problem(
                    detail: ex.Message,
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Duplicate Product Name"
                    );
            }
                
                
        }

        [Authorize(Policy = "RequireAdmin")] //Apply Authorization Policy
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var deleted = await _productService.DeleteAsync(id, cancellationToken);

            if (!deleted)
            {
                return Problem(
                    detail: $"Product with ID {id} was not found.",
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Product Not Found");
            }

            _logger.LogInformation(
                "Product {ProductId} was deleted successfully.",
                id);

            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [HttpPatch("{id:int}")]
        public async Task<IActionResult> Patch(
            int id,
            PatchProductDto dto,
            CancellationToken cancellationToken)
        {

            try
            {
                var updated = await _productService.PatchAsync(id, dto, cancellationToken);

                if (!updated)
                {
                    return Problem(
                        detail: $"Product with ID {id} was not found.",
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Product Not Found");
                }

                return NoContent();
            }
            catch (DuplicateProductNameException ex)
            {
                return Problem(
                    detail: ex.Message,
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Duplicate Product Name"
                    );
            }
        }

    }
}
