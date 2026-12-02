using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Input.Platform;

namespace Dialarium.Gallery.Examples;

internal static class ExampleSource
{
    public static string Read(string name)
    {
        using var stream = typeof(ExampleSource).Assembly.GetManifestResourceStream($"Dialarium.Gallery.Examples.{name}.axaml")
            ?? throw new InvalidOperationException($"The compiled example '{name}' has no embedded source.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public static async Task<string> CopyAsync(Control owner, string source)
    {
        var clipboard = TopLevel.GetTopLevel(owner)?.Clipboard;
        if (clipboard is null)
        {
            const string message = "Clipboard is unavailable on this platform.";
            Trace.TraceWarning(message);
            return message;
        }

        try
        {
            await clipboard.SetTextAsync(source);
            return "XAML copied.";
        }
        catch (Exception exception) when (exception is NotSupportedException or ExternalException)
        {
            Trace.TraceError($"Copy example failed: {exception}");
            return $"Could not copy XAML: {exception.Message}";
        }
    }
}
