using NanoWatch.Application.Engine;
using Xunit;

namespace NanoWatch.Application.Tests;

public class OcrDigitParserTests
{
    [Theory]
    [InlineData(null, 0)]
    [InlineData("", 0)]
    [InlineData("Saapuneet", 0)]
    [InlineData("3", 3)]
    [InlineData("Saapuneet 12", 12)]
    [InlineData("Inbox 1 Unread 7", 7)]
    [InlineData("badge 9999", 9999)]
    public void ReadCount_parses_last_digit_run(string? text, int expected)
    {
        Assert.Equal(expected, OcrDigitParser.ReadCount(text));
    }
}