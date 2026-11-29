#if WINDOWS
using Microsoft.Maui.Handlers;
#endif

namespace MvvmDialogs.Samples.Maui;

// Gives the sample apps a compact checkbox beside their separate captions.
internal static class CheckBoxSizing
{
    // Applies the compact default to the app's Windows checkboxes.
    internal static void UseCompactCheckBoxes()
    {
#if WINDOWS
        CheckBoxHandler.Mapper.AppendToMapping(
            nameof(CheckBoxSizing),
            static (_, view) =>
            {
                if (view is CheckBox checkBox)
                {
                    if (checkBox.MinimumWidthRequest < 0)
                    {
                        checkBox.MinimumWidthRequest = 0;
                    }
                    if (checkBox.WidthRequest < 0)
                    {
                        checkBox.WidthRequest = 32;
                    }
                }
            });
#endif
    }
}
