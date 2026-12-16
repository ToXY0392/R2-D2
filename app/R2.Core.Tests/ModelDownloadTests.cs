using System.Net;
using System.Security.Cryptography;
using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class ModelDownloadTests : IDisposable
{
    private static readonly byte[] Content = [1, 2, 3, 4, 5, 6, 7, 8];

    private sealed class Server : HttpMessageHandler
    {
        public long? AskedFrom;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            AskedFrom = request.Headers.Range?.Ranges.First().From;
            return Task.FromResult(new HttpResponseMessage(AskedFrom is null ? HttpStatusCode.OK : HttpStatusCode.PartialContent)
            {
                Content = new ByteArrayContent(Content[(int)(AskedFrom ?? 0)..])
            });
        }
    }

    private readonly string _zone = Directory.CreateTempSubdirectory("r2download-").FullName;

    public void Dispose() => Directory.Delete(_zone, recursive: true);

    private ModelDownload Model(string? hash = null) => new("m", new("http://models/m"), Path.Combine(_zone, "sub", "m.bin"),
        Content.Length, HashAlgorithmName.SHA256, hash ?? Convert.ToHexString(SHA256.HashData(Content)));

    [Fact]
    public async Task An_interrupted_download_is_resumed()
    {
        var model = Model();
        Directory.CreateDirectory(Path.GetDirectoryName(model.Target)!);
        File.WriteAllBytes(model.Target + ".part", Content[..3]);
        var server = new Server();
        await model.FetchAsync(new HttpClient(server));
        Assert.Equal(3, server.AskedFrom);
        Assert.Equal(Content, File.ReadAllBytes(model.Target));
        Assert.True(model.Present);
    }

    [Fact]
    public async Task A_file_with_the_wrong_fingerprint_is_not_kept()
    {
        var model = Model(new string('0', 64));
        await Assert.ThrowsAsync<IOException>(() => model.FetchAsync(new HttpClient(new Server())));
        Assert.False(File.Exists(model.Target));
        Assert.False(File.Exists(model.Target + ".part"));
    }
}
