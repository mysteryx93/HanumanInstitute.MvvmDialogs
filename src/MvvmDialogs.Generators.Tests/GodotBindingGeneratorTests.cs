using System;
using HanumanInstitute.MvvmDialogs.Godot.Generators;

namespace HanumanInstitute.MvvmDialogs.Generators.Tests;

/// <summary>
/// Compiles declarations against the public runtime and reports mistakes at the game source.
/// </summary>
public class GodotBindingGeneratorTests
{
    private const string View = """
        #nullable enable
        using Godot;
        using HanumanInstitute.MvvmDialogs.Godot;
        public class State { public string Name { get; set; } = ""; }
        public class Model { public State? Selection { get; set; } public int Count { get; } }
        [BindView(typeof(Model))]
        public partial class PanelView : Control
        {
            DECLARATION
        }
        """;

    [Theory]
    [InlineData("[BindTo(\"Selection.Missing\")] Label Field => new();", "Missing", "MVDG002")]
    [InlineData("[BindTo(\"Count\", Target = \"Value\")] SpinBox Field => new();", "setters", "MVDG002")]
    [InlineData("[BindCommand(\"Selection.Name\")] Button Field => new();", "ICommand", "MVDG003")]
    [InlineData("[BindTo(\"Count\")] Label Field => new();", "converter", "MVDG002")]
    [InlineData("[ItemsSource(\"Count\", \"res://Row.tscn\")] VBoxContainer Field => new();", "IReadOnlyList", "MVDG004")]
    public void Generate_InvalidBinding_DiagnosesDeclaration(string declaration, string reason, string id)
    {
        var source = View.Replace("DECLARATION", declaration);

        var errors = Compile(source);

        var diagnostic = Assert.Single(errors, d => d.Id == id);
        Assert.Contains(reason, diagnostic.GetMessage());
        Assert.True(diagnostic.Location.IsInSource);
    }

    [Fact]
    public void Generate_InheritedEventPath_Compiles()
    {
        var source = View.Replace("public class State {", "public class Signals { public event System.Action<int>? Hit; } public class State : Signals {")
            .Replace("DECLARATION", "[Subscribe(\"Selection.Hit\")] void OnHit(int damage) { }");

        var errors = Compile(source);

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("[Subscribe(\"Missing.Hit\")] void OnHit() { }", "Missing")]
    [InlineData("[Subscribe(\"Selection.Name\")] void OnHit() { }", "event")]
    [InlineData("[Subscribe(\"Count.Hit\")] void OnHit() { }", "reference-type")]
    public void Generate_InvalidEventPath_DiagnosesDeclaration(string declaration, string reason)
    {
        var source = View.Replace("DECLARATION", declaration);

        var errors = Compile(source);

        var diagnostic = Assert.Single(errors, d => d.Id == "MVDG005");
        Assert.Contains(reason, diagnostic.GetMessage());
        Assert.True(diagnostic.Location.IsInSource);
    }

    [Fact]
    public void Generate_DisplayConverterOnToggle_DiagnosesMissingConvertBack()
    {
        var source = View.Replace("DECLARATION",
            "[BindTo(\"Selection.Name\", Converter=typeof(StringToBoolConverter))] CheckButton Toggle => new();");

        var errors = Compile(source);

        Assert.Contains(errors, d => d.Id == "MVDG002" && d.GetMessage().Contains("ConvertBack"));
    }

    [Fact]
    public void Generate_UnannotatedView_DiagnosesMissingModel()
    {
        var source = View.Replace("[BindView(typeof(Model))]", "")
            .Replace("DECLARATION", "[BindTo(\"Selection.Name\")] Label Caption => new();");

        var errors = Compile(source);

        Assert.Contains(errors, d => d.Id == "MVDG001" && d.GetMessage().Contains("BindView"));
    }

    [Fact]
    public void Generate_PeerGeneratedProperty_CompilesConsumer()
    {
        var source = View.Replace("public class Model", "public partial class Model")
            .Replace("DECLARATION", "[BindTo(nameof(Model.PlayerName))] LineEdit NameEdit => new();");
        const string peerModel = "public partial class Model { public string PlayerName { get; set; } = string.Empty; }";

        var errors = Compile(source, peerModel);

        Assert.Empty(errors);
    }

