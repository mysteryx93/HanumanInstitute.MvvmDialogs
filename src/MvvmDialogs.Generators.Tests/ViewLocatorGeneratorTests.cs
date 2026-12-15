using Registration = HanumanInstitute.MvvmDialogs.Generators.Tests.ConsumerCompilation.Registration;

namespace HanumanInstitute.MvvmDialogs.Generators.Tests;

/// <summary>
/// Verifies generated registrations through separate consumer compilations.
/// </summary>
public class ViewLocatorGeneratorTests
{
    private const string AvailablePair = """
                                         public class AvailableViewModel { }
                                         public class AvailableWindow : Avalonia.Controls.Window { }
                                         """;

    [Theory]
    [InlineData("[System.Obsolete] public class RetiredWindow : Avalonia.Controls.Window { }")]
    [InlineData("public class RetiredWindow : Avalonia.Controls.Window { [System.Obsolete] public RetiredWindow() {} }")]
    public void Generate_ObsoleteWindow_CompilesWithWarningsAsErrors(string view)
    {
        var source = AvailablePair + "\npublic class RetiredViewModel { }\n" + view;

        var result = ConsumerCompilation.BuildApp(source);

        Assert.Empty(result.Diagnostics);
        Assert.Equal([new("Avalonia", "AvailableViewModel", "AvailableWindow", "Window")], result.Registrations);
    }

    [Theory]
    [InlineData("[System.Diagnostics.CodeAnalysis.Experimental(\"UI0001\")] public class PreviewWindow : Avalonia.Controls.Window { }")]
    [InlineData("public class PreviewWindow : Avalonia.Controls.Window { [System.Diagnostics.CodeAnalysis.Experimental(\"UI0001\")] public PreviewWindow() {} }")]
    public void Generate_ExperimentalWindow_CompilesWithStandardWarnings(string view)
    {
        var source = AvailablePair + "\npublic class PreviewViewModel { }\n" + view;

        var result = ConsumerCompilation.BuildApp(source, warningsAsErrors: false);

        Assert.Empty(result.Diagnostics);
        Assert.Equal([new("Avalonia", "AvailableViewModel", "AvailableWindow", "Window")], result.Registrations);
    }

    [Fact]
    public void Generate_ExperimentalViewModule_SkipsItsFactory()
    {
        var views = ConsumerCompilation.BuildLibrary(
            "Preview",
            """
            [module: System.Diagnostics.CodeAnalysis.Experimental("UI0001")]
            namespace Views { public class PreviewWindow : Avalonia.Controls.Window { } }
            """,
            ConsumerCompilation.Platforms);
        var source = AvailablePair + "\nnamespace Models { public class PreviewViewModel { } }";
        const string mappings = """
                                [{ "viewAssembly": "Preview", "viewNamespace": "Views", "viewModelNamespace": "Models" }]
                                """;

        var result = ConsumerCompilation.BuildApp(source, mappings, warningsAsErrors: false, libraries: [views]);

        Assert.Empty(result.Diagnostics);
        Assert.Equal([new("Avalonia", "AvailableViewModel", "AvailableWindow", "Window")], result.Registrations);
    }

