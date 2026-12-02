using RoyalVIlla.DTO;
using RoyalVillaWeb.Models;
using RoyalVillaWeb.Services.IServices;

namespace RoyalVillaWeb.Services;

public class VillaService : BaseService, IVillaService
{
    private const string ApiEndpoint = "/api/v1/villa";

    public VillaService(IHttpClientFactory httpClient, IConfiguration configuration, IHttpContextAccessor httpContextAccessor) 
        : base(httpClient, httpContextAccessor)
    {
    }

    public Task<ApiResponse<VillaDTO>?> CreateAsync(VillaCreateDTO dto)
    {
        return SendAsync<VillaDTO>(new ApiRequest()
        {
            ApiType = SD.ApiType.POST,
            Data = dto,
            Url = $"{ApiEndpoint}"
        });
    }

    public Task<ApiResponse<object>?> DeleteAsync(int id)
    {
        return SendAsync<object>(new ApiRequest()
        {
            ApiType = SD.ApiType.DELETE,
            Url = $"{ApiEndpoint}/{id}"
        });
    }

    public Task<ApiResponse<List<VillaDTO>>?> GetAllAsync()
    {
        return SendAsync<List<VillaDTO>>(new ApiRequest()
        {
            ApiType = SD.ApiType.GET,
            Url = $"{ApiEndpoint}"
        });
    }

    public Task<ApiResponse<VillaDTO>?> GetAsync(int id)
    {
        return SendAsync<VillaDTO>(new ApiRequest()
        {
            ApiType = SD.ApiType.GET,
            Url = $"{ApiEndpoint}/{id}"
        });
    }

    public Task<ApiResponse<VillaDTO>?> UpdateAsync(VillaUpdateDTO dto)
    {
        return SendAsync<VillaDTO>(new ApiRequest()
        {
            ApiType = SD.ApiType.PUT,
            Data = dto,
            Url = $"{ApiEndpoint}/{dto.Id}"
        });
    }
}
