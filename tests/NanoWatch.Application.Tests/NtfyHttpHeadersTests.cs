using NanoWatch.Infrastructure.Ntfy;
using Xunit;

namespace NanoWatch.Application.Tests;

public class NtfyHttpHeadersTests
{
    [Fact]
    public void ToAsciiHeaderValue_replaces_em_dash()
    {
        var result = NtfyHttpHeaders.ToAsciiHeaderValue("Nano Watch \u2014 test");
        Assert.Equal("Nano Watch - test", result);
        Assert.All(result, c => Assert.True(c <= 127));
    }

    [Fact]
    public void ToAsciiHeaderValue_strips_newlines()
    {
        var result = NtfyHttpHeaders.ToAsciiHeaderValue("Hello\r\nInjected");
        Assert.Equal("Hello Injected", result);
    }
}