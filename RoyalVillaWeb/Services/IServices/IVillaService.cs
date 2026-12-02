using RoyalVIlla.DTO;

namespace RoyalVillaWeb.Services.IServices;

public interface IVillaService
{
    Task<ApiResponse<List<VillaDTO>>?> GetAllAsync();

    Task<ApiResponse<VillaDTO>?> GetAsync(int id);

    Task<ApiResponse<VillaDTO>?> CreateAsync(VillaCreateDTO dto);

    Task<ApiResponse<VillaDTO>?> UpdateAsync(VillaUpdateDTO dto);

    Task<ApiResponse<object>?> DeleteAsync(int id);
}