    [Fact]
    public void Generate_PublicMemberOfLocatorType_CompilesWithDocumentationWarningsAsErrors()
    {
        const string source = """
                              namespace Consumer
                              {
                                  /// <summary>Composition.</summary>
                                  public static class Composition
                                  {
                                      /// <summary>Locator.</summary>
                                      public static AvaloniaGeneratedViewLocator Locator { get; } = new();
                                  }
                              }
                              """;

        var result = ConsumerCompilation.BuildApp(source, documentation: true);

        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Generate_TopLevelModelNamespace_RegistersAvaloniaViews()
    {
        const string source = """
                              namespace ViewModels { public class EditViewModel { } }
                              namespace Views
                              {
                                  public class EditWindow : Avalonia.Controls.Window { }
                                  public class EditView : Avalonia.Controls.UserControl { }
                              }
                              """;

        var result = ConsumerCompilation.BuildApp(source);

        Assert.Empty(result.Diagnostics);
        Assert.Contains(new Registration("Avalonia", "ViewModels.EditViewModel", "Views.EditWindow", "Window"), result.Registrations);
        Assert.Contains(new Registration("Avalonia", "ViewModels.EditViewModel", "Views.EditView", "View"), result.Registrations);
    }

    [Theory]
    [InlineData("Window", "Window")]
    [InlineData("UserControl", "View")]
    public void Generate_StandaloneAvaloniaView_RegistersItsDisplayMode(string baseType, string mode)
    {
        var source = $$"""
                       namespace App.ViewModels { public class EditViewModel { } }
                       namespace App.Views { public class EditView : Avalonia.Controls.{{baseType}} { } }
                       """;

        var result = ConsumerCompilation.BuildApp(source);

        Assert.Empty(result.Diagnostics);
        Assert.Equal([new("Avalonia", "App.ViewModels.EditViewModel", "App.Views.EditView", mode)], result.Registrations);
    }

    [Theory]
    [InlineData("Microsoft.UI.Xaml.FrameworkElement", "WinUI")]
    [InlineData("Microsoft.Maui.Controls.View", "Maui")]
    [InlineData("HanumanInstitute.MvvmDialogs.IView", "Wpf", "WinUI", "Maui")]
    public void Generate_MappedView_RegistersWithPlatformLocators(string baseType, params string[] platforms)
    {
        var source = $$"""
                       namespace ViewModels { public class EditViewModel { } }
                       namespace Views { public class EditView : {{baseType}} { } }
                       """;

        var result = ConsumerCompilation.BuildApp(source);

        Assert.Empty(result.Diagnostics);
        foreach (var platform in platforms)
        {
            Assert.Contains(new Registration(platform, "ViewModels.EditViewModel", "Views.EditView", "View"), result.Registrations);
        }
    }

    [Theory]
    [InlineData("Microsoft.UI.Xaml.Window", "WinUI")]
    [InlineData("Microsoft.Maui.Controls.Window", "Maui")]
    public void Generate_MappedWindow_IsNotRegistered(string baseType, string platform)
    {
        var source = $$"""
                       namespace ViewModels { public class EditViewModel { } }
                       namespace Views { public class EditView : {{baseType}} { } }
                       """;

        var result = ConsumerCompilation.BuildApp(source);

        Assert.Empty(result.Diagnostics);
        Assert.DoesNotContain(result.Registrations, x => x.Platform == platform && x.Model == "ViewModels.EditViewModel");
    }

    [Fact]
    public void Generate_NavigationRootInAppViews_MapsLayoutAndDesktopWindow()
    {
        const string source = """
                              namespace Consumer.Views
                              {
                                  public class NavigationManagerView : Avalonia.Controls.UserControl { }
                                  public class NavigationManagerWindow : Avalonia.Controls.Window { }
                              }
                              """;

        var result = ConsumerCompilation.BuildApp(source);

        Assert.Empty(result.Diagnostics);
        const string model = "HanumanInstitute.MvvmDialogs.Avalonia.Navigation.NavigationManager";
        Assert.Contains(new Registration("Avalonia", model, "Consumer.Views.NavigationManagerView", "View"), result.Registrations);
        Assert.Contains(new Registration("Avalonia", model, "Consumer.Views.NavigationManagerWindow", "Window"), result.Registrations);
    }

    [Fact]
    public void Generate_NavigationWindowAndLayout_MapsBothOnWinUI()
    {
        const string source = """
                              namespace Consumer.Views
                              {
                                  public class NavigationManagerView : Microsoft.UI.Xaml.FrameworkElement { }
                                  public class NavigationManagerWindow : Microsoft.UI.Xaml.Window { }
                              }
                              """;

        var result = ConsumerCompilation.BuildApp(source);

        Assert.Empty(result.Diagnostics);
        const string model = "HanumanInstitute.MvvmDialogs.WinUI.Navigation.NavigationManager";
        Assert.Contains(new Registration("WinUI", model, "Consumer.Views.NavigationManagerView", "View"), result.Registrations);
        Assert.Contains(new Registration("WinUI", model, "Consumer.Views.NavigationManagerWindow", "Window"), result.Registrations);
    }

    [Fact]
    public void Generate_NavigationNamespaceRule_ReplacesAppViewsDefault()
    {
        const string source = """
                              namespace Consumer.Views { public class NavigationManagerView : Avalonia.Controls.UserControl { } }
                              namespace Consumer.Shell { public class NavigationManagerView : Avalonia.Controls.UserControl { } }
                              """;
        const string mappings = """
                                [{ "viewModelNamespace": "HanumanInstitute.MvvmDialogs.Avalonia.Navigation", "viewModelAssembly": "Platforms", "viewNamespace": "Consumer.Shell" }]
                                """;

        var result = ConsumerCompilation.BuildApp(source, mappings);

        Assert.Empty(result.Diagnostics);
        Assert.Equal([new("Avalonia", "HanumanInstitute.MvvmDialogs.Avalonia.Navigation.NavigationManager",
            "Consumer.Shell.NavigationManagerView", "View")], result.Registrations);
    }

    [Fact]
    public void Generate_ModelWithoutSuffix_AppendsViewSuffix()
    {
        const string source = """
                              namespace Consumer.ViewModels { public class Settings { } }
                              namespace Consumer.Views { public class SettingsView : Avalonia.Controls.UserControl { } }
                              """;

        var result = ConsumerCompilation.BuildApp(source);

        Assert.Empty(result.Diagnostics);
        Assert.Equal([new("Avalonia", "Consumer.ViewModels.Settings", "Consumer.Views.SettingsView", "View")], result.Registrations);
    }

    [Fact]
    public void Generate_ExactFrameworkView_RegistersFactory()
    {
        const string source = "namespace Models { public class UserControl { } }";
        const string mappings = """
                                [{ "viewModelNamespace": "Models", "viewNamespace": "Avalonia.Controls", "viewAssembly": "Platforms", "suffixView": "" }]
                                """;

        var result = ConsumerCompilation.BuildApp(source, mappings);

        Assert.Empty(result.Diagnostics);
        Assert.Equal([new("Avalonia", "Models.UserControl", "Avalonia.Controls.UserControl", "View")], result.Registrations);
    }

    [Fact]
    public void Generate_MultipleLibraryRules_CompilesFactoriesInApp()
    {
        var models = ConsumerCompilation.BuildLibrary(
            "Models",
            """
            namespace Billing.Models.Invoices { public class InvoiceViewModel { } }
            namespace Customer.Models { public class CustomerViewModel { } public class PreviewViewModel { } }
            """);
        var views = ConsumerCompilation.BuildLibrary(
            "Billing.Views",
            """
            namespace Billing.Views.Invoices
            {
                public class InvoiceWindow : Avalonia.Controls.Window { }
                public class InvoiceView : Avalonia.Controls.UserControl { }
            }
            """,
            ConsumerCompilation.Platforms);
        var customerViews = ConsumerCompilation.BuildLibrary(
            "Customer.Views",
            """
            namespace Customer.Views
            {
                [System.Diagnostics.CodeAnalysis.Experimental("UI0001")]
                public class PreviewView : System.Windows.Window { }
            }
            """,
            ConsumerCompilation.Platforms);
        const string source = AvailablePair + """

                                              namespace App.Editors { public class CustomerView : System.Windows.Window { } }
                                              """;
        const string mappings = """
                                [
                                  {
                                    "viewAssembly": "Billing.Views",
                                    "viewNamespace": "Billing.Views",
                                    "viewModelAssembly": "Models",
                                    "viewModelNamespace": "Billing.Models"
                                  },
                                  {
                                    "viewNamespace": "App.Editors",
                                    "viewModelAssembly": "Models",
                                    "viewModelNamespace": "Customer.Models"
                                  },
                                  {
                                    "viewAssembly": "Customer.Views",
                                    "viewNamespace": "Customer.Views",
                                    "viewModelAssembly": "Models",
                                    "viewModelNamespace": "Customer.Models"
                                  }
                                ]
                                """;

        var result = ConsumerCompilation.BuildApp(source, mappings, libraries: [models, views, customerViews]);

        Assert.Empty(result.Diagnostics);
        const string invoice = "Billing.Models.Invoices.InvoiceViewModel";
        Assert.Contains(new Registration("Avalonia", "AvailableViewModel", "AvailableWindow", "Window"), result.Registrations);
        Assert.Contains(new Registration("Avalonia", invoice, "Billing.Views.Invoices.InvoiceWindow", "Window"), result.Registrations);
        Assert.Contains(new Registration("Avalonia", invoice, "Billing.Views.Invoices.InvoiceView", "View"), result.Registrations);
        Assert.Contains(new Registration("Wpf", "Customer.Models.CustomerViewModel", "App.Editors.CustomerView", "View"), result.Registrations);
        Assert.DoesNotContain(result.Registrations, x => x.Model == "Customer.Models.PreviewViewModel");
    }

    [Fact]
    public void Generate_ConflictingRules_ReportsBuildError()
    {
        const string source = """
                              namespace Models { public class EditViewModel { } }
                              namespace First { public class EditWindow : Avalonia.Controls.Window { } }
                              namespace Second { public class EditWindow : Avalonia.Controls.Window { } }
                              """;
        const string mappings = """
                                [
                                  { "viewNamespace": "First", "viewModelNamespace": "Models" },
                                  { "viewNamespace": "Second", "viewModelNamespace": "Models" }
                                ]
                                """;

        var result = ConsumerCompilation.BuildApp(source, mappings);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("MVD004", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Contains("First.EditWindow", diagnostic.GetMessage());
        Assert.Contains("Second.EditWindow", diagnostic.GetMessage());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \t\r\n")]
    [InlineData("[{")]
    [InlineData("""[{ "viewNamespace": "App", "viewModelNamesapce": "Models" }]""")]
    [InlineData("""[{ "viewAssembly": "Unknown", "viewNamespace": "App", "viewModelNamespace": "App" }]""")]
    public void Generate_InvalidConfiguration_ReportsFileDiagnostic(string mappings)
    {
        const string source = AvailablePair + "\nnamespace App { public class EditViewModel { } }";

        var result = ConsumerCompilation.BuildApp(source, mappings);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("MVD003", diagnostic.Id);
        Assert.Equal("ViewLocator.json", diagnostic.Location.GetLineSpan().Path);
        Assert.Equal([new("Avalonia", "AvailableViewModel", "AvailableWindow", "Window")], result.Registrations);
    }
}
