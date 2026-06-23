using System.Reactive.Subjects;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using NetDaemon.Flows.Abstractions;
using NetDaemon.Flows.Engine.Compilation;
using NetDaemon.Flows.Nodes;
using NetDaemon.Flows.Tests.Nodes;

namespace NetDaemon.Flows.Tests.Engine;

public class FunctionNodeTests
{
    [Fact]
    public void CompilerRunsSnippetAndTransformsPayload()
    {
        using var compiler = new FunctionNodeCompiler();
        var run = compiler.Compile("return msg.WithPayload(((string)msg.Payload!).ToUpperInvariant());");

        var result = run(new FlowMessage("hello"));

        result!.PayloadAs<string>().Should().Be("HELLO");
    }

    [Fact]
    public void CompilerReturnsSameDelegateForSameCode()
    {
        using var compiler = new FunctionNodeCompiler();

        var a = compiler.Compile("return msg;");
        var b = compiler.Compile("return msg;");

        a.Should().BeSameAs(b, "results are cached by snippet hash");
    }

    [Fact]
    public void CompilerThrowsWithDiagnosticsOnError()
    {
        using var compiler = new FunctionNodeCompiler();

        var act = () => compiler.Compile("this is not valid c#;");

        act.Should().Throw<FunctionCompilationException>()
            .Which.Diagnostics.Should().NotBeEmpty();
    }

    [Fact]
    public void FunctionNodeAppliesSnippetToStream()
    {
        using var compiler = new FunctionNodeCompiler();
        var services = new ServiceCollection();
        services.AddSingleton<IFunctionNodeCompiler>(compiler);
        var ctx = new TestNodeContext(services.BuildServiceProvider(),
            new JsonObject { ["code"] = "return msg.WithPayload(\"mapped\");" });

        var node = new FunctionNode();
        var input = new Subject<FlowMessage>();
        var outputs = node.Build(ctx, [input]);
        var received = new List<string?>();
        outputs[0].Subscribe(m => received.Add(m.PayloadAs<string>()));

        input.OnNext(new FlowMessage("in"));

        received.Should().Equal("mapped");
    }

    [Fact]
    public void FunctionNodeDropsMessageWhenSnippetReturnsNull()
    {
        using var compiler = new FunctionNodeCompiler();
        var services = new ServiceCollection();
        services.AddSingleton<IFunctionNodeCompiler>(compiler);
        var ctx = new TestNodeContext(services.BuildServiceProvider(),
            new JsonObject { ["code"] = "return null;" });

        var node = new FunctionNode();
        var input = new Subject<FlowMessage>();
        var outputs = node.Build(ctx, [input]);
        var received = new List<FlowMessage>();
        outputs[0].Subscribe(received.Add);

        input.OnNext(new FlowMessage("in"));

        received.Should().BeEmpty();
    }
}
