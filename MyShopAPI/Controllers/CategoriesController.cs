using Microsoft.AspNetCore.Mvc;
using MyShopAPI.DTOs;
using MyShopAPI.Models;
using MyShopAPI.Repositories;

namespace MyShopAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IRepository<Product> _productRepository;

        public CategoriesController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
            _categoryRepository = _unitOfWork.Repository<Category>();
            _productRepository = _unitOfWork.Repository<Product>();
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<CategoryDto>>> GetCategories()
        {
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
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null)
                return NotFound();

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
            var existingCategory = await _categoryRepository
                .SingleOrDefaultAsync(c => c.Name.ToLower() == createDto.Name.ToLower());

            if (existingCategory != null)
                return BadRequest("Category with this name already exists");

            var category = new Category
            {
                Name = createDto.Name,
                Description = createDto.Description,
                CreatedAt = DateTime.UtcNow
            };

            await _categoryRepository.AddAsync(category);
            await _unitOfWork.CompleteAsync();

            return CreatedAtAction(nameof(GetCategory), new { id = category.Id }, category);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCategory(int id, UpdateCategoryDto updateDto)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null)
                return NotFound();

            if (!string.IsNullOrWhiteSpace(updateDto.Name))
            {
                var existingCategory = await _categoryRepository
                    .SingleOrDefaultAsync(c => c.Name.ToLower() == updateDto.Name.ToLower() && c.Id != id);

                if (existingCategory != null)
                    return BadRequest("Category with this name already exists");

                category.Name = updateDto.Name;
            }

            if (updateDto.Description != null)
                category.Description = updateDto.Description;

            _categoryRepository.Update(category);
            await _unitOfWork.CompleteAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null)
                return NotFound();

            var hasProducts = await _productRepository.AnyAsync(p => p.CategoryId == id);
            if (hasProducts)
                return BadRequest("Cannot delete category with products");

            _categoryRepository.Remove(category);
            await _unitOfWork.CompleteAsync();

            return NoContent();
        }
    }
}