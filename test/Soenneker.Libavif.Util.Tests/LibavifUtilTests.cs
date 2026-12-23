using Soenneker.Utils.Directory.Abstract;
using Soenneker.Utils.File.Abstract;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Soenneker.Libavif.Util.Abstract;
using Soenneker.Libavif.Util.Commands;
using Soenneker.Libavif.Util.Commands.Abstract;
using Soenneker.Libavif.Util.Options;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.Libavif.Util.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public sealed class LibavifUtilTests : HostedUnitTest
{
    private readonly IFileUtil _fileUtil;

    private readonly ILibavifUtil _util;

    public LibavifUtilTests(Host host) : base(host)
    {
        _fileUtil = Resolve<IFileUtil>(true);
        _util = Resolve<ILibavifUtil>(true);
    }

    [Test]
    public async ValueTask Resolves(CancellationToken cancellationToken)
    {
        await Assert.That(_util).IsNotNull();
    }

    [Test]
    public async ValueTask Rejects_invalid_speed(CancellationToken cancellationToken)
    {
        var options = new AvifEncodeOptions {Speed = 11};
        await Assert.That(options.Validate).Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async ValueTask Builds_structured_command_with_quoted_paths(CancellationToken cancellationToken)
    {
        var avifCommand = new AvifCommand();
        avifCommand.AddFlag("progressive")
                   .AddOption("speed", 6)
                   .AddArgument(@"C:\source images\input.png")
                   .AddArgument(@"C:\output images\result.avif");
        string command = avifCommand.ToString();

        await Assert.That(command)
                    .IsEqualTo("--progressive --speed 6 \"C:\\source images\\input.png\" \"C:\\output images\\result.avif\"");
    }

    [Test]
    public async ValueTask Rejects_invalid_options_from_custom_commands(CancellationToken cancellationToken)
    {
        Action execute = () => _ = _util.Execute(new InvalidCommand(), cancellationToken: cancellationToken);
        await Assert.That(execute).Throws<InvalidOperationException>();
    }

    [Test]
    public async ValueTask Encodes_progressive_avif(CancellationToken cancellationToken)
    {
        string directory = Path.Combine(Path.GetTempPath(), $"soenneker-libavif-test-{Guid.NewGuid():N}");
        await Resolve<IDirectoryUtil>(true).Create(directory, cancellationToken: cancellationToken);
        string output = Path.Combine(directory, "output.avif");

        try
        {
            await _util.Encode(Path.Combine(AppContext.BaseDirectory, "icon.png"), output,
                new AvifEncodeOptions {Quality = 70, Speed = 10, Progressive = true}, cancellationToken);
            await Assert.That((await _fileUtil.Exists(output, cancellationToken: cancellationToken))).IsTrue();
            await Assert.That(new FileInfo(output).Length).IsGreaterThan(0);
        }
        finally
        {
            await Resolve<IDirectoryUtil>(true).Delete(directory);
        }
    }

    private sealed class InvalidCommand : ILibavifCommand
    {
        public IReadOnlyList<string> Arguments { get; } = [];
        public IReadOnlyList<KeyValuePair<string, string?>> Options { get; } = [new("speed --version", "6")];

        public ILibavifCommand AddArgument(object value) => this;
        public ILibavifCommand AddOption(string name, object value) => this;
        public ILibavifCommand AddFlag(string name, bool enabled = true) => this;
    }
}
