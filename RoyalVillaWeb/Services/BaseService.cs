using RoyalVIlla.DTO;
using RoyalVillaWeb.Models;
using RoyalVillaWeb.Services.IServices;
using System.Net.Http.Headers;
using System.Text.Json;

namespace RoyalVillaWeb.Services;

public class BaseService : IBaseService
{
    private IHttpClientFactory _httpClient { get; set; }

    private readonly IHttpContextAccessor _httpContextAccessor;

    public ApiResponse<object> ResponseModel { get; set; }

    private static readonly JsonSerializerOptions JsonOptions = new()
    { 
        PropertyNameCaseInsensitive = true
    };

    public BaseService(IHttpClientFactory httpClient, IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;
        ResponseModel = new();
    }

    public async Task<ApiResponse<T>?> SendAsync<T>(ApiRequest apiRequest)
    {
        try
        {
            var client = _httpClient.CreateClient("RoyalVillaAPI");
            using var message = new HttpRequestMessage
            {
                RequestUri = new Uri(apiRequest.Url!, UriKind.Relative),
                Method = GetHttpMethod(apiRequest.ApiType)
            };

            var token = _httpContextAccessor.HttpContext?.Session?.GetString(SD.SessionToken);

            if(!string.IsNullOrEmpty(token)) 
            {
                message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            if (apiRequest.Data != null)
            {
                message.Content = JsonContent.Create(apiRequest.Data, options: JsonOptions);
            }

            using var apiResponse = await client.SendAsync(message);
            if (!apiResponse.IsSuccessStatusCode)
            {
                return ApiResponse<T>.Error((int)apiResponse.StatusCode, "The API request failed.");
            }

            return await apiResponse.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonOptions);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Unexpected error occurred while sending the API request: " + ex.Message);

            return null;
        }
    }

    private static HttpMethod GetHttpMethod(SD.ApiType apiRequest)
    {
        return apiRequest switch
        {
            SD.ApiType.POST => HttpMethod.Post,
            SD.ApiType.PUT => HttpMethod.Put,
            SD.ApiType.DELETE => HttpMethod.Delete,
            _ => HttpMethod.Get
        };
    }
}
