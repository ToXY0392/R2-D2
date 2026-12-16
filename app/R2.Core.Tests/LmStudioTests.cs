using System.Net;
using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class LmStudioTests
{
    private sealed class FakeServer : HttpMessageHandler
    {
        public bool Loaded;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Loaded ? """{"data":[{"id":"m"}]}""" : """{"data":[]}""") });
    }

    [Fact]
    public async Task Nothing_is_started_when_the_model_answers()
    {
        var commands = new List<string>();
        var studio = new LmStudio(new HttpClient(new FakeServer { Loaded = true }), "http://model", "m", "key", (a, _) => { commands.Add(a[0]); return Task.CompletedTask; });
        Assert.True(await studio.EnsureAsync());
        Assert.Empty(commands);
    }

    [Fact]
    public async Task The_server_is_started_and_the_model_loaded()
    {
        var server = new FakeServer();
        var commands = new List<string>();
        var studio = new LmStudio(new HttpClient(server), "http://model", "m", "key", (a, _) =>
        {
            commands.Add(a[0]);
            server.Loaded |= a[0] == "load";
            return Task.CompletedTask;
        });
        Assert.True(await studio.EnsureAsync());
        Assert.Equal(["server", "load"], commands);
    }

    [Fact]
    public async Task A_failure_is_reported()
    {
        var studio = new LmStudio(new HttpClient(new FakeServer()), "http://model", "m", "key", (_, _) => throw new InvalidOperationException("absent"));
        Assert.False(await studio.EnsureAsync());
        Assert.Equal("absent", studio.LastError);
    }
}
