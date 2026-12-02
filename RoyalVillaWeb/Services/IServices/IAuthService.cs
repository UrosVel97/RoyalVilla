using RoyalVIlla.DTO;

namespace RoyalVillaWeb.Services.IServices;

public interface IAuthService
{
    Task<ApiResponse<LoginResponseDTO>?> LoginAsync(LoginRequestDTO dto);
    Task<ApiResponse<UserDTO>?> RegisterAsync(RegistrationRequestDTO dto);
}
