using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RoyalVilla_API.Data;
using RoyalVilla_API.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using RoyalVIlla.DTO;

namespace RoyalVilla_API.Services;


public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _configuration;
    private readonly IMapper _mapper;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AuthService(ApplicationDbContext db, IConfiguration configuration, IMapper mapper, IPasswordHasher<User> passwordHasher)
    {
        _db = db;
        _configuration = configuration;
        _mapper = mapper;
        _passwordHasher = passwordHasher;
    }   

    public async Task<bool> IsEmailExistsAsync(string email)
    {
        return await _db.Users.AnyAsync(u => u.Email.ToLower() == email.ToLower());
    }

    public async Task<LoginResponseDTO?> LoginAsync(LoginRequestDTO loginRequestDTO)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == loginRequestDTO.Email.ToLower());
        if (user == null)
            return null;

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, loginRequestDTO.Password);
        if (verification == PasswordVerificationResult.Failed)
            return null;

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            var newHash = _passwordHasher.HashPassword(user, loginRequestDTO.Password);
            await _db.Users
                .Where(u => u.Id == user.Id && u.PasswordHash == user.PasswordHash)
                .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.PasswordHash, newHash));
        }

        return new LoginResponseDTO
        {
            UserDTO = _mapper.Map<UserDTO>(user),
            Token = GenerateJwtToken(user)
        };
    }

    public async Task<UserDTO> RegisterAsync(RegistrationRequestDTO requestDTO)
    {
        try
        {

            if (await IsEmailExistsAsync(requestDTO.Email))
            {
                throw new InvalidOperationException($"User with email {requestDTO.Email} already exists.");
            }

            User user = new()
            {
                Email = requestDTO.Email,
                Name = requestDTO.Name,
                Role = "Customer",
                CreatedDate = DateTime.UtcNow,
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, requestDTO.Password);
            await _db.Users.AddAsync(user);
            await _db.SaveChangesAsync();

            return _mapper.Map<UserDTO>(user);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error occurred while registering the user: {ex.Message}");
        }
    }

    private string GenerateJwtToken(User user)
    {
        var jwtSecret = _configuration["JwtSettings:Secret"]
            ?? throw new InvalidOperationException("JwtSettings:Secret is not configured.");
        var key = Encoding.UTF8.GetBytes(jwtSecret);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.Name),
                new Claim(ClaimTypes.Role, user.Role)
            }),
            Expires = DateTime.UtcNow.AddDays(7),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(token);
    }
}
