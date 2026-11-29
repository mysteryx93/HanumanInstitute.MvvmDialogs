using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis.Text;

namespace HanumanInstitute.MvvmDialogs.Generators.Tests;

// Compiles test consumers and the library assemblies they reference.
internal static class ConsumerCompilation
{
    private const string ViewContracts = """
                                         using System;

                                         namespace System.Windows
                                         {
                                             public class Window { }
                                         }
                                         namespace Microsoft.UI.Xaml
                                         {
                                             public class FrameworkElement { }
                                             public class Window { }
                                         }
                                         namespace HanumanInstitute.MvvmDialogs.WinUI
                                         {
                                             public class GeneratedViewLocatorBase
                                             {
                                                 public static void RegisterGenerated(Type model, ViewDefinition view) { }
                                             }
                                         }
                                         namespace HanumanInstitute.MvvmDialogs.Uno
                                         {
                                             public class GeneratedViewLocatorBase
                                             {
                                                 public static void RegisterGenerated(Type model, ViewDefinition view) { }
                                             }
                                         }
                                         namespace Microsoft.Maui.Controls
                                         {
                                             public class View { }
                                             public class Window { }
                                         }
                                         namespace HanumanInstitute.MvvmDialogs.Maui
                                         {
                                             public class GeneratedViewLocatorBase
                                             {
                                                 public static void RegisterGenerated(Type model, ViewDefinition view) { }
                                             }
                                         }
                                         namespace Avalonia.Controls
                                         {
                                             public class Control { }
                                             public class Window : Control { }
                                             public class UserControl : Control { }
                                         }
                                         namespace HanumanInstitute.MvvmDialogs
                                         {
                                             public interface IView { }

                                             public struct ViewDefinition
                                             {
                                                 public ViewDefinition(Type type, Func<object> create) { }
                                             }
                                         }
                                         namespace HanumanInstitute.MvvmDialogs.Wpf
                                         {
                                             public class GeneratedViewLocatorBase
                                             {
                                                 public static void RegisterGenerated(Type model, ViewDefinition view) { }
                                             }
                                         }
                                         namespace HanumanInstitute.MvvmDialogs.Avalonia
                                         {
                                             public class GeneratedViewLocatorBase
                                             {
                                                 public static void RegisterGenerated(Type model, ViewDefinition view, bool navigation) { }
                                             }
                                         }
                                         """;

    private static readonly MetadataReference s_coreLibrary = MetadataReference.CreateFromFile(typeof(object).Assembly.Location);

    // Represents the platform contracts used by generated view registrations.
    internal static MetadataReference Platforms { get; } = BuildLibrary("Platforms", ViewContracts);

    // Builds a metadata reference with the supplied declarations.
    internal static MetadataReference BuildLibrary(string name, string source, params MetadataReference[] references)
    {
        var compilation = Create(name, source, references);
        using var assembly = new MemoryStream();
        var result = compilation.Emit(assembly);
        Assert.True(result.Success, string.Join("\n", result.Diagnostics));
        return MetadataReference.CreateFromImage(assembly.ToArray());
    }

    // Runs the generator and compiles the consumer with the registered factories.
    internal static AppCompilationResult BuildApp(
        string source,
        string? mappings = null,
        bool warningsAsErrors = true,
        params MetadataReference[] libraries)
    {
        var app = Create("Consumer", source, libraries.Prepend(Platforms))
            .WithOptions(
                new(
                    OutputKind.DynamicallyLinkedLibrary,
                    generalDiagnosticOption: warningsAsErrors ? ReportDiagnostic.Error : ReportDiagnostic.Default));
        var files = mappings is null ? [] : ImmutableArray.Create<AdditionalText>(new MappingFile(mappings));
        var driver = CSharpGeneratorDriver.Create([new ViewLocatorGenerator().AsSourceGenerator()], files);
        driver = (CSharpGeneratorDriver)driver.RunGeneratorsAndUpdateCompilation(app, out var generated, out _);
        var compilation = generated.Emit(Stream.Null);
        var errors = compilation.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToArray();
        return new(driver.GetRunResult(), errors);
    }

    // Creates a separate compilation that can refer to emitted library metadata.
    private static CSharpCompilation Create(string name, string source, IEnumerable<MetadataReference> references) =>
        CSharpCompilation.Create(
            name,
            [CSharpSyntaxTree.ParseText(source)],
            references.Prepend(s_coreLibrary),
            new(OutputKind.DynamicallyLinkedLibrary));

    // Captures the generator output and compiler errors for the consumer app.
    internal class AppCompilationResult(GeneratorDriverRunResult generator, Diagnostic[] compilerErrors)
    {
        // Gets the generator run result.
        internal GeneratorDriverRunResult Generator { get; } = generator;

        // Gets the errors from compiling the generated app.
        internal Diagnostic[] CompilerErrors { get; } = compilerErrors;
    }

    private class MappingFile(string content) : AdditionalText
    {
                public override string Path => "ViewLocator.json";

                public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(content);
    }
}
