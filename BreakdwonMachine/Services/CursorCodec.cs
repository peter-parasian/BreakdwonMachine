using System.Buffers.Binary;
using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Exceptions;

namespace BreakdwonMachine.Services;

public sealed class CursorCodec
{
    private const byte CurrentVersion = 1;
    private const int PayloadLength = 13; // 1 byte version + 8 bytes ticks + 4 bytes id

    public string Encode(DateTime timestampUtc, int id)
    {
        var normalizedUtc = timestampUtc.Kind == DateTimeKind.Utc
            ? timestampUtc
            : DateTime.SpecifyKind(timestampUtc, DateTimeKind.Utc);

        Span<byte> buffer = stackalloc byte[PayloadLength];
        buffer[0] = CurrentVersion;
        BinaryPrimitives.WriteInt64BigEndian(buffer.Slice(1, 8), normalizedUtc.Ticks);
        BinaryPrimitives.WriteInt32BigEndian(buffer.Slice(9, 4), id);

        return Convert.ToBase64String(buffer)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public CursorPosition? Decode(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor))
        {
            return null;
        }

        if (cursor.Length > PaginationConstants.MaxCursorLength)
        {
            throw new ValidationException("Cursor pagination terlalu panjang.");
        }

        if (cursor.Contains('+') || cursor.Contains('/') || cursor.Contains('='))
        {
            throw new ValidationException("Format cursor pagination tidak valid.");
        }

        var remainder = cursor.Length % 4;
        if (remainder == 1)
        {
            throw new ValidationException("Format cursor pagination tidak valid.");
        }

        var padded = remainder switch
        {
            2 => $"{cursor.Replace('-', '+').Replace('_', '/')}==",
            3 => $"{cursor.Replace('-', '+').Replace('_', '/')}=",
            _ => cursor.Replace('-', '+').Replace('_', '/')
        };

        Span<byte> buffer = stackalloc byte[PayloadLength];
        if (!Convert.TryFromBase64String(padded, buffer, out var bytesWritten) || bytesWritten != PayloadLength)
        {
            throw new ValidationException("Format cursor pagination tidak valid.");
        }

        if (buffer[0] != CurrentVersion)
        {
            throw new ValidationException("Versi cursor pagination tidak didukung.");
        }

        var ticks = BinaryPrimitives.ReadInt64BigEndian(buffer.Slice(1, 8));
        var id = BinaryPrimitives.ReadInt32BigEndian(buffer.Slice(9, 4));

        if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks || id <= 0)
        {
            throw new ValidationException("Isi cursor pagination tidak valid.");
        }

        var timestampUtc = new DateTime(ticks, DateTimeKind.Utc);
        return new CursorPosition(timestampUtc, id);
    }
}