using RoyalVIlla.DTO;
using RoyalVillaWeb.Models;

namespace RoyalVillaWeb.Services.IServices;

public interface IBaseService
{
    ApiResponse<object> ResponseModel { get; set; }

    Task<ApiResponse<T>?> SendAsync<T>(ApiRequest apiRequest);

}
