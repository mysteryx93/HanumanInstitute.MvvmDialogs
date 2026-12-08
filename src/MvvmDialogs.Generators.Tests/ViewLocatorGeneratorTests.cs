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

        Assert.Empty(result.Generator.Diagnostics);
        Assert.Empty(result.CompilerErrors);
        var output = Assert.Single(result.Generator.GeneratedTrees).ToString();
        Assert.Contains("new global::AvailableWindow()", output);
        Assert.DoesNotContain("RetiredWindow", output);
    }

    [Theory]
    [InlineData("[System.Diagnostics.CodeAnalysis.Experimental(\"UI0001\")] public class PreviewWindow : Avalonia.Controls.Window { }")]
    [InlineData("public class PreviewWindow : Avalonia.Controls.Window { [System.Diagnostics.CodeAnalysis.Experimental(\"UI0001\")] public PreviewWindow() {} }")]
    public void Generate_ExperimentalWindow_CompilesWithStandardWarnings(string view)
    {
        var source = AvailablePair + "\npublic class PreviewViewModel { }\n" + view;

        var result = ConsumerCompilation.BuildApp(source, warningsAsErrors: false);

        Assert.Empty(result.Generator.Diagnostics);
        Assert.Empty(result.CompilerErrors);
        var output = Assert.Single(result.Generator.GeneratedTrees).ToString();
        Assert.Contains("new global::AvailableWindow()", output);
        Assert.DoesNotContain("PreviewWindow", output);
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

        Assert.Empty(result.Generator.Diagnostics);
        Assert.Empty(result.CompilerErrors);
        var output = Assert.Single(result.Generator.GeneratedTrees).ToString();
        Assert.Contains("new global::AvailableWindow()", output);
        Assert.DoesNotContain("PreviewWindow", output);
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

        Assert.Empty(result.Generator.Diagnostics);
        Assert.Empty(result.CompilerErrors);
        var output = Assert.Single(result.Generator.GeneratedTrees).ToString();
        Assert.Contains("new global::Views.EditWindow()), false", output);
        Assert.Contains("new global::Views.EditView()), true", output);
    }

    [Theory]
    [InlineData("Window", "false")]
    [InlineData("UserControl", "true")]
    public void Generate_StandaloneAvaloniaView_RegistersItsDisplayMode(string baseType, string navigation)
    {
        var source = $$"""
                       namespace App.ViewModels { public class EditViewModel { } }
                       namespace App.Views { public class EditView : Avalonia.Controls.{{baseType}} { } }
                       """;

        var result = ConsumerCompilation.BuildApp(source);

        Assert.Empty(result.Generator.Diagnostics);
        Assert.Empty(result.CompilerErrors);
        var output = Assert.Single(result.Generator.GeneratedTrees).ToString();
        var registration = Assert.Single(output.Split('\n'), x => x.Contains("new global::App.Views.EditView()"));
        Assert.EndsWith($"), {navigation});", registration.TrimEnd('\r'));
    }

    [Theory]
    [InlineData("Microsoft.UI.Xaml.FrameworkElement", "WinUI", "Uno")]
    [InlineData("Microsoft.UI.Xaml.Window", "WinUI", "Uno")]
    [InlineData("Microsoft.Maui.Controls.View", "Maui")]
    [InlineData("Microsoft.Maui.Controls.Window", "Maui")]
    [InlineData("HanumanInstitute.MvvmDialogs.IView", "Wpf", "WinUI", "Uno", "Maui")]
    public void Generate_MappedView_RegistersWithPlatformLocators(string baseType, params string[] platforms)
    {
        var source = $$"""
                       namespace ViewModels { public class EditViewModel { } }
                       namespace Views { public class EditView : {{baseType}} { } }
                       """;

        var result = ConsumerCompilation.BuildApp(source);

        Assert.Empty(result.Generator.Diagnostics);
        Assert.Empty(result.CompilerErrors);
        var output = Assert.Single(result.Generator.GeneratedTrees).ToString();
        foreach (var platform in platforms)
        {
            Assert.Contains(
                $"global::HanumanInstitute.MvvmDialogs.{platform}.GeneratedViewLocatorBase.RegisterGenerated(typeof(global::ViewModels.EditViewModel), new global::HanumanInstitute.MvvmDialogs.ViewDefinition(typeof(global::Views.EditView), static () => new global::Views.EditView()));",
                output);
        }
    }

    [Fact]
    public void Generate_ExactFrameworkView_RegistersFactory()
    {
        const string source = "namespace Models { public class UserControl { } }";
        const string mappings = """
                                [{ "viewModelNamespace": "Models", "viewNamespace": "Avalonia.Controls", "viewAssembly": "Platforms" }]
                                """;

        var result = ConsumerCompilation.BuildApp(source, mappings);

        Assert.Empty(result.Generator.Diagnostics);
        Assert.Empty(result.CompilerErrors);
        var output = Assert.Single(result.Generator.GeneratedTrees).ToString();
        Assert.Contains("new global::Avalonia.Controls.UserControl()), true", output);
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

        Assert.Empty(result.Generator.Diagnostics);
        Assert.Empty(result.CompilerErrors);
        var output = Assert.Single(result.Generator.GeneratedTrees).ToString();
        Assert.Contains("new global::AvailableWindow()", output);
        Assert.Contains("typeof(global::Billing.Models.Invoices.InvoiceViewModel)", output);
        Assert.Contains("new global::Billing.Views.Invoices.InvoiceWindow()), false", output);
        Assert.Contains("new global::Billing.Views.Invoices.InvoiceView()), true", output);
        Assert.Contains("new global::App.Editors.CustomerView()", output);
        Assert.DoesNotContain("PreviewView", output);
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

        var diagnostic = Assert.Single(result.Generator.Diagnostics);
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

        var diagnostic = Assert.Single(result.Generator.Diagnostics);
        Assert.Equal("MVD003", diagnostic.Id);
        Assert.Equal("ViewLocator.json", diagnostic.Location.GetLineSpan().Path);
        Assert.Contains("new global::AvailableWindow()", Assert.Single(result.Generator.GeneratedTrees).ToString());
    }
}
