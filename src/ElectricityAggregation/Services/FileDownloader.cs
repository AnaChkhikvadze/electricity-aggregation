namespace ElectricityAggregation.Services;

public interface IFileDownloader
{
    Task<Stream> DownloadAsync(Uri url, CancellationToken ct);
}

public class FileDownloader : IFileDownloader
{
    private readonly HttpClient _httpClient;

    public FileDownloader(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<Stream> DownloadAsync(Uri url, CancellationToken ct)
    {
        var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStreamAsync(ct);
    }
}
