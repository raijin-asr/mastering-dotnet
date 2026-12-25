using Microsoft.AspNetCore.Mvc;
using ProductManagementApi.DTOs;
using ProductManagementApi.Models;

namespace ProductManagementApi.Services;

public interface IProductService
{
    ProductResponseDto ToResponseDto(Product product);

    #region HTTP Methods
    Task<ProductListResponseDto> GetAllAsync(
    string? search, string? sortBy, bool descending, int page
        , int pageSize, CancellationToken cancellationToken = default);

    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ProductResponseDto> CreateAsync(CreateProductDto dto, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(int id, UpdateProductDto dto, CancellationToken cancellationToken = default);
    Task<bool> PatchAsync(int id, PatchProductDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);

    #endregion

}