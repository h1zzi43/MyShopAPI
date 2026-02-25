using Microsoft.AspNetCore.Mvc;
using MyShopAPI.DTOs;
using MyShopAPI.Models;
using MyShopAPI.Repositories;

namespace MyShopAPI.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UsersController(
    IUnitOfWork unitOfWork,
    ILogger<UsersController> logger) : ControllerBase
{
    private readonly IRepository<User> _userRepository = unitOfWork.Repository<User>();
    private readonly IRepository<UserLog> _userLogRepository = unitOfWork.Repository<UserLog>();


    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateUser(int id, UpdateUserDto updateDto)
    {
        logger.LogInformation("Attempting to update user with ID: {UserId}", id);

        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            logger.LogWarning("User with ID {UserId} not found for update.", id);
            return NotFound($"User with ID {id} not found.");
        }

        if (!string.IsNullOrWhiteSpace(updateDto.Name))
            user.Name = updateDto.Name;

        if (updateDto.Email != null)
            user.Email = updateDto.Email;

        if (updateDto.Age.HasValue)
            user.Age = updateDto.Age.Value;

        user.UpdatedAt = DateTime.UtcNow;

        _userRepository.Update(user);
        var result = await unitOfWork.CompleteAsync();

        if (result > 0)
        {
            logger.LogInformation("Successfully updated user with ID: {UserId}", id);
            return NoContent();
        }

        logger.LogError("Failed to update user with ID: {UserId}", id);
        return StatusCode(500, "An error occurred while updating the user.");
    }



    [HttpPut("{id}/update-email-if-name-matches")]
    public async Task<IActionResult> UpdateEmailIfNameMatches(
        int id,
        [FromQuery] string name,
        [FromQuery] string newEmail)
    {
        logger.LogInformation("Attempting to update email for user ID: {UserId} with name condition", id);

        var user = await _userRepository.SingleOrDefaultAsync(u => u.Id == id && u.Name == name);

        if (user == null)
        {
            logger.LogWarning("User with ID {UserId} and name {Name} not found.", id, name);
            return BadRequest($"User with ID {id} and name '{name}' not found.");
        }

        user.Email = newEmail;
        user.UpdatedAt = DateTime.UtcNow;

        _userRepository.Update(user);
        await unitOfWork.CompleteAsync();

        logger.LogInformation("Successfully updated email for user ID: {UserId}", id);
        return Ok(new { message = "Email successfully updated.", userId = id, newEmail });
    }

    


    [HttpPut("{id}/update-with-log")]
    public async Task<IActionResult> UpdateUserWithLog(int id, UpdateUserDto updateDto)
    {
        logger.LogInformation("Starting transactional update for user ID: {UserId}", id);

        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            logger.LogWarning("User with ID {UserId} not found for transactional update.", id);
            return NotFound($"User with ID {id} not found.");
        }

        try
        {
            await unitOfWork.BeginTransactionAsync();

            // Сохраняем старые значения для лога
            var oldName = user.Name;
            var oldEmail = user.Email;
            var oldAge = user.Age;

            // 1. Обновляем пользователя
            if (!string.IsNullOrWhiteSpace(updateDto.Name))
                user.Name = updateDto.Name;
            if (updateDto.Email != null)
                user.Email = updateDto.Email;
            if (updateDto.Age.HasValue)
                user.Age = updateDto.Age.Value;

            user.UpdatedAt = DateTime.UtcNow;
            _userRepository.Update(user);

            // 2. Создаем запись в логе
            var log = new UserLog
            {
                UserId = id,
                Action = $"User updated: Name '{oldName}' -> '{user.Name}', " +
                        $"Email '{oldEmail}' -> '{user.Email}', Age {oldAge} -> {user.Age}"
            };
            await _userLogRepository.AddAsync(log);

            await unitOfWork.CompleteAsync();
            await unitOfWork.CommitTransactionAsync();

            logger.LogInformation("Successfully completed transactional update for user ID: {UserId}", id);
            return Ok(new { message = "User updated and log created successfully.", userId = id });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during transactional update for user ID: {UserId}. Rolling back.", id);
            await unitOfWork.RollbackTransactionAsync();

            return StatusCode(500, new
            {
                message = "An error occurred during the transactional update.",
                error = ex.Message
            });
        }
    }



    [HttpGet("test-error")]
    public IActionResult TestError()
    {
        logger.LogWarning("Testing global exception handling middleware");
        throw new InvalidOperationException("This is a test exception to demonstrate global error handling.");
    }



    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetUsers()
    {
        logger.LogInformation("Getting all users");

        var users = await _userRepository.GetAllAsync();
        var userDtos = users.Select(u => new UserDto
        {
            Id = u.Id,
            Name = u.Name,
            Email = u.Email,
            Age = u.Age
        });

        return Ok(userDtos);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UserDto>> GetUser(int id)
    {
        logger.LogInformation("Getting user with ID: {UserId}", id);

        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            logger.LogWarning("User with ID {UserId} not found", id);
            return NotFound();
        }

        return Ok(new UserDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            Age = user.Age
        });
    }

    [HttpPost]
    public async Task<ActionResult<UserDto>> CreateUser(CreateUserDto createDto)
    {
        logger.LogInformation("Creating new user: {UserName}", createDto.Name);

        var user = new User
        {
            Name = createDto.Name,
            Email = createDto.Email,
            Age = createDto.Age,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddAsync(user);
        await unitOfWork.CompleteAsync();

        logger.LogInformation("User created with ID: {UserId}", user.Id);

        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, new UserDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            Age = user.Age
        });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        logger.LogInformation("Attempting to delete user with ID: {UserId}", id);

        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            logger.LogWarning("User with ID {UserId} not found for deletion", id);
            return NotFound();
        }

        _userRepository.Remove(user);
        await unitOfWork.CompleteAsync();

        logger.LogInformation("Successfully deleted user with ID: {UserId}", id);
        return NoContent();
    }

    
}