    [Fact]
    public void Generate_NestedEditablePath_CompilesConsumer()
    {
        var source = View.Replace("DECLARATION", "[BindTo(\"Selection.Name\")] LineEdit Field => new();");

        var errors = Compile(source);

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("[BindCommand(\"Run\", Signal=\"Missing\")] LineEdit Input => new();", "MVDG003")]
    [InlineData("[BindTo(\"Selection.Name\", Signal=\"Missing\")] LineEdit Input => new();", "MVDG002")]
    [InlineData("[Subscribe(\"Presented\")] void Draw(string wrong) { }", "MVDG005")]
    [InlineData("[ItemsSource(\"Rows\", \"row\", ItemCommand=\"Use\")] VBoxContainer Items => new();", "MVDG004")]
    public void Generate_InvalidEventOrParameter_ReportsSpecificDiagnostic(string declaration, string id)
    {
        const string commandContract = "namespace CommunityToolkit.Mvvm.Input { public interface IRelayCommand<T> : System.Windows.Input.ICommand {} }";
        var source = View.Replace("DECLARATION", declaration).Replace("public int Count", """
            public event System.Action<int>? Presented;
            public System.Windows.Input.ICommand Run => null!;
            public string[] Rows => [];
            public CommunityToolkit.Mvvm.Input.IRelayCommand<int> Use => null!;
            public int Count
            """) + commandContract;

        Assert.Single(Compile(source), x => x.Id == id);
    }

    [Theory]
    [InlineData("SelectedItem=\"ReadOnlySelection\"", "setter")]
    [InlineData("ItemCommand=\"Select\", ItemValuePath=\"Name\"", "SelectedItem")]
    [InlineData("ItemCommand=\"Select\", SelectedItem=\"Count\"", "must accept")]
    public void Generate_InvalidRowSelection_ReportsDeclaration(string options, string reason)
    {
        var source = View.Replace("public int Count", "public State? ReadOnlySelection => Selection; public State[] Rows => []; public System.Windows.Input.ICommand Select => null!; public int Count")
            .Replace("DECLARATION", $"[ItemsSource(\"Rows\", \"row\", {options})] VBoxContainer Items => new();");

        var diagnostic = Assert.Single(Compile(source), d => d.Id == "MVDG004");
        Assert.Contains(reason, diagnostic.GetMessage());
    }

    [Fact]
    public void Generate_ReadOnlyHudAndCustomEdit_Compile()
    {
        var source = View.Replace("public int Count", "public Texture2D? Icon => null; public int Count")
            .Replace("DECLARATION", """
                [BindTo("Count")] ProgressBar Health => new();
                [BindTo("Count")] TextureProgressBar Stamina => new();
                [BindTo("Icon")] TextureRect Image => new();
                [BindTo("Selection.Name", Signal=nameof(LineEdit.TextSubmitted))] LineEdit Input => new();
                """);

        Assert.Empty(Compile(source));
    }

    [Fact]
    public void Generate_MissingSceneProperty_ReportsSceneLine()
    {
        var scene = new SceneText("""
            [gd_scene format=3]
            [node name="Panel" type="Control"]
            metadata/mvvm_model="Model"
            [node name="Caption" type="Label" parent="."]
            metadata/mvvm_bind = "Selection.Missing"
            """);

        var diagnostic = Assert.Single(Compile(View.Replace("DECLARATION", ""), scene: scene),
            d => d.Id == "MVDG006");

        Assert.Contains("Missing", diagnostic.GetMessage());
        Assert.Equal(scene.Path, diagnostic.Location.GetLineSpan().Path);
        Assert.Equal(4, diagnostic.Location.GetLineSpan().StartLinePosition.Line);
    }

    [Fact]
    public void Generate_UnknownSceneMode_NamesTheMode()
    {
        var scene = new SceneText("""
            [gd_scene format=3]
            [node name="Panel" type="Control"]
            metadata/mvvm_model="Model"
            [node name="Caption" type="LineEdit" parent="."]
            metadata/mvvm_bind = "Selection.Name | Mode=Twoway"
            """);

        var diagnostic = Assert.Single(Compile(View.Replace("DECLARATION", ""), scene: scene), d => d.Id == "MVDG006");

        Assert.Contains("Unknown binding mode 'Twoway'", diagnostic.GetMessage());
    }

    private sealed class SceneText(string contents) : AdditionalText
    {
        public override string Path => "/game/Panel.tscn";
        public override Microsoft.CodeAnalysis.Text.SourceText GetText(System.Threading.CancellationToken token = default) =>
            Microsoft.CodeAnalysis.Text.SourceText.From(contents);
    }

    // Load the public assemblies that an ordinary consumer references and compile the generated partial.
    private static Diagnostic[] Compile(string source, string? peerModel = null, AdditionalText? scene = null)
    {
        var assemblies = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Append(typeof(global::Godot.Control).Assembly.Location)
            .Append(typeof(Godot.BindViewAttribute).Assembly.Location)
            .Distinct().Select(x => MetadataReference.CreateFromFile(x));
        var compilation = CSharpCompilation.Create("GodotConsumer", [CSharpSyntaxTree.ParseText(source)], assemblies,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var driver = scene == null ? CSharpGeneratorDriver.Create(new GodotBindingGenerator().AsSourceGenerator())
            : CSharpGeneratorDriver.Create([new SceneBindingGenerator().AsSourceGenerator()], [scene]);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var generated, out var diagnostics);
        if (peerModel != null)
        {
            generated = generated.AddSyntaxTrees(CSharpSyntaxTree.ParseText(peerModel));
        }
        return diagnostics.Concat(generated.GetDiagnostics()).Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
    }
}
