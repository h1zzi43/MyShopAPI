using Microsoft.AspNetCore.Mvc;
using MyShopAPI.DTOs;
using MyShopAPI.Models;
using MyShopAPI.Repositories;

namespace MyShopAPI.Controllers;

[Route("api/[controller]")]
[ApiController]
public class CategoriesController(
    IUnitOfWork unitOfWork, 
    ILogger<CategoriesController> logger) : ControllerBase
{
    private readonly IRepository<Category> _categoryRepository = unitOfWork.Repository<Category>();
    private readonly IRepository<Product> _productRepository = unitOfWork.Repository<Product>();

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoryDto>>> GetCategories()
    {
        logger.LogInformation("Getting all categories");

        var categories = await _categoryRepository.GetAllAsync();
        var categoryDtos = new List<CategoryDto>();

        foreach (var category in categories)
        {
            var productsCount = await _productRepository.CountAsync(p => p.CategoryId == category.Id);
            categoryDtos.Add(new CategoryDto
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                ProductsCount = productsCount
            });
        }

        return Ok(categoryDtos);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CategoryDto>> GetCategory(int id)
    {
        logger.LogInformation("Getting category with ID: {CategoryId}", id);

        var category = await _categoryRepository.GetByIdAsync(id);
        if (category == null)
        {
            logger.LogWarning("Category with ID {CategoryId} not found", id);
            return NotFound();
        }

        var productsCount = await _productRepository.CountAsync(p => p.CategoryId == category.Id);
        var categoryDto = new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            ProductsCount = productsCount
        };

        return Ok(categoryDto);
    }

    [HttpPost]
    public async Task<ActionResult<CategoryDto>> CreateCategory(CreateCategoryDto createDto)
    {
        logger.LogInformation("Creating new category: {CategoryName}", createDto.Name);

        var existingCategory = await _categoryRepository
            .SingleOrDefaultAsync(c => c.Name.ToLower() == createDto.Name.ToLower());

        if (existingCategory != null)
        {
            logger.LogWarning("Category with name {CategoryName} already exists", createDto.Name);
            return BadRequest("Category with this name already exists");
        }

        var category = new Category
        {
            Name = createDto.Name,
            Description = createDto.Description,
            CreatedAt = DateTime.UtcNow
        };

        await _categoryRepository.AddAsync(category);
        await unitOfWork.CompleteAsync();

        logger.LogInformation("Category created with ID: {CategoryId}", category.Id);

        return CreatedAtAction(nameof(GetCategory), new { id = category.Id }, category);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateCategory(int id, UpdateCategoryDto updateDto)
    {
        logger.LogInformation("Updating category with ID: {CategoryId}", id);

        var category = await _categoryRepository.GetByIdAsync(id);
        if (category == null)
        {
            logger.LogWarning("Category with ID {CategoryId} not found for update", id);
            return NotFound();
        }

        if (!string.IsNullOrWhiteSpace(updateDto.Name))
        {
            var existingCategory = await _categoryRepository
                .SingleOrDefaultAsync(c => c.Name.ToLower() == updateDto.Name.ToLower() && c.Id != id);

            if (existingCategory != null)
            {
                logger.LogWarning("Category with name {CategoryName} already exists", updateDto.Name);
                return BadRequest("Category with this name already exists");
            }

            category.Name = updateDto.Name;
        }

        if (updateDto.Description != null)
            category.Description = updateDto.Description;

        _categoryRepository.Update(category);
        await unitOfWork.CompleteAsync();

        logger.LogInformation("Category with ID {CategoryId} updated successfully", id);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        logger.LogInformation("Deleting category with ID: {CategoryId}", id);

        var category = await _categoryRepository.GetByIdAsync(id);
        if (category == null)
        {
            logger.LogWarning("Category with ID {CategoryId} not found for deletion", id);
            return NotFound();
        }

        var hasProducts = await _productRepository.AnyAsync(p => p.CategoryId == id);
        if (hasProducts)
        {
            logger.LogWarning("Cannot delete category with ID {CategoryId} because it has products", id);
            return BadRequest("Cannot delete category with products");
        }

        _categoryRepository.Remove(category);
        await unitOfWork.CompleteAsync();

        logger.LogInformation("Category with ID {CategoryId} deleted successfully", id);
        return NoContent();
    }
}