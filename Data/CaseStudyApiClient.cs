using System.Net.Http.Json;

namespace ProcurementApp.Data
{
    public interface ICaseStudyApiClient
    {
        Task<List<ProductDto>> GetProductsAsync(int page = 1, int pageSize = 50);
        Task<List<PriceDto>> GetPricesAsync(int page = 1, int pageSize = 200, int? productId = null);
        Task<PaginatedResponse<PriceDto>> GetPriceHistoryAsync(int productId, int page = 1, int pageSize = 100);
        Task<List<string>> GetCategoriesAsync();
        Task<List<string>> GetUnitOfMeasuresAsync();
    }

    public class CaseStudyApiClient : ICaseStudyApiClient
    {
        private readonly HttpClient _http;

        public CaseStudyApiClient(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<ProductDto>> GetProductsAsync(int page = 1, int pageSize = 50)
        {
            var response = await _http.GetFromJsonAsync<PaginatedResponse<ProductDto>>($"api/products?pageNumber={page}&pageSize={pageSize}&sortBy=Name&sortDirection=asc");
            return response?.Items ?? new List<ProductDto>();
        }

        public async Task<List<PriceDto>> GetPricesAsync(int page = 1, int pageSize = 200, int? productId = null)
        {
            var q = $"api/prices?pageNumber={page}&pageSize={pageSize}&sortBy=DateTime&sortDirection=desc";
            if (productId.HasValue) q += $"&productId={productId.Value}";
            var response = await _http.GetFromJsonAsync<PaginatedResponse<PriceDto>>(q);
            return response?.Items ?? new List<PriceDto>();
        }

        public async Task<PaginatedResponse<PriceDto>> GetPriceHistoryAsync(int productId, int page = 1, int pageSize = 100)
        {
            var response = await _http.GetFromJsonAsync<PaginatedResponse<PriceDto>>($"api/prices?pageNumber={page}&pageSize={pageSize}&productId={productId}&sortBy=DateTime&sortDirection=asc");
            return response ?? new PaginatedResponse<PriceDto>();
        }

        public async Task<List<string>> GetCategoriesAsync()
        {
            try
            {
                var categories = await _http.GetFromJsonAsync<List<string>>("api/products/categories");
                return categories ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }

        public async Task<List<string>> GetUnitOfMeasuresAsync()
        {
            try
            {
                var uoms = await _http.GetFromJsonAsync<List<string>>("api/unit-of-measures");
                return uoms ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }
    }
}
