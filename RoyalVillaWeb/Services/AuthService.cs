using RoyalVIlla.DTO;
using RoyalVillaWeb.Models;
using RoyalVillaWeb.Services.IServices;

namespace RoyalVillaWeb.Services;

public class AuthService : BaseService, IAuthService
{
    private const string ApiEndpoint = "/api/auth";

    public AuthService(IHttpClientFactory httpClient, IConfiguration configuration, IHttpContextAccessor httpContextAccessor) 
        : base(httpClient, httpContextAccessor)
    {
        
    }

    public Task<ApiResponse<LoginResponseDTO>?> LoginAsync(LoginRequestDTO dto)
    {
        return SendAsync<LoginResponseDTO>(new ApiRequest()
        {
            ApiType = SD.ApiType.POST,
            Data = dto,
            Url = $"{ApiEndpoint}/login"
        });
    }

    public Task<ApiResponse<UserDTO>?> RegisterAsync(RegistrationRequestDTO dto)
    {
        return SendAsync<UserDTO>(new ApiRequest()
        {
            ApiType = SD.ApiType.POST,
            Data = dto,
            Url = $"{ApiEndpoint}/register"
        });
    }
}
