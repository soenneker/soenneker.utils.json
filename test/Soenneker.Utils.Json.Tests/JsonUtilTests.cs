using Soenneker.Utils.MemoryStream;
using Microsoft.Extensions.Logging.Abstractions;
using Soenneker.Utils.File.Abstract;
using AwesomeAssertions;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Utils.Json.Tests;

public class JsonUtilTests
{
    private static readonly IFileUtil _files = new Soenneker.Utils.File.FileUtil(NullLogger<Soenneker.Utils.File.FileUtil>.Instance, new MemoryStreamUtil());

    [Test]
    public void Scalar_validation_checks_leading_zeroes_escapes_and_encoding()
    {
        foreach (string value in new[] { "0", "-0", " -123 ", "0.25", "1e+2", "\"\"", "\"a\\\"b\"", "\"é🙂\"", new string('9', 4096) })
        {
            JsonUtil.IsJsonValid(value).Should().BeTrue();
            JsonUtil.IsJsonValid(System.Text.Encoding.UTF8.GetBytes(value)).Should().BeTrue();
        }

        foreach (string value in new[] { "-", "-01", "00", "--2", "1a2", "\"", "\"x\"y\"", "\"a\nb\"", "\"\\x\"" })
        {
            JsonUtil.IsJsonValid(value).Should().BeFalse();
            JsonUtil.IsJsonValid(System.Text.Encoding.UTF8.GetBytes(value)).Should().BeFalse();
        }

        foreach (string escape in new[] { "\\\"", "\\\\", "\\/", "\\b", "\\f", "\\n", "\\r", "\\t", "\\uD83D\\uDE42" })
        {
            string json = "\"" + escape + escape + "\"";
            JsonUtil.IsJsonValid(json).Should().BeTrue();
            JsonUtil.IsJsonValid(System.Text.Encoding.UTF8.GetBytes(json)).Should().BeTrue();
        }

        JsonUtil.IsJsonValid(new byte[] { 34, 0xC0, 0xAF, 34 }).Should().BeFalse();
    }

    [Test]
    public void Validation_preserves_json_whitespace_literals_and_root_rules()
    {
        foreach (string json in new[] { " \ttrue\r\n", "false", "\nnull ", " -1.25e+4 ", "\"\"", "[{}]", "{\"n\":42}" })
        {
            JsonUtil.IsJsonValid(json).Should().BeTrue();
            JsonUtil.IsJsonValid(System.Text.Encoding.UTF8.GetBytes(json)).Should().BeTrue();
        }

        foreach (string json in new[] { "\u00a0true", "null\v", "\f{}", "truE", "false true", "1 2", "{}{}", "  <html>", " [1", "1e-", "\"a\"b\"" })
        {
            JsonUtil.IsJsonValid(json).Should().BeFalse();
            JsonUtil.IsJsonValid(System.Text.Encoding.UTF8.GetBytes(json)).Should().BeFalse();
        }

        JsonUtil.IsJsonValid("\"\uD800\"").Should().BeFalse();
    }

    [Test]
    public void Utf8ValidationRequiresOneCompleteValueAndValidEncoding()
    {
        JsonUtil.IsJsonValid("{\"x\":\"é\"}"u8).Should().BeTrue();
        JsonUtil.IsJsonValid("true false"u8).Should().BeFalse();
        JsonUtil.IsJsonValid(" "u8).Should().BeFalse();
        JsonUtil.IsJsonValid(new byte[] { 34, 255, 34 }).Should().BeFalse();
    }

    [Test]
    public async Task SerializeToFile_ShouldReplaceMappedDestination(CancellationToken cancellationToken)
    {
        string directory = Path.Combine(Path.GetTempPath(), $"mapped-json-test-{Guid.NewGuid()}");
        await _files.CreateDirectory(directory, cancellationToken: cancellationToken);
        string path = Path.Combine(directory, "output.json");
        try
        {
            await _files.Write(path, "{}", cancellationToken: cancellationToken);
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var mapping = MemoryMappedFile.CreateFromFile(stream, null, 0, MemoryMappedFileAccess.Read, HandleInheritability.None, leaveOpen: true))
            using (MemoryMappedViewAccessor view = mapping.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read))
            {
                await JsonUtil.SerializeToFile(new Dictionary<string, int> { ["value"] = 42 }, path, cancellationToken: cancellationToken);
                using JsonDocument document = JsonDocument.Parse(await _files.Read(path, cancellationToken: cancellationToken));
                document.RootElement.GetProperty("value").GetInt32().Should().Be(42);
                view.ReadByte(1).Should().Be((byte)'}');
                Directory.GetFiles(directory).Should().ContainSingle();
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Test]
    public void Format_should_indent()
    {
        const string str = "{ \"Test\": \"1\"}";
        string result = JsonUtil.Format(str, true);
        result.Should().Be("{\r\n  \"Test\": \"1\"\r\n}");
    }
}
