using Bladesmith2048.scripts.console;

namespace Bladesmith2048.Tests;

/// <summary>控制台命令行解析测试。</summary>
public class ConsoleCommandParserTests
{
    private readonly ConsoleCommandParser _parser = new();

    [Fact]
    public void Tokenize_EmptyInput_ReturnsNoTokens()
    {
        Assert.Empty(_parser.Tokenize(""));
        Assert.Empty(_parser.Tokenize("   "));
    }

    [Fact]
    public void Tokenize_SplitsByWhitespace()
    {
        var tokens = _parser.Tokenize("rules set classic4_endless");

        Assert.Equal(["rules", "set", "classic4_endless"], tokens.Select(static token => token.Text));
    }

    [Fact]
    public void Tokenize_KeepsQuotedTextTogether()
    {
        var tokens = _parser.Tokenize("echo \"hello world\"");

        Assert.Equal("hello world", tokens[1].Text);
        Assert.True(tokens[1].Quoted);
    }

    [Fact]
    public void Tokenize_SupportsEscapes()
    {
        var tokens = _parser.Tokenize("echo hello\\ world \"a\\\"b\"");

        Assert.Equal("hello world", tokens[1].Text);
        Assert.Equal("a\"b", tokens[2].Text);
    }

    [Fact]
    public void Tokenize_RecordsOriginalSpan()
    {
        var tokens = _parser.Tokenize("echo hi");

        Assert.Equal(0, tokens[0].Start);
        Assert.Equal(4, tokens[0].Length);
        Assert.Equal(5, tokens[1].Start);
        Assert.Equal(2, tokens[1].Length);
    }
}
