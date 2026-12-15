using System.IO;
using System.Text;

namespace MvvmDialogs.Samples;

/// <summary>
/// Writes the browser Gallery's sample text.
/// </summary>
public static class BrowserSampleWriter
{
    /// <summary>
    /// Writes both lines of the sample to the selected destination.
    /// </summary>
    /// <param name="output">The stream to write to.</param>
    /// <param name="firstLine">The first line of the sample.</param>
    public static async Task WriteAsync(Stream output, string firstLine)
    {
        await output.WriteAsync(Encoding.UTF8.GetBytes(firstLine + "\n"));
        await output.WriteAsync("Write completed.\n"u8.ToArray());
    }
}
