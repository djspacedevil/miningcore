using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Miningcore.Native;
using Xunit;

namespace Miningcore.Tests.Native;

public class NativeLibraryTests
{
    [Theory]
    [InlineData("libcryptonote")]
    [InlineData("libdero")]
    [InlineData("libmultihash")]
    [InlineData("libzanonote")]
    public void Linux_Library_Provides_All_Declared_Entry_Points(string library)
    {
        if(!OperatingSystem.IsLinux())
            return;

        var assembly = typeof(Multihash).Assembly;
        var imports = assembly.GetTypes()
            .SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.Public |
                BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            .Select(method => method.GetCustomAttribute<DllImportAttribute>())
            .Where(import => import?.Value == library)
            .ToArray();

        Assert.NotEmpty(imports);
        var handle = NativeLibrary.Load(library, assembly, null);
        try
        {
            foreach(var import in imports)
                Assert.True(NativeLibrary.TryGetExport(handle, import.EntryPoint, out _),
                    $"Missing {import.EntryPoint} in {library}");
        }
        finally
        {
            NativeLibrary.Free(handle);
        }
    }
}
