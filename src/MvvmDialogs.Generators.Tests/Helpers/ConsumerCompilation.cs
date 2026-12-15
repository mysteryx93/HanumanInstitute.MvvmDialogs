using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Threading;
using Microsoft.CodeAnalysis.Text;

namespace HanumanInstitute.MvvmDialogs.Generators.Tests;

public static class ConsumerCompilation
{
    private const string ViewContracts = """
        using System;
        using System.Collections.Generic;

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
                public static void RegisterGenerated(Type model, ViewDefinition view) =>
                    Registrations.Add("WinUI", model, view, "View");
                public static void RegisterGeneratedWindow(Type model, ViewDefinition view) =>
                    Registrations.Add("WinUI", model, view, "Window");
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
                public static void RegisterGenerated(Type model, ViewDefinition view) =>
                    Registrations.Add("Maui", model, view, "View");
                public static void RegisterGeneratedWindow(Type model, ViewDefinition view) =>
                    Registrations.Add("Maui", model, view, "Window");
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

            public interface INavigationHistory { }

            public readonly struct ViewDefinition(Type type, Func<object> create)
            {
                public Type Type { get; } = type;
                public Func<object> Create { get; } = create;
            }

            public static class Registrations
            {
                public static List<(string Platform, string Model, string View, string Mode)> Entries { get; } = new();

                public static void Add(string platform, Type model, ViewDefinition view, string mode)
                {
                    var built = view.Create().GetType();
                    if (built != view.Type)
                        throw new InvalidOperationException($"Factory for {model} declared {view.Type} and created {built}.");

                    Entries.Add((platform, model.FullName, view.Type.FullName, mode));
                }
            }
        }
        namespace HanumanInstitute.MvvmDialogs.Wpf
        {
            public class GeneratedViewLocatorBase
            {
                public static void RegisterGenerated(Type model, ViewDefinition view) =>
                    Registrations.Add("Wpf", model, view, "View");
            }
        }
        namespace HanumanInstitute.MvvmDialogs.Avalonia.Navigation
        {
            public class NavigationManager : HanumanInstitute.MvvmDialogs.INavigationHistory { }
        }
        namespace HanumanInstitute.MvvmDialogs.WinUI.Navigation
        {
            public class NavigationManager : HanumanInstitute.MvvmDialogs.INavigationHistory { }
        }
        namespace HanumanInstitute.MvvmDialogs.Avalonia
        {
            public class GeneratedViewLocatorBase
            {
                public static void RegisterGenerated(Type model, ViewDefinition view, bool navigation) =>
                    Registrations.Add("Avalonia", model, view, navigation ? "View" : "Window");
            }
        }
        """;

    private static readonly MetadataReference s_coreLibrary = MetadataReference.CreateFromFile(typeof(object).Assembly.Location);

    public static TestAssembly Platforms { get; } = BuildLibrary("Platforms", ViewContracts);

    public static TestAssembly BuildLibrary(string name, string source, params TestAssembly[] references)
    {
        var compilation = Create(name, source, references);
        using var image = new MemoryStream();
        var result = compilation.Emit(image, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        return new(image.ToArray());
    }

    public static AppCompilationResult BuildApp(
        string source, string? mappings = null, bool warningsAsErrors = true, bool documentation = false, params TestAssembly[] libraries)
    {
        var references = libraries.Prepend(Platforms).ToArray();
        var parseOptions = CSharpParseOptions.Default.WithDocumentationMode(documentation ? DocumentationMode.Diagnose : DocumentationMode.Parse);
        var app = Create("Consumer", source, references, parseOptions)
            .WithOptions(new(OutputKind.DynamicallyLinkedLibrary,
                generalDiagnosticOption: warningsAsErrors ? ReportDiagnostic.Error : ReportDiagnostic.Default));
        var files = mappings is null ? [] : ImmutableArray.Create<AdditionalText>(new MappingFile(mappings));
        var driver = CSharpGeneratorDriver.Create([new ViewLocatorGenerator().AsSourceGenerator()], files, parseOptions);
        driver.RunGeneratorsAndUpdateCompilation(app, out var generated, out var diagnostics, TestContext.Current.CancellationToken);
        using var image = new MemoryStream();
        var result = generated.Emit(image, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        image.Position = 0;
        return new(diagnostics, ReadRegistrations(image, references));
    }

    private static CSharpCompilation Create(string name, string source, IEnumerable<TestAssembly> references, CSharpParseOptions? parseOptions = null) =>
        CSharpCompilation.Create(
            name,
            [CSharpSyntaxTree.ParseText(source, parseOptions)],
            references.Select(x => x.Reference).Prepend(s_coreLibrary),
            new(OutputKind.DynamicallyLinkedLibrary));

    private static Registration[] ReadRegistrations(Stream image, TestAssembly[] references)
    {
        var context = new AssemblyLoadContext("Generated locator test", isCollectible: true);
        try
        {
            using var platforms = new MemoryStream(Platforms.Image);
            var registry = context.LoadFromStream(platforms).GetType("HanumanInstitute.MvvmDialogs.Registrations")!;
            foreach (var library in references.Skip(1))
            {
                using var stream = new MemoryStream(library.Image);
                context.LoadFromStream(stream);
            }

            var consumer = context.LoadFromStream(image);
            RuntimeHelpers.RunModuleConstructor(consumer.ManifestModule.ModuleHandle);

            var entries = (List<(string Platform, string Model, string View, string Mode)>)registry.GetProperty("Entries")!.GetValue(null)!;
            return entries.Select(x => new Registration(x.Platform, x.Model, x.View, x.Mode)).ToArray();
        }
        finally
        {
            context.Unload();
        }
    }

    public record TestAssembly(byte[] Image)
    {
        public MetadataReference Reference { get; } = MetadataReference.CreateFromImage(Image);
    }

    public record Registration(string Platform, string Model, string View, string Mode);

    public record AppCompilationResult(ImmutableArray<Diagnostic> Diagnostics, Registration[] Registrations);

    private class MappingFile(string content) : AdditionalText
    {
        public override string Path => "ViewLocator.json";

        public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(content);
    }
}
