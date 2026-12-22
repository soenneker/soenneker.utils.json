using Microsoft.Extensions.Logging;
using Soenneker.Enums.JsonOptions;
using Soenneker.Extensions.Task;
using Soenneker.Extensions.ValueTask;
using Soenneker.Json.OptionsCollection;
using Soenneker.Extensions.String;
using Soenneker.Utils.File.Abstract;
using Soenneker.Utils.Json.Abstract;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading;
using System.Threading.Tasks;
using JsonException = System.Text.Json.JsonException;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace Soenneker.Utils.Json;

public sealed class JsonUtil : IJsonUtil
{
    private static readonly Encoding _strictUtf8 = new UTF8Encoding(false, true);

    private readonly IFileUtil _fileUtil;

    public JsonUtil(IFileUtil fileUtil)
    {
        _fileUtil = fileUtil;
    }

    /// <summary>
    /// Uses WebOptions as default
    /// </summary>
    /// <returns>Uses WebOptions as default.</returns>
    [Pure]
    [RequiresUnreferencedCode("Reflection-based JSON serialization may require types that cannot be statically analyzed. Use an overload accepting JsonTypeInfo metadata instead.")]
    [RequiresDynamicCode("Reflection-based JSON serialization may require runtime code generation. Use an overload accepting JsonTypeInfo metadata instead.")]
    public static T? Deserialize<T>(string str)
    {
        if (string.IsNullOrEmpty(str))
            return default;

        return JsonSerializer.Deserialize<T>(str, JsonOptionsCollection.WebOptions);
    }

    /// <summary>
    /// Deserializes using source-generated metadata, avoiding reflection-based contract discovery.
    /// </summary>
    /// <returns>Deserializes using source-generated metadata, avoiding reflection-based contract discovery.</returns>
    [Pure]
    public static T? Deserialize<T>(string str, JsonTypeInfo<T> typeInfo)
    {
        if (string.IsNullOrEmpty(str))
            return default;

        ArgumentNullException.ThrowIfNull(typeInfo);
        return JsonSerializer.Deserialize(str, typeInfo);
    }

    /// <summary>
    /// Uses WebOptions as default
    /// </summary>
    /// <returns>Uses WebOptions as default.</returns>
    [Pure]
    [RequiresUnreferencedCode("Reflection-based JSON serialization may require types that cannot be statically analyzed. Use an overload accepting JsonTypeInfo metadata instead.")]
    [RequiresDynamicCode("Reflection-based JSON serialization may require runtime code generation. Use an overload accepting JsonTypeInfo metadata instead.")]
    public static T? Deserialize<T>(Stream stream)
    {
        return JsonSerializer.Deserialize<T>(stream, JsonOptionsCollection.WebOptions);
    }

