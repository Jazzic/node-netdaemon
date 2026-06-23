using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Engine.Compilation;

/// <summary>
/// Compiles inline C# "function node" snippets into a delegate. Results are cached by snippet hash so
/// recompiling the same code is free; each distinct snippet is loaded into its own collectible
/// <see cref="AssemblyLoadContext"/> so it can be reclaimed. Throws
/// <see cref="FunctionCompilationException"/> with diagnostics on failure.
/// </summary>
public sealed class FunctionNodeCompiler : IFunctionNodeCompiler, IDisposable
{
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new(StringComparer.Ordinal);

    private sealed record CacheEntry(Func<FlowMessage, FlowMessage?> Func, FunctionLoadContext Context);

    /// <inheritdoc />
    public Func<FlowMessage, FlowMessage?> Compile(string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        var hash = Hash(code);
        return _cache.GetOrAdd(hash, _ => CompileCore(code, hash)).Func;
    }

    /// <inheritdoc />
    public void Clear()
    {
        foreach (var entry in _cache.Values)
            entry.Context.Unload();
        _cache.Clear();
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    /// <summary>Disposes the compiler, unloading all cached compilations.</summary>
    public void Dispose() => Clear();

    private static CacheEntry CompileCore(string code, string hash)
    {
        var source = $$"""
            using System;
            using System.Linq;
            using System.Collections.Generic;
            using NetDaemon.Flows.Abstractions;

            public static class FlowFunction
            {
                public static FlowMessage? Run(FlowMessage msg)
                {
                    {{code}}
                }
            }
            """;

        var tree = CSharpSyntaxTree.ParseText(source);
        var references = GetReferences();
        var compilation = CSharpCompilation.Create(
            $"flowfn_{hash[..8]}",
            [tree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        using var peStream = new MemoryStream();
        var emit = compilation.Emit(peStream);
        if (!emit.Success)
        {
            var errors = emit.Diagnostics
                .Where(d => d.Severity == DiagnosticSeverity.Error)
                .Select(d => d.ToString())
                .ToList();
            throw new FunctionCompilationException(errors);
        }

        peStream.Seek(0, SeekOrigin.Begin);
        var context = new FunctionLoadContext();
        var assembly = context.LoadFromStream(peStream);
        var method = assembly.GetType("FlowFunction")!.GetMethod("Run")!;
        var func = method.CreateDelegate<Func<FlowMessage, FlowMessage?>>();
        return new CacheEntry(func, context);
    }

    private static List<MetadataReference> GetReferences()
    {
        var locations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var references = new List<MetadataReference>();

        void Add(string? location)
        {
            if (!string.IsNullOrEmpty(location) && locations.Add(location))
                references.Add(MetadataReference.CreateFromFile(location));
        }

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            if (!assembly.IsDynamic)
                Add(assembly.Location);

        Add(typeof(FlowMessage).Assembly.Location);
        return references;
    }

    private static string Hash(string code)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(code));
        return Convert.ToHexStringLower(bytes);
    }
}

/// <summary>A collectible load context so compiled function snippets can be unloaded.</summary>
internal sealed class FunctionLoadContext : AssemblyLoadContext
{
    public FunctionLoadContext() : base(isCollectible: true)
    {
    }

    protected override Assembly? Load(AssemblyName assemblyName) => null;
}
