
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;

namespace PlagDet.Services
{
    public class MyMemoryTranslationService
    {
        private readonly HttpClient _httpClient;

        public MyMemoryTranslationService(HttpClient httpClient)
        {
            _httpClient = httpClient;
            _httpClient.Timeout = TimeSpan.FromSeconds(60);
        }

        public async Task<string> TranslateAsync(
            string text,
            string sourceLanguage,
            string targetLanguage)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("There is no text to translate.");

            if (string.IsNullOrWhiteSpace(sourceLanguage) ||
                string.IsNullOrWhiteSpace(targetLanguage))
                throw new ArgumentException("Please select both languages.");

            if (sourceLanguage == targetLanguage)
                return text;

            var chunks = SplitIntoChunks(text, 450);
            var translatedChunks = new List<string>();

            foreach (var chunk in chunks)
            {
                string url =
                    "https://api.mymemory.translated.net/get" +
                    $"?q={Uri.EscapeDataString(chunk)}" +
                    $"&langpair={Uri.EscapeDataString(sourceLanguage + "|" + targetLanguage)}";

                HttpResponseMessage httpResponse;

                try
                {
                    httpResponse = await _httpClient.GetAsync(url);
                }
                catch (TaskCanceledException)
                {
                    throw new Exception(
                        "The translation request timed out. Please try again.");
                }
                catch (HttpRequestException)
                {
                    throw new Exception(
                        "Could not connect to the translation service. Check your internet connection.");
                }

                using (httpResponse)
                {
                    if (httpResponse.StatusCode == HttpStatusCode.TooManyRequests)
                    {
                        throw new Exception(
                            "The translation service has reached its usage limit. Please try again later.");
                    }

                    if (!httpResponse.IsSuccessStatusCode)
                    {
                        throw new Exception(
                            $"The translation service returned HTTP {(int)httpResponse.StatusCode}.");
                    }

                    var response =
                        await httpResponse.Content.ReadFromJsonAsync<MyMemoryResponse>();

                    if (response == null ||
                        response.ResponseStatus != 200 ||
                        response.ResponseData == null ||
                        string.IsNullOrWhiteSpace(response.ResponseData.TranslatedText))
                    {
                        throw new Exception(
                            response?.ResponseDetails ??
                            "The translation service could not translate this text.");
                    }

                    translatedChunks.Add(
                        WebUtility.HtmlDecode(response.ResponseData.TranslatedText));
                }
            }

            return string.Join("", translatedChunks);
        }

        private static List<string> SplitIntoChunks(string text, int maxBytes)
        {
            var chunks = new List<string>();
            var currentChunk = new StringBuilder();
            int currentBytes = 0;

            foreach (var rune in text.EnumerateRunes())
            {
                int runeBytes = rune.Utf8SequenceLength;

                if (currentBytes + runeBytes > maxBytes &&
                    currentChunk.Length > 0)
                {
                    chunks.Add(currentChunk.ToString());
                    currentChunk.Clear();
                    currentBytes = 0;
                }

                currentChunk.Append(rune.ToString());
                currentBytes += runeBytes;
            }

            if (currentChunk.Length > 0)
                chunks.Add(currentChunk.ToString());

            return chunks;
        }
    }

    public class MyMemoryResponse
    {
        [JsonPropertyName("responseStatus")]
        public int ResponseStatus { get; set; }

        [JsonPropertyName("responseDetails")]
        public string ResponseDetails { get; set; } = string.Empty;

        [JsonPropertyName("responseData")]
        public MyMemoryResponseData? ResponseData { get; set; }
    }

    public class MyMemoryResponseData
    {
        [JsonPropertyName("translatedText")]
        public string TranslatedText { get; set; } = string.Empty;
    }
}
