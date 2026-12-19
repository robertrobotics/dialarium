using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Dialarium.Avalonia.Controls;

namespace Dialarium.Avalonia.Tests.Documentation;

/// <summary>Keeps the AI-agent reference honest: every XAML recipe in it must load.</summary>
public sealed partial class AgentDocsTests
{
    [AvaloniaFact]
    public void EveryGaugeRecipeInTheAgentReferenceLoads()
    {
        var reference = File.ReadAllText(Path.Combine(RepositoryRoot(), "docs", "ai", "using-dialarium.md"));
        var recipes = XmlBlocks().Matches(reference)
            .Select(match => match.Groups["xml"].Value)
            .Where(xml => xml.TrimStart().StartsWith("<controls:", StringComparison.Ordinal))
            .ToArray();
        Assert.True(recipes.Length >= 10, $"Expected the gauge recipes, found {recipes.Length}.");

        foreach (var recipe in recipes)
        {
            var root = (UserControl)AvaloniaRuntimeXamlLoader.Load(
                "<UserControl xmlns=\"https://github.com/avaloniaui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" "
                + "xmlns:controls=\"using:Dialarium.Avalonia.Controls\" xmlns:collections=\"using:Avalonia.Collections\">"
                + recipe + "</UserControl>", typeof(RadialGauge).Assembly);
            Assert.True(root.Content is InstrumentGaugeBase or StatusIndicator, $"Unexpected recipe root {root.Content?.GetType().Name}.");
        }
    }

    [Fact]
    public void AgentEntryPointsLinkToFilesThatExist()
    {
        var root = RepositoryRoot();
        foreach (var file in new[] { "AGENTS.md", "CLAUDE.md", "llms.txt", Path.Combine(".github", "copilot-instructions.md") })
        {
            var path = Path.Combine(root, file);
            var text = File.ReadAllText(path);
            foreach (Match link in MarkdownLinks().Matches(text))
            {
                var target = link.Groups["target"].Value;
                if (target.Contains("://", StringComparison.Ordinal) || target.StartsWith('#'))
                {
                    continue;
                }

                var resolved = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, target.Split('#')[0]));
                Assert.True(File.Exists(resolved) || Directory.Exists(resolved), $"{file} links to missing {target}.");
            }
        }
    }

    private static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Dialarium.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The repository root was not found above the test output.");
    }

    [GeneratedRegex("```xml\\s*\\n(?<xml>.*?)```", RegexOptions.Singleline)]
    private static partial Regex XmlBlocks();

    [GeneratedRegex("\\]\\((?<target>[^)\\s]+)\\)")]
    private static partial Regex MarkdownLinks();
}
