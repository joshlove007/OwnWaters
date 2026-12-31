using Microsoft.AspNetCore.Components;
using OwnWaters.UI.Controls;

namespace OwnWaters.UI.Tests;

/// <summary>The empty state and the drop zone.</summary>
public sealed class ControlsTests
{
    [Fact]
    public async Task The_empty_state_is_an_icon_one_sentence_and_an_optional_action()
    {
        var html = await Render.HtmlAsync<EmptyState>(new Dictionary<string, object?>
        {
            ["Icon"] = "<path d=\"M0 0h24v24H0z\" />",
            ["Text"] = "No apps are gated yet.",
            ["Action"] = (RenderFragment)(builder => builder.AddMarkupContent(0, "<button>Add</button>")),
        });

        Assert.Contains("data-ow-empty", html, StringComparison.Ordinal);
        Assert.Contains("<p class=\"ow-empty-text\">No apps are gated yet.</p>", html, StringComparison.Ordinal);
        Assert.Contains("<div class=\"ow-empty-action\"><button>Add</button></div>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_an_action_there_is_no_action_row()
    {
        var html = await Render.HtmlAsync<EmptyState>(new Dictionary<string, object?> { ["Icon"] = string.Empty, ["Text"] = "Nothing yet." });

        Assert.DoesNotContain("ow-empty-action", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(512, "512 bytes")]
    [InlineData(1024, "1 KB")]
    [InlineData(839_680, "820 KB")]
    [InlineData(4_718_592, "4.5 MB")]
    [InlineData(268_435_456, "256 MB")]
    [InlineData(3_221_225_472, "3 GB")]
    public void Sizes_are_in_steps_of_1024(long bytes, string text) => Assert.Equal(text, DropZone.FormatSize(bytes));

    [Theory]
    [InlineData(null, "a.bin", null, true)]
    [InlineData(".db,.sqlite", "organizr.DB", null, true)]
    [InlineData(".db", "organizr.zip", "application/zip", false)]
    [InlineData("image/*", "me.png", "image/png", true)]
    [InlineData("image/*", "me.png", "text/plain", false)]
    [InlineData("image/jpeg, image/png", "me.png", "IMAGE/PNG", true)]
    public void Accept_lists_are_read_the_way_browsers_read_them(string? accept, string name, string? type, bool expected) =>
        Assert.Equal(expected, DropZone.Accepts(accept, name, type));

    [Fact]
    public async Task On_a_static_page_it_is_a_plain_file_field_with_its_hints()
    {
        var html = await Render.HtmlAsync<DropZone>(new Dictionary<string, object?>
        {
            ["Id"] = "picture",
            ["What"] = "a picture",
            ["Name"] = "file",
            ["Accept"] = "image/jpeg,image/png",
            ["Hint"] = "JPEG or PNG",
            ["MaxBytes"] = 5L * 1024 * 1024,
        });

        Assert.Contains("_content/OwnWaters.UI/ownwaters-dropzone.css", html, StringComparison.Ordinal);
        Assert.Contains("<input type=\"file\" id=\"picture\" name=\"file\" class=\"ow-dropzone-input\" accept=\"image/jpeg,image/png\"", html, StringComparison.Ordinal);
        Assert.Contains("data-ow-dropzone", html, StringComparison.Ordinal);
        Assert.Contains("data-max-bytes=\"5242880\" data-limit=\"5 MB\"", html, StringComparison.Ordinal);
        Assert.Contains(">JPEG or PNG, up to 5 MB</span>", html, StringComparison.Ordinal);
        Assert.Contains("Drop a picture here or <span class=\"ow-dropzone-browse\">browse</span>", html, StringComparison.Ordinal);
    }
}
