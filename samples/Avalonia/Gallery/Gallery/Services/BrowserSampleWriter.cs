using System.IO;
using System.Text;

namespace MvvmDialogs.Samples;

// Writes the browser Gallery's sample text.
internal static class BrowserSampleWriter
{
    // Writes both lines of the sample to the selected destination.
    internal static async Task WriteAsync(Stream output, string firstLine)
    {
        await output.WriteAsync(Encoding.UTF8.GetBytes(firstLine + "\n"));
        await output.WriteAsync("Write completed.\n"u8.ToArray());
    }
}
