using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using OwnWaters.UI.Controls;

// The tests set the drop zone's parameters directly, to call its change handler without a browser.
#pragma warning disable BL0005

namespace OwnWaters.UI.Tests;

/// <summary>The drop zone with one file (as before) and with several (<see cref="DropZone.Multiple"/>).</summary>
public sealed class DropZoneMultipleTests
{
    private sealed class FakeFile(string name, long size, string contentType = "image/png") : IBrowserFile
    {
        public string Name => name;
        public DateTimeOffset LastModified => DateTimeOffset.UnixEpoch;
        public long Size => size;
        public string ContentType => contentType;
        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) => Stream.Null;
    }

    private sealed class Calls
    {
        public List<int> Changed { get; } = [];
        public List<string> Rejected { get; } = [];
    }

    private static DropZone Zone(Calls calls, bool multiple, long maxBytes = 0) => new()
    {
        Id = "files",
        What = "pictures",
        Multiple = multiple,
        MaxBytes = maxBytes,
        OnChange = EventCallback.Factory.Create<InputFileChangeEventArgs>(calls, e => calls.Changed.Add(e.FileCount)),
        OnRejected = EventCallback.Factory.Create<string>(calls, calls.Rejected.Add),
    };

    private static InputFileChangeEventArgs Files(params IBrowserFile[] files) => new(files);

    [Fact]
    public async Task With_multiple_on_every_chosen_file_goes_to_the_page()
    {
        var calls = new Calls();

        await Zone(calls, multiple: true, maxBytes: 10).ChangedAsync(Files(new FakeFile("a.png", 5), new FakeFile("b.png", 50)));

        Assert.Equal([2], calls.Changed);
        Assert.Empty(calls.Rejected);
    }

    [Fact]
    public async Task With_multiple_on_an_empty_selection_calls_nothing()
    {
        var calls = new Calls();

        await Zone(calls, multiple: true).ChangedAsync(Files());

        Assert.Empty(calls.Changed);
        Assert.Empty(calls.Rejected);
    }

    [Fact]
    public async Task With_multiple_off_one_file_goes_to_the_page_as_before()
    {
        var calls = new Calls();

        await Zone(calls, multiple: false, maxBytes: 10).ChangedAsync(Files(new FakeFile("a.png", 5)));

        Assert.Equal([1], calls.Changed);
        Assert.Empty(calls.Rejected);
    }

    [Fact]
    public async Task With_multiple_off_a_file_over_the_limit_is_refused_as_before()
    {
        var calls = new Calls();

        await Zone(calls, multiple: false, maxBytes: 1024).ChangedAsync(Files(new FakeFile("a.png", 2048)));

        Assert.Empty(calls.Changed);
        Assert.Equal(["a.png is 2 KB; the limit is 1 KB."], calls.Rejected);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_file_input_says_multiple_only_when_asked(bool multiple)
    {
        var calls = new Calls();
        var html = await Render.HtmlAsync<DropZone>(new Dictionary<string, object?>
        {
            ["Id"] = "files",
            ["What"] = "pictures",
            ["Multiple"] = multiple,
            ["OnChange"] = EventCallback.Factory.Create<InputFileChangeEventArgs>(calls, _ => { }),
        });

        var input = html[html.IndexOf("<input", StringComparison.Ordinal)..];
        input = input[..input.IndexOf('>', StringComparison.Ordinal)];
        Assert.Equal(multiple, input.Contains("multiple", StringComparison.Ordinal));
    }
}