    /// <summary>
    /// Deserializes a stream using source-generated metadata.
    /// </summary>
    /// <returns>Deserializes a stream using source-generated metadata.</returns>
    [Pure]
    public static T? Deserialize<T>(Stream stream, JsonTypeInfo<T> typeInfo)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);
        return JsonSerializer.Deserialize(stream, typeInfo);
    }

    /// <summary>
    /// Uses WebOptions as default. Only uses System.Text.Json
    /// </summary>
    /// <returns>Uses WebOptions as default. Only uses System.Text.Json.</returns>
    [Pure]
    [RequiresUnreferencedCode("Reflection-based JSON serialization may require types that cannot be statically analyzed. Use an overload accepting JsonTypeInfo metadata instead.")]
    [RequiresDynamicCode("Reflection-based JSON serialization may require runtime code generation. Use an overload accepting JsonTypeInfo metadata instead.")]
    public static T? Deserialize<T>(ReadOnlySpan<byte> utf8Json)
    {
        if (utf8Json.Length == 0)
            return default;

        return JsonSerializer.Deserialize<T>(utf8Json, JsonOptionsCollection.WebOptions);
    }

    /// <summary>
    /// Deserializes UTF-8 JSON using source-generated metadata.
    /// </summary>
    /// <returns>Deserializes UTF-8 JSON using source-generated metadata.</returns>
    [Pure]
    public static T? Deserialize<T>(ReadOnlySpan<byte> utf8Json, JsonTypeInfo<T> typeInfo)
    {
        if (utf8Json.Length == 0)
            return default;

        ArgumentNullException.ThrowIfNull(typeInfo);
        return JsonSerializer.Deserialize(utf8Json, typeInfo);
    }

    /// <summary>
    /// Uses WebOptions as default. Only uses System.Text.Json. Avoids string allocation. Wraps in a Try catch to log.
    /// </summary>
    /// <returns>Uses WebOptions as default. Only uses System.Text.Json. Avoids string allocation. Wraps in a Try catch to log.</returns>
    [Pure]
    [RequiresUnreferencedCode("Reflection-based JSON serialization may require types that cannot be statically analyzed. Use an overload accepting JsonTypeInfo metadata instead.")]
    [RequiresDynamicCode("Reflection-based JSON serialization may require runtime code generation. Use an overload accepting JsonTypeInfo metadata instead.")]
    public static async ValueTask<T?> Deserialize<T>(HttpResponseMessage response, ILogger? logger = null, CancellationToken cancellationToken = default)
    {
        try
        {
            await using Stream contentStream = await response.Content.ReadAsStreamAsync(cancellationToken)
                                                             .NoSync();
            return await JsonSerializer.DeserializeAsync<T>(contentStream, JsonOptionsCollection.WebOptions, cancellationToken)
                                       .NoSync();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            logger?.LogError(e, "Failed to deserialize response content");
            return default;
        }
    }

    /// <summary>
    /// Deserializes response content using source-generated metadata without buffering it as a string.
    /// </summary>
    /// <returns>Deserializes response content using source-generated metadata without buffering it as a string.</returns>
    [Pure]
    public static async ValueTask<T?> Deserialize<T>(HttpResponseMessage response, JsonTypeInfo<T> typeInfo, ILogger? logger = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);

        try
        {
            await using Stream contentStream = await response.Content.ReadAsStreamAsync(cancellationToken).NoSync();
            return await JsonSerializer.DeserializeAsync(contentStream, typeInfo, cancellationToken).NoSync();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            logger?.LogError(e, "Failed to deserialize response content");
            return default;
        }
    }

    /// <summary>
    /// Uses WebOptions as default. Only uses System.Text.Json. Avoids string allocation. Wraps in a Try catch to log.
    /// </summary>
    /// <returns>Uses WebOptions as default. Only uses System.Text.Json. Avoids string allocation. Wraps in a Try catch to log.</returns>
    [Pure]
    [RequiresUnreferencedCode("Reflection-based JSON serialization may require types that cannot be statically analyzed. Use an overload accepting JsonTypeInfo metadata instead.")]
    [RequiresDynamicCode("Reflection-based JSON serialization may require runtime code generation. Use an overload accepting JsonTypeInfo metadata instead.")]
    public static async ValueTask<T?> Deserialize<T>(Stream stream, ILogger? logger = null, CancellationToken cancellationToken = default)
    {
        try
        {
            return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptionsCollection.WebOptions, cancellationToken)
                                       .NoSync();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            logger?.LogError(e, "Failed to deserialize response content");
            return default;
        }
    }

    /// <summary>
    /// Asynchronously deserializes a stream using source-generated metadata.
    /// </summary>
    /// <returns>Asynchronously deserializes a stream using source-generated metadata.</returns>
    [Pure]
    public static async ValueTask<T?> Deserialize<T>(Stream stream, JsonTypeInfo<T> typeInfo, ILogger? logger = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);

        try
        {
            return await JsonSerializer.DeserializeAsync(stream, typeInfo, cancellationToken).NoSync();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            logger?.LogError(e, "Failed to deserialize response content");
            return default;
        }
    }

    /// <summary>
    /// Uses WebOptions as default
    /// </summary>
    /// <returns>Uses WebOptions as default.</returns>
    [Pure]
    [RequiresUnreferencedCode("Reflection-based JSON serialization may require types that cannot be statically analyzed. Use an overload accepting JsonTypeInfo metadata instead.")]
    [RequiresDynamicCode("Reflection-based JSON serialization may require runtime code generation. Use an overload accepting JsonTypeInfo metadata instead.")]
    public static object? Deserialize(string str, Type type)
    {
        if (string.IsNullOrEmpty(str))
            return null;

        return JsonSerializer.Deserialize(str, type, JsonOptionsCollection.WebOptions);
    }

    /// <summary>
    /// Uses WebOptions as default
    /// </summary>
    /// <returns>Uses WebOptions as default.</returns>
    [Pure]
    [RequiresUnreferencedCode("Reflection-based JSON serialization may require types that cannot be statically analyzed. Use an overload accepting JsonTypeInfo metadata instead.")]
    [RequiresDynamicCode("Reflection-based JSON serialization may require runtime code generation. Use an overload accepting JsonTypeInfo metadata instead.")]
    public static object? Deserialize(Stream stream, Type type)
    {
        return JsonSerializer.Deserialize(stream, type, JsonOptionsCollection.WebOptions);
    }

    /// <summary>
    /// Accepts a nullable object... if null returns null. If optionType is left null, will use WebOptions.
    /// </summary>
    /// <returns>Accepts a nullable object... if null returns null. If optionType is left null, will use WebOptions.</returns>
    [Pure]
    [RequiresUnreferencedCode("Reflection-based JSON serialization may require types that cannot be statically analyzed. Use an overload accepting JsonTypeInfo metadata instead.")]
    [RequiresDynamicCode("Reflection-based JSON serialization may require runtime code generation. Use an overload accepting JsonTypeInfo metadata instead.")]
    public static string? Serialize(object? obj, JsonOptionType? optionType = null)
    {
        if (obj is null)
            return null;

        JsonSerializerOptions options = JsonOptionsCollection.GetOptionsFromType(optionType);
        return JsonSerializer.Serialize(obj, options);
    }

    /// <summary>
    /// Serializes using source-generated metadata.
    /// </summary>
    /// <returns>Serializes using source-generated metadata.</returns>
    [Pure]
    public static string Serialize<T>(T obj, JsonTypeInfo<T> typeInfo)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);
        return JsonSerializer.Serialize(obj, typeInfo);
    }

    /// <summary>
    /// Serializes an object directly to a nullable JSON element using the selected options.
    /// </summary>
    /// <param name="obj">The object to serialize.</param>
    /// <param name="optionType">The serializer-options profile.</param>
    /// <returns>The serialized element, or null when no element is produced.</returns>
    [Pure]
    [RequiresUnreferencedCode("Reflection-based JSON serialization may require types that cannot be statically analyzed. Use an overload accepting JsonTypeInfo metadata instead.")]
    [RequiresDynamicCode("Reflection-based JSON serialization may require runtime code generation. Use an overload accepting JsonTypeInfo metadata instead.")]
    public static JsonElement? SerializeToElement(object? obj, JsonOptionType? optionType = null)
    {
        if (obj is null)
            return null;

        JsonSerializerOptions options = JsonOptionsCollection.GetOptionsFromType(optionType);
        return JsonSerializer.SerializeToElement(obj, options);
    }

    /// <summary>
    /// Serializes a value directly to a JSON element using caller-supplied metadata.
    /// </summary>
    /// <param name="obj">The value to serialize.</param>
    /// <param name="typeInfo">Source-generated JSON metadata and serialization options for the value.</param>
    /// <returns>The serialized element, including a JSON null element for a null value.</returns>
    /// <exception cref="ArgumentNullException">The metadata is null.</exception>
    [Pure]
    public static JsonElement SerializeToElement<T>(T obj, JsonTypeInfo<T> typeInfo)
    {
        return JsonSerializer.SerializeToElement(obj, typeInfo);
    }

    /// <summary>
    /// Serializes the object into the given stream using System.Text.Json
    /// </summary>
    /// <returns>Serializes the object into the given stream using System.Text.Json.</returns>
    [RequiresUnreferencedCode("Reflection-based JSON serialization may require types that cannot be statically analyzed. Use an overload accepting JsonTypeInfo metadata instead.")]
    [RequiresDynamicCode("Reflection-based JSON serialization may require runtime code generation. Use an overload accepting JsonTypeInfo metadata instead.")]
    public static Task SerializeToStream(Stream stream, object? obj, JsonOptionType? optionType = null,
        CancellationToken cancellationToken = default)
    {
        JsonSerializerOptions options = JsonOptionsCollection.GetOptionsFromType(optionType);
        return JsonSerializer.SerializeAsync(stream, obj, options, cancellationToken);
    }

    /// <summary>
    /// Serializes to a stream using source-generated metadata.
    /// </summary>
    /// <returns>Serializes to a stream using source-generated metadata.</returns>
    public static Task SerializeToStream<T>(Stream stream, T obj, JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);
        return JsonSerializer.SerializeAsync(stream, obj, typeInfo, cancellationToken);
    }

    /// <summary>Streams asynchronous values as UTF-8 JSON Lines, with one compact value and a trailing LF per line.</summary>
    /// <param name="stream">The destination stream, which remains open.</param>
    /// <param name="values">Values to enumerate once without buffering the entire sequence.</param>
    /// <param name="optionType">The options profile, or null to use WebOptions. Indentation is ignored for JSON Lines.</param>
    /// <param name="cancellationToken">Cancels enumeration and writing. The destination may contain partial output.</param>
    /// <returns>A task that completes when all values have been written.</returns>
    [RequiresUnreferencedCode("Reflection-based JSON serialization may require types that cannot be statically analyzed. Use an overload accepting JsonTypeInfo metadata instead.")]
    [RequiresDynamicCode("Reflection-based JSON serialization may require runtime code generation. Use an overload accepting JsonTypeInfo metadata instead.")]
    public static Task SerializeToJsonLines<T>(Stream stream, IAsyncEnumerable<T> values, JsonOptionType? optionType = null,
        CancellationToken cancellationToken = default)
    {
        return JsonSerializer.SerializeAsyncEnumerable(stream, values, topLevelValues: true, options: JsonOptionsCollection.GetOptionsFromType(optionType),
            cancellationToken: cancellationToken);
    }

    /// <summary>Streams asynchronous values as UTF-8 JSON Lines using source-generated metadata.</summary>
    /// <param name="stream">The destination stream, which remains open.</param>
    /// <param name="values">Values to enumerate once without buffering the entire sequence.</param>
    /// <param name="typeInfo">Metadata for each value. Indentation is ignored; every value ends with LF.</param>
    /// <param name="cancellationToken">Cancels enumeration and writing. The destination may contain partial output.</param>
    /// <returns>A task that completes when all values have been written.</returns>
    public static Task SerializeToJsonLines<T>(Stream stream, IAsyncEnumerable<T> values, JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);
        return JsonSerializer.SerializeAsyncEnumerable(stream, values, typeInfo, topLevelValues: true, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Serializes an object to a UTF-8 encoded byte array using reflection-based System.Text.Json serialization.
    /// </summary>
    /// <returns>Serializes an object to a UTF-8 encoded byte array using System.Text.Json.</returns>
    [RequiresUnreferencedCode("Reflection-based serialization may require types that cannot be statically analyzed. Use the JsonTypeInfo overload instead.")]
    [RequiresDynamicCode("Reflection-based serialization may require runtime code generation. Use the JsonTypeInfo overload instead.")]
    public static byte[] SerializeToUtf8Bytes(object obj, JsonOptionType? optionType = null)
    {
        JsonSerializerOptions options = JsonOptionsCollection.GetOptionsFromType(optionType);
        return JsonSerializer.SerializeToUtf8Bytes(obj, options);
    }

    /// <summary>
    /// Serializes to UTF-8 using source-generated metadata.
    /// </summary>
    /// <returns>Serializes to UTF-8 using source-generated metadata.</returns>
    public static byte[] SerializeToUtf8Bytes<T>(T obj, JsonTypeInfo<T> typeInfo)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);
        return JsonSerializer.SerializeToUtf8Bytes(obj, typeInfo);
    }

    /// <summary>
    /// Reads a JSON file asynchronously and deserializes it to the requested type.
    /// </summary>
    /// <typeparam name="T">The delegate result type.</typeparam>
    /// <param name="path">The file-system path.</param>
    /// <param name="logger">An optional logger for recoverable failures.</param>
    /// <param name="cancellationToken">Signals that the operation should stop.</param>
    /// <returns>The deserialized value, or null for JSON null.</returns>
    [RequiresUnreferencedCode("Reflection-based JSON serialization may require types that cannot be statically analyzed. Use an overload accepting JsonTypeInfo metadata instead.")]
    [RequiresDynamicCode("Reflection-based JSON serialization may require runtime code generation. Use an overload accepting JsonTypeInfo metadata instead.")]
    public static async ValueTask<T?> DeserializeFromFile<T>(string path, ILogger? logger = null, CancellationToken cancellationToken = default)
    {
        await using var fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 8192, useAsync: true);
        return await Deserialize<T>(fileStream, logger, cancellationToken)
            .NoSync();
    }

    /// <summary>
    /// Serializes an object and writes JSON to a file, creating or replacing the destination.
    /// </summary>
    /// <param name="obj">The object to serialize.</param>
    /// <param name="path">The file-system path.</param>
    /// <param name="optionType">The serializer-options profile.</param>
    /// <param name="cancellationToken">Signals that the operation should stop.</param>
    /// <returns>An awaitable that completes after writing the file.</returns>
    [RequiresUnreferencedCode("Reflection-based JSON serialization may require types that cannot be statically analyzed. Use an overload accepting JsonTypeInfo metadata instead.")]
    [RequiresDynamicCode("Reflection-based JSON serialization may require runtime code generation. Use an overload accepting JsonTypeInfo metadata instead.")]
    public static async ValueTask SerializeToFile(object? obj, string path, JsonOptionType? optionType = null,
        CancellationToken cancellationToken = default)
    {
        if (obj is null)
            return;

        string fullPath = Path.GetFullPath(path);
        string? directory = Path.GetDirectoryName(fullPath);
        string temporaryPath = Path.Combine(directory!, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid()}.tmp");

        try
        {
            await using (var fileStream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 8192,
                             useAsync: true))
            {
                await SerializeToStream(fileStream, obj, optionType, cancellationToken).NoSync();
                await fileStream.FlushAsync(cancellationToken).NoSync();
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Replace(temporaryPath, fullPath, destinationBackupFileName: null);
            else
            {
                try
                {
                    System.IO.File.Move(temporaryPath, fullPath);
                }
                catch (IOException) when (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Replace(temporaryPath, fullPath, destinationBackupFileName: null);
                }
            }
        }
        catch
        {
            System.IO.File.Delete(temporaryPath);
            throw;
        }
    }

    /// <summary>
    /// Returns false for empty or invalid JSON using reflection-based deserialization.
    /// </summary>
    /// <returns>True when a non-null value is deserialized.</returns>
    [RequiresUnreferencedCode("Reflection-based deserialization may require types that cannot be statically analyzed. Use the JsonTypeInfo overload instead.")]
    [RequiresDynamicCode("Reflection-based deserialization may require runtime code generation. Use the JsonTypeInfo overload instead.")]
    public static bool TryDeserialize<T>(ReadOnlySpan<byte> utf8Json, out T? value)
    {
        if (utf8Json.Length == 0)
        {
            value = default;
            return false;
        }

        try
        {
            value = JsonSerializer.Deserialize<T>(utf8Json, JsonOptionsCollection.WebOptions);
            return value is not null;
        }
        catch (JsonException)
        {
            value = default;
            return false;
        }
    }

    /// <summary>
    /// Returns false for empty or invalid JSON using caller-supplied metadata.
    /// </summary>
    /// <returns>True when a non-null value is deserialized.</returns>
    public static bool TryDeserialize<T>(ReadOnlySpan<byte> utf8Json, out T? value, JsonTypeInfo<T> typeInfo)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);
        if (utf8Json.Length == 0)
        {
            value = default;
            return false;
        }

        try
        {
            value = JsonSerializer.Deserialize(utf8Json, typeInfo);

            return value is not null;
        }
        catch (JsonException)
        {
            value = default;
            return false;
        }
    }

    /// <summary>
    /// Determines whether text contains one complete, syntactically valid JSON value.
    /// </summary>
    /// <param name="str">The JSON text.</param>
    /// <param name="logger">An optional logger for recoverable failures.</param>
    /// <returns>True only when the complete input is valid JSON.</returns>
    public static bool IsJsonValid(string str, ILogger? logger = null)
    {
        ReadOnlySpan<char> input = str.AsSpan();
        if (input.IsEmpty || input[0] == '<')
        {
            logger?.LogWarning("JSON is invalid");
            return false;
        }

        if (input[0] <= ' ' || input[^1] <= ' ')
            input = input.Trim(" \t\r\n".AsSpan());

        if (!input.IsEmpty)
        {
            int first = input[0];
            int last = input[^1];
            if ((first == '{' && last == '}') || (first == '[' && last == ']'))
            {
                return ValidateText(input, logger);
            }
            else if (first == '"' && last == '"')
            {
                if (input.Length >= 2 && IsSimpleString(input[1..^1], _controls) && IsValidText(input))
                    return true;

                return ValidateText(input, logger);
            }
            else if (first is '-' or >= '0' and <= '9')
            {
                if (last is >= '0' and <= '9' && IsNumber(input, _digits))
                    return true;
            }
            else if (input is "true" or "false" or "null")
                return true;
        }

        logger?.LogWarning("JSON is invalid");
        return false;
    }

    private static bool ValidateText(ReadOnlySpan<char> str, ILogger? logger)
    {
        try
        {
            // UTF-8 needs at most three bytes per UTF-16 code unit.
            int byteCount = str.Length <= 341 ? str.Length * 3 : _strictUtf8.GetByteCount(str);
            byte[]? rented = null;
            Span<byte> utf8 = byteCount <= 1024 ? stackalloc byte[byteCount] : (rented = ArrayPool<byte>.Shared.Rent(byteCount));
            try
            {
                int written = _strictUtf8.GetBytes(str, utf8);
                return ValidateJson(utf8[..written], logger);
            }
            finally
            {
                if (rented is not null)
                    ArrayPool<byte>.Shared.Return(rented, clearArray: true);
            }
        }
        catch
        {
            logger?.LogWarning("JSON is invalid");
            return false;
        }
    }

    /// <summary>Checks that the UTF-8 input contains exactly one valid JSON value.</summary>
    public static bool IsJsonValid(ReadOnlySpan<byte> utf8, ILogger? logger = null)
    {
        if (utf8.IsEmpty || utf8[0] == '<')
        {
            logger?.LogWarning("JSON is invalid");
            return false;
        }

        if (utf8[0] <= ' ' || utf8[^1] <= ' ')
            utf8 = utf8.Trim(" \t\r\n"u8);

        if (!utf8.IsEmpty)
        {
            int first = utf8[0];
            int last = utf8[^1];
            if ((first == '{' && last == '}') || (first == '[' && last == ']'))
            {
                if (System.Text.Unicode.Utf8.IsValid(utf8))
                    return ValidateJson(utf8, logger);
            }
            else if (first == '"' && last == '"')
            {
                if (System.Text.Unicode.Utf8.IsValid(utf8))
                {
                    if (utf8.Length >= 2 && IsSimpleString(utf8[1..^1], _controlBytes))
                        return true;

                    return ValidateJson(utf8, logger);
                }
            }
            else if (first is '-' or >= '0' and <= '9')
            {
                if (last is >= '0' and <= '9' && IsNumber(utf8, _digitBytes))
                    return true;
            }
            else if (utf8.SequenceEqual("true"u8) || utf8.SequenceEqual("false"u8) || utf8.SequenceEqual("null"u8))
                return true;
        }

        logger?.LogWarning("JSON is invalid");
        return false;
    }

    private static bool IsValidText(ReadOnlySpan<char> text)
    {
        if (Ascii.IsValid(text))
            return true;

        for (int i = 0; i < text.Length; i++)
        {
            if (!char.IsSurrogate(text[i]))
                continue;

            if (i + 1 == text.Length || !char.IsSurrogatePair(text[i], text[i + 1]))
                return false;

            i++;
        }

        return true;
    }

    // Let the reader handle Unicode escapes and any unusual or malformed sequences.
    private static bool IsSimpleString<T>(ReadOnlySpan<T> text, SearchValues<T> specials) where T : System.Numerics.IBinaryInteger<T>
    {
        int index;
        while ((index = text.IndexOfAny(specials)) >= 0)
        {
            if (int.CreateTruncating(text[index]) != '\\' || index + 1 == text.Length ||
                int.CreateTruncating(text[index + 1]) is not ('"' or '\\' or '/' or 'b' or 'f' or 'n' or 'r' or 't'))
                return false;

            text = text[(index + 2)..];
        }

        return true;
    }

    private const string _jsonSpecial = "\0\u0001\u0002\u0003\u0004\u0005\u0006\a\b\t\n\v\f\r\u000e\u000f" +
                                        "\u0010\u0011\u0012\u0013\u0014\u0015\u0016\u0017\u0018\u0019\u001a\u001b\u001c\u001d\u001e\u001f\"\\";
    private static readonly SearchValues<char> _controls = SearchValues.Create(_jsonSpecial);
    private static readonly SearchValues<byte> _controlBytes = SearchValues.Create(Encoding.ASCII.GetBytes(_jsonSpecial));

    private static readonly SearchValues<char> _digits = SearchValues.Create("0123456789");
    private static readonly SearchValues<byte> _digitBytes = SearchValues.Create("0123456789"u8);

    // Root numbers have an ASCII grammar and need no transcoding or numeric conversion.
    private static bool IsNumber<T>(ReadOnlySpan<T> value, SearchValues<T> digits) where T : System.Numerics.IBinaryInteger<T>
    {
        int i = int.CreateTruncating(value[0]) == '-' ? 1 : 0;
        if (int.CreateTruncating(value[i]) == '0')
            i++;
        else if (!ConsumeDigits(value, digits, ref i))
            return false;

        if (i < value.Length && int.CreateTruncating(value[i]) == '.')
        {
            i++;
            if (!ConsumeDigits(value, digits, ref i))
                return false;
        }

        if (i < value.Length && int.CreateTruncating(value[i]) is 'e' or 'E')
        {
            i++;
            if (i < value.Length && int.CreateTruncating(value[i]) is '+' or '-')
                i++;

            if (!ConsumeDigits(value, digits, ref i))
                return false;
        }

        return i == value.Length;
    }

    private static bool ConsumeDigits<T>(ReadOnlySpan<T> value, SearchValues<T> digits, ref int index) where T : System.Numerics.IBinaryInteger<T>
    {
        int length = value[index..].IndexOfAnyExcept(digits);
        if (length == 0 || index == value.Length)
            return false;

        index = length < 0 ? value.Length : index + length;
        return true;
    }

    private static bool ValidateJson(ReadOnlySpan<byte> utf8, ILogger? logger)
    {
        try
        {
            var reader = new Utf8JsonReader(utf8);
            if (reader.Read())
            {
                while (reader.Read()) { }
                return true;
            }
        }
        catch (JsonException)
        {
            // Use the same failure path for malformed and empty inputs.
        }

        logger?.LogWarning("JSON is invalid");
        return false;
    }

    /// <summary>
    /// Pretty-prints JSON and optionally normalizes line endings to Windows CRLF.
    /// </summary>
    /// <param name="json">The JSON text to format.</param>
    /// <param name="forceWindowsLineEndings">True to emit CRLF line endings.</param>
    /// <returns>Indented JSON text.</returns>
    public static string Format(string json, bool forceWindowsLineEndings)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        return JsonSerializer.Serialize(doc.RootElement, GetFormattingMetadata(forceWindowsLineEndings));
    }

    private static JsonTypeInfo<JsonElement> GetFormattingMetadata(bool forceWindowsLineEndings) =>
        forceWindowsLineEndings && System.Environment.NewLine != "\r\n"
            ? JsonFormattingContext.Windows.JsonElement
            : JsonFormattingContext.Default.JsonElement;

    public async ValueTask WritePretty(string sourcePath, string destinationPath, bool forceWindowsLineEndings, bool log = true,
        CancellationToken cancellationToken = default)
    {
        await using FileStream readStream = _fileUtil.OpenRead(sourcePath, log);

        using JsonDocument doc = await JsonDocument.ParseAsync(readStream, cancellationToken: cancellationToken)
                                                   .NoSync();
        // Release our own source handle before replacing when source and destination are the same file.
        await readStream.DisposeAsync().NoSync();

        JsonTypeInfo<JsonElement> metadata = GetFormattingMetadata(forceWindowsLineEndings);
        await _fileUtil.WriteAtomically(destinationPath,
                           (writeStream, token) => new ValueTask(JsonSerializer.SerializeAsync(writeStream, doc.RootElement, metadata, token)),
                           log, cancellationToken)
                       .NoSync();
    }
}
