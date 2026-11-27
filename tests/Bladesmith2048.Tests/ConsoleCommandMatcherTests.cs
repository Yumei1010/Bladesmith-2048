using Bladesmith2048.scripts.console;

namespace Bladesmith2048.Tests;

/// <summary>控制台补全匹配测试。</summary>
public class ConsoleCommandMatcherTests
{
    private static readonly ConsoleCommandDescriptor[] Commands =
    [
        Command("rules list", 10),
        Command("rules current", 11),
        Command("rules set", 12),
        Command("new", 20, "restart")
    ];

    private static readonly ConsoleCommandMatcher Matcher = new(Commands);

    [Fact]
    public void Suggest_EmptyInput_ShowsAllCommands()
    {
        var suggestions = Matcher.Suggest("", 0, static (_, _, _) => []);

        Assert.Equal(Commands.Length, suggestions.Count);
        Assert.All(suggestions, suggestion => Assert.Equal(ConsoleSuggestionKind.Command, suggestion.Kind));
    }

    [Fact]
    public void Suggest_PartialTopLevel_MatchesPath()
    {
        var suggestions = Matcher.Suggest("rul", 3, static (_, _, _) => []);

        Assert.Equal(3, suggestions.Count);
        Assert.All(suggestions, suggestion => Assert.StartsWith("rules ", suggestion.InsertText, StringComparison.Ordinal));
    }

    [Fact]
    public void Suggest_TrailingSpace_ShowsChildren()
    {
        var suggestions = Matcher.Suggest("rules ", 6, static (_, _, _) => []);

        Assert.Equal(3, suggestions.Count);
        Assert.All(suggestions, suggestion => Assert.Equal(ConsoleSuggestionKind.Command, suggestion.Kind));
    }

    [Fact]
    public void Suggest_PartialChild_MatchesSingleCommand()
    {
        var suggestions = Matcher.Suggest("rules se", 8, static (_, _, _) => []);

        var suggestion = Assert.Single(suggestions);
        Assert.Equal("rules set ", suggestion.InsertText);
        Assert.Equal(ConsoleSuggestionKind.Command, suggestion.Kind);
    }

    [Fact]
    public void Suggest_CommandResolved_DelegatesArgumentSuggestions()
    {
        var suggestions = Matcher.Suggest(
            "rules set ",
            10,
            static (_, args, prefix) =>
            {
                if (args.Count > 0 || prefix.Length > 0)
                    return Array.Empty<string>();

                return new[] { "classic4_endless", "classic4_100" };
            });

        Assert.Equal(2, suggestions.Count);
        Assert.All(suggestions, suggestion => Assert.Equal(ConsoleSuggestionKind.Argument, suggestion.Kind));
        Assert.Equal(["classic4_endless", "classic4_100"], suggestions.Select(static suggestion => suggestion.InsertText));
    }

    [Fact]
    public void Suggest_FiltersArgumentPrefix()
    {
        var suggestions = Matcher.Suggest(
            "rules set eight",
            15,
            static (_, args, prefix) =>
            {
                if (args.Count > 0)
                    return Array.Empty<string>();

                return new[] { "classic4_endless", "eight_way_endless" }
                    .Where(value => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    .ToArray();
            });

        var suggestion = Assert.Single(suggestions);
        Assert.Equal("eight_way_endless", suggestion.InsertText);
    }

    [Fact]
    public void Suggest_Alias_ResolvesCanonicalCommand()
    {
        var suggestions = Matcher.Suggest("res", 3, static (_, _, _) => []);

        var suggestion = Assert.Single(suggestions);
        Assert.Equal("new ", suggestion.InsertText);
    }

    private static ConsoleCommandDescriptor Command(string name, int order, params string[] aliases) =>
        new(
            name,
            name,
            name.Split(' '),
            aliases,
            name,
            name,
            "test",
            name,
            true,
            order,
            false);
}
