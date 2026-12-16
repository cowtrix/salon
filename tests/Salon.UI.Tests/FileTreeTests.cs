using AngleSharp.Dom;
using Bunit;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class FileTreeTests : BunitContext
{
    private IRenderedComponent<FileTree> Tree(string[] paths, string[] scope, string[]? outOfScope = null, string[]? putBack = null) =>
        Render<FileTree>(p => p.Add(x => x.Paths, paths).Add(x => x.Scope, scope)
            .Add(x => x.OutOfScope, outOfScope ?? []).Add(x => x.PutBack, putBack ?? []));

    // The tip of a file's name is its whole path.
    private static IElement File(IRenderedComponent<FileTree> tree, string path) => Assert.Single(tree.FindAll($"li.tree-file > code[data-tip='{path}']")).ParentElement!;

    private static bool LooksInScope(IElement row) => row.ClassList.Contains("in-scope") || row.QuerySelector(".scope-mark") is not null;

    [Theory]
    [InlineData("src/**", "docs/notes.md")]
    [InlineData("src/*.cs", "src/deep/a.cs")]
    [InlineData("src/**", "Src/a.cs")]
    [InlineData("src/**/*.cs", "src/a.md")]
    public void A_path_outside_every_pattern_does_not_look_in_scope(string pattern, string path)
    {
        var row = File(Tree([path], [pattern]), path);

        Assert.False(LooksInScope(row));
        Assert.Contains("Not in scope", row.TextContent);
        // Nor does a folder above it claim to be wholly writable.
        for (var above = row.ParentElement; above is not null; above = above.ParentElement)
        {
            Assert.False(above.ClassList.Contains("in-scope"));
        }
    }

    [Fact]
    public void A_path_written_out_of_scope_or_put_back_is_shown_and_says_so_though_no_file_lists_it()
    {
        // Both lie in a folder the scope covers, as a protected file does.
        var tree = Tree([], ["src/**"], outOfScope: ["src/salon.json"], putBack: ["src/b.cs"]);

        Assert.False(LooksInScope(File(tree, "src/salon.json")));
        Assert.Contains("Out of scope", File(tree, "src/salon.json").TextContent);
        Assert.False(LooksInScope(File(tree, "src/b.cs")));
        Assert.Contains("Put back", File(tree, "src/b.cs").TextContent);
    }

    [Fact]
    public void Every_changed_file_is_there_and_the_files_of_one_folder_stand_under_one_folder()
    {
        var tree = Tree(["src/Core/a.cs", "tests/c.cs", "src/Core/b.cs", "src/d.cs", "top.md"], ["src/**"]);

        Assert.Equal(5, tree.FindAll("li.tree-file").Count);
        Assert.Equal(["src/", "Core/", "tests/"], tree.FindAll(".tree-name").Select(n => n.TextContent));
        Assert.Equal(File(tree, "src/Core/a.cs").ParentElement, File(tree, "src/Core/b.cs").ParentElement);
    }

    [Fact]
    public void A_scope_with_no_change_shows_every_pattern_and_no_changed_file()
    {
        var tree = Tree([], ["src/**", "tests/**/*.cs", "docs/guide.md", "*.txt"]);

        Assert.Empty(tree.FindAll("li.tree-file, .change-kind"));
        // Each pattern reads as the folders above it and then its own words.
        var shown = tree.FindAll(".scope-pattern").Select(pattern =>
        {
            var folders = new List<string>();
            for (var above = pattern.ParentElement; above is not null; above = above.ParentElement)
            {
                if (above.ClassList.Contains("tree-folder"))
                {
                    folders.Insert(0, above.QuerySelector(".tree-name")!.TextContent);
                }
            }

            return string.Concat(folders) + pattern.QuerySelector("code")!.TextContent;
        });
        Assert.Equal(["*.txt", "docs/guide.md", "src/**", "tests/**/*.cs"], shown.Order(StringComparer.Ordinal));
    }
}
