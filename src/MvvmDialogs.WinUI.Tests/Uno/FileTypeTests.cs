using Uno;

namespace HanumanInstitute.MvvmDialogs.WinUI.Tests;

public class FileTypeTests
{
    [Fact]
    public void RegisterFileTypes_SeparateFactories_MergeNormalizedTypesInUno()
    {
        const string key = ".mvvmdialogstest";
        var mimeTypes = WinRTFeatureConfiguration.FileTypes.FileTypeToMimeMapping;
        var appleTypes = WinRTFeatureConfiguration.FileTypes.FileTypeToUTTypeMapping;
        try
        {
            new DialogFactory().RegisterFileTypes(new FileTypeRegistration(" .MvvmDialogsTest ", "application/x-dialog"));
            new DialogFactory().RegisterFileTypes(new FileTypeRegistration("mvvmdialogstest", appleType: "org.test.dialog"));

            Assert.Equal("application/x-dialog", mimeTypes[key]);
            Assert.Equal("org.test.dialog", appleTypes[key]);
        }
        finally
        {
            mimeTypes.Remove(key);
            appleTypes.Remove(key);
        }
    }

    [Fact]
    public void RegisterFileTypes_InvalidBatch_PreservesEarlierMapping()
    {
        const string key = ".mvvmdialogstest";
        var factory = new DialogFactory();
        var types = WinRTFeatureConfiguration.FileTypes.FileTypeToMimeMapping;
        try
        {
            factory.RegisterFileTypes(new FileTypeRegistration(key, "application/original"));

            Action register = () => factory.RegisterFileTypes(new(key, "application/replacement"), new("*", "text/plain"));

            Assert.Throws<ArgumentException>(register);
            Assert.Equal("application/original", types[key]);
        }
        finally
        {
            types.Remove(key);
        }
    }
}
