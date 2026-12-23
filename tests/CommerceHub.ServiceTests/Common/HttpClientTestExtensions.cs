using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace CommerceHub.ServiceTests.Common;

internal static class HttpClientTestExtensions
{
    public static HttpClient WithBearer(this HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<HttpResponseMessage> PostJsonAsync<T>(this HttpClient client, string url, T body)
    {
        return await client.PostAsJsonAsync(url, body);
    }
}