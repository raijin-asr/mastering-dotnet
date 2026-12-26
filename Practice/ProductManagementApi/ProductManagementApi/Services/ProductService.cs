using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ProductManagementApi.Data;
using ProductManagementApi.DTOs;
using ProductManagementApi.Exceptions;
using ProductManagementApi.Models;
using System;

namespace ProductManagementApi.Services;

public class ProductService : IProductService
{
    private readonly AppDbContext _context;
    private readonly ILogger<ProductService> _logger;  //Logging service

    public ProductService(AppDbContext context, ILogger<ProductService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public ProductResponseDto ToResponseDto(Product product)
    {
        return new ProductResponseDto
        {
            Id = product.Id,
            ProductName = product.ProductName,
            Price = product.Price,
            StockLevel = product.StockLevel
        };
    }

    #region HTTP methods
    public async Task<ProductListResponseDto> GetAllAsync(
        string? search, string? sortBy, bool descending, int page,
        int pageSize, CancellationToken cancellationToken = default) //then Service passes cancellationToke to EF Core
    {
        // 1. Start building the database query
        var query = _context.Products
            .AsNoTracking(); //here apply no tracking for this read only query 
            //.AsQueryable();  //this AsQueryable can be removed as DbSet already supports query composition

        // 2. Search
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p =>
                p.ProductName.ToLower().Contains(search.ToLower()));
        }

        // 3. Validate pagination values
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var totalCount = await query.CountAsync(cancellationToken);

        // 4. Sorting
        var sort = sortBy?.ToLowerInvariant();

        List<ProductResponseDto> products;

        if (sort == "price")
        {
            // SQLite decimal sorting workaround
            var matchingProducts = await query
                .Select(p => new ProductResponseDto  //here use Projection Select for query optimization and only needed columns
                {
                    Id = p.Id,
                    ProductName = p.ProductName,
                    Price = p.Price,
                    StockLevel = p.StockLevel
                })
                 .ToListAsync(cancellationToken);

            var sortedProducts = descending
                ? matchingProducts
                    .OrderByDescending(p => p.Price)
                    .ThenBy(p => p.Id)
                : matchingProducts
                    .OrderBy(p => p.Price)
                    .ThenBy(p => p.Id);

            // 5. Pagination after sorting
            products = sortedProducts
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }
        else
        {
            query = (sort, descending) switch
            {
                ("productname", false) => query.OrderBy(p => p.ProductName),
                ("productname", true) => query.OrderByDescending(p => p.ProductName),
                ("stocklevel", false) => query.OrderBy(p => p.StockLevel),
                ("stocklevel", true) => query.OrderByDescending(p => p.StockLevel),
                (_, false) => query.OrderBy(p => p.Id),
                (_, true) => query.OrderByDescending(p => p.Id)
            };

            // Projection and Pagination in database
            products = await query  //this query retrieves products from database and track them by default but no modifying them only reading, so tracking them is not required.
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new ProductResponseDto
                {
                    Id = p.Id,
                    ProductName = p.ProductName,
                    Price = p.Price,
                    StockLevel = p.StockLevel
                })
                .ToListAsync(cancellationToken);
        }

        // 6. Build response
        return new ProductListResponseDto
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(
                totalCount / (double)pageSize),
            Items = products
        };
    }

    public async Task<Product?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) //then Service passes cancellationToke to EF Core from Controller
    {
        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(  //it observes cancellation during database operation but no rollback of transaction already commmited, only cancel HTTP request
                p => p.Id == id  //so Propogating cencellation happens as each layer passes same toke to next layer  one by one
                ,cancellationToken);

        if (product is null)
        {
            _logger.LogWarning(
                "Product with ID {ProductId} was not found.",
                id);
        }

        return product;
    }

    public async Task<ProductResponseDto> CreateAsync(
        CreateProductDto dto,
        CancellationToken cancellationToken = default)
    {
        var nameExists = await _context.Products
                .AnyAsync(
                    p => p.ProductName.ToLower() == dto.ProductName.ToLower(),
                    cancellationToken);

        //Since service knows product name is duplicated checked, so no need to check HTTP status code 409 
        if (nameExists)
        {
            throw new DuplicateProductNameException();
        }

        var product = new Product
        {
            ProductName = dto.ProductName,
            Price = dto.Price,
            StockLevel = dto.StockLevel
        };

        _context.Products.Add(product);

        // Datebase level Exception Handling with helper method for duplicate
        try
        {
            await _context.SaveChangesAsync(cancellationToken);

            //Structured informational Log
            _logger.LogInformation(
            "Product {ProductId} with name {ProductName} was created.",
            product.Id,
            product.ProductName);

        }
        catch (DbUpdateException ex)
            when (IsUniqueConstraintViolation(ex))
        {
            throw new DuplicateProductNameException();
        }

        return ToResponseDto(product);

   
    }

    public async Task<bool> UpdateAsync(
        int id,
        UpdateProductDto dto,
        CancellationToken cancellationToken = default)
    {
        var product = await _context.Products.FindAsync(
            new object?[] { id },  //here ID provided in array as FindAsync supports array of key
            cancellationToken);

        if (product is null) return false;

        var nameExists = await _context.Products
                .AnyAsync(p =>
                    p.Id != id &&
                        p.ProductName.ToLower() == dto.ProductName.ToLower(),
                    cancellationToken);

        if (nameExists)
        {
            throw new DuplicateProductNameException();
        }

        //Update Product Properties
        product.ProductName = dto.ProductName;
        product.Price = dto.Price;
        product.StockLevel = dto.StockLevel;

        //Save changes and handle database constraint
        try
        {
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Product {ProductId} was updated successfully.",
                product.Id);
        }
        catch (DbUpdateException ex)
            when (IsUniqueConstraintViolation(ex))
        {
            throw new DuplicateProductNameException();
        }

        return true;
    }

    public async Task<bool> PatchAsync(
        int id,
        PatchProductDto dto,
        CancellationToken cancellationToken = default)
    {
        var product = await _context.Products.FindAsync(
            new object?[] { id },
            cancellationToken);

        if (product is null) return false;
        
        if (dto.ProductName is not null)
        {
            var nameExists = await _context.Products
                .AnyAsync(p =>
                    p.Id != id &&
                        p.ProductName.ToLower() == dto.ProductName.ToLower(),
                        cancellationToken);

            if (nameExists)
            {
                throw new DuplicateProductNameException();
            }

            product.ProductName = dto.ProductName;
        }

        if (dto.Price.HasValue)
        {
            product.Price = dto.Price.Value;
        }

        if (dto.StockLevel.HasValue)
        {
            product.StockLevel = dto.StockLevel.Value;
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(
                "Product {ProductId} was partially updated successfully.",
                product.Id);
        }
        catch (DbUpdateException ex)
            when (IsUniqueConstraintViolation(ex))
        {
            throw new DuplicateProductNameException();
        }

         return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products.FindAsync(
            new object?[] { id },
            cancellationToken);

        if (product is null) return false;

        _context.Products.Remove(product);

        await _context.SaveChangesAsync(cancellationToken);
        
        _logger.LogInformation(
            "Product {ProductId} was deleted successfully.",
            product.Id);

        return true;
    }


    #endregion

    // Handle database unique-constraint exceptions
    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is SqliteException sqliteException
            && sqliteException.SqliteExtendedErrorCode == 2067;
    }
}