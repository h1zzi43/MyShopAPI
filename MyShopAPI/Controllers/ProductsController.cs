using Microsoft.AspNetCore.Mvc;
using MyShopAPI.DTOs;
using MyShopAPI.Models;
using MyShopAPI.Repositories;

namespace MyShopAPI.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ProductsController(
    IUnitOfWork unitOfWork,
    ILogger<ProductsController> logger) : ControllerBase
{
    private readonly IRepository<Product> _productRepository = unitOfWork.Repository<Product>();
    private readonly IRepository<Category> _categoryRepository = unitOfWork.Repository<Category>();

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetProducts()
    {
        logger.LogInformation("Getting all products");

        var products = await _productRepository.GetAllAsync();
        var productDtos = new List<ProductDto>();

        foreach (var product in products)
        {
            var category = await _categoryRepository.GetByIdAsync(product.CategoryId);
            productDtos.Add(new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                StockQuantity = product.StockQuantity,
                CategoryId = product.CategoryId,
                CategoryName = category?.Name
            });
        }

        return Ok(productDtos);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProductDto>> GetProduct(int id)
    {
        logger.LogInformation("Getting product with ID: {ProductId}", id);

        var product = await _productRepository.GetByIdAsync(id);
        if (product == null)
        {
            logger.LogWarning("Product with ID {ProductId} not found", id);
            return NotFound();
        }

        var category = await _categoryRepository.GetByIdAsync(product.CategoryId);
        var productDto = new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            CategoryId = product.CategoryId,
            CategoryName = category?.Name
        };

        return Ok(productDto);
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> CreateProduct(CreateProductDto createDto)
    {
        logger.LogInformation("Creating new product: {ProductName}", createDto.Name);

        var category = await _categoryRepository.GetByIdAsync(createDto.CategoryId);
        if (category == null)
        {
            logger.LogWarning("Category with ID {CategoryId} not found", createDto.CategoryId);
            return BadRequest("Category not found");
        }

        var product = new Product
        {
            Name = createDto.Name,
            Description = createDto.Description,
            Price = createDto.Price,
            StockQuantity = createDto.StockQuantity,
            CategoryId = createDto.CategoryId,
            CreatedAt = DateTime.UtcNow
        };

        await _productRepository.AddAsync(product);
        await unitOfWork.CompleteAsync();

        logger.LogInformation("Product created with ID: {ProductId}", product.Id);

        var productDto = new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            CategoryId = product.CategoryId,
            CategoryName = category.Name
        };

        return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, productDto);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProduct(int id, UpdateProductDto updateDto)
    {
        logger.LogInformation("Updating product with ID: {ProductId}", id);

        var product = await _productRepository.GetByIdAsync(id);
        if (product == null)
        {
            logger.LogWarning("Product with ID {ProductId} not found for update", id);
            return NotFound();
        }

        if (!string.IsNullOrWhiteSpace(updateDto.Name))
            product.Name = updateDto.Name;

        if (updateDto.Description != null)
            product.Description = updateDto.Description;

        if (updateDto.Price.HasValue)
            product.Price = updateDto.Price.Value;

        if (updateDto.StockQuantity.HasValue)
            product.StockQuantity = updateDto.StockQuantity.Value;

        if (updateDto.CategoryId.HasValue)
        {
            var category = await _categoryRepository.GetByIdAsync(updateDto.CategoryId.Value);
            if (category == null)
            {
                logger.LogWarning("Category with ID {CategoryId} not found", updateDto.CategoryId.Value);
                return BadRequest("Category not found");
            }
            product.CategoryId = updateDto.CategoryId.Value;
        }

        product.UpdatedAt = DateTime.UtcNow;
        _productRepository.Update(product);
        await unitOfWork.CompleteAsync();

        logger.LogInformation("Product with ID {ProductId} updated successfully", id);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        logger.LogInformation("Deleting product with ID: {ProductId}", id);

        var product = await _productRepository.GetByIdAsync(id);
        if (product == null)
        {
            logger.LogWarning("Product with ID {ProductId} not found for deletion", id);
            return NotFound();
        }

        _productRepository.Remove(product);
        await unitOfWork.CompleteAsync();

        logger.LogInformation("Product with ID {ProductId} deleted successfully", id);
        return NoContent();
    }
}