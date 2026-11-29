namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <summary>
/// Returns whether a navigation view can close. The host awaits the result before removing the page.
/// </summary>
public delegate Task<bool> ViewClosingHandler(IView dialog);
