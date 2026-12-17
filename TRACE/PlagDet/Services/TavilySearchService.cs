
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace PlagDet.Services
{
    public class TavilySearchService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public TavilySearchService(
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        private void SetApiKey()
        {
            string? apiKey = _configuration["Tavily:ApiKey"];

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException(
                    "Tavily API key was not found.");
            }

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", apiKey);
        }

        // SEARCH FOR WEB PAGES
        public async Task<List<TavilySearchResult>> SearchAsync(string query)
        {
            SetApiKey();

            var requestBody = new
            {
                query = query,
                search_depth = "basic",
                max_results = 5
            };

            var response = await _httpClient.PostAsJsonAsync(
                "https://api.tavily.com/search",
                requestBody);

            response.EnsureSuccessStatusCode();

            var searchResponse =
                await response.Content.ReadFromJsonAsync<TavilySearchResponse>();

            return searchResponse?.Results ?? new List<TavilySearchResult>();
        }

        // EXTRACT TEXT FROM WEB PAGES
        public async Task<List<TavilyExtractResult>> ExtractAsync(
            List<string> urls)
        {
            if (urls == null || urls.Count == 0)
            {
                return new List<TavilyExtractResult>();
            }

            if (urls.Count > 20)
            {
                throw new ArgumentException(
                    "A maximum of 20 URLs can be extracted at once.");
            }

            SetApiKey();

            var requestBody = new
            {
                urls = urls,
                extract_depth = "basic",
                format = "text"
            };

            var response = await _httpClient.PostAsJsonAsync(
                "https://api.tavily.com/extract",
                requestBody);

            response.EnsureSuccessStatusCode();

            var extractResponse =
                await response.Content.ReadFromJsonAsync<TavilyExtractResponse>();

            return extractResponse?.Results
                ?? new List<TavilyExtractResult>();
        }
    }

    // SEARCH RESPONSE
    public class TavilySearchResponse
    {
        [JsonPropertyName("results")]
        public List<TavilySearchResult> Results { get; set; } = new();
    }

    public class TavilySearchResult
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;

        [JsonPropertyName("score")]
        public double Score { get; set; }
    }

    // EXTRACTION RESPONSE
    public class TavilyExtractResponse
    {
        [JsonPropertyName("results")]
        public List<TavilyExtractResult> Results { get; set; } = new();

        [JsonPropertyName("failed_results")]
        public List<TavilyFailedResult> FailedResults { get; set; } = new();
    }

    public class TavilyExtractResult
    {
        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;

        [JsonPropertyName("raw_content")]
        public string RawContent { get; set; } = string.Empty;
    }

    public class TavilyFailedResult
    {
        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;

        [JsonPropertyName("error")]
        public string Error { get; set; } = string.Empty;
    }
}
