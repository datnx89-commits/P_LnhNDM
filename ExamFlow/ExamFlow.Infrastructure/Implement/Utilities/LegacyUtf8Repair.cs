using System.Text;

namespace ExamFlow.Infrastructure.Implement.Utilities;

public static class LegacyUtf8Repair
{
    public static string? Decode(string? value)
    {
        if (string.IsNullOrEmpty(value)
            || (!value.Contains('Ă')
                && !value.Contains('Ã')
                && !value.Contains('Ä')
                && !value.Contains('Å')
                && !value.Contains('Æ')
                && !value.Contains('Â')
                && !value.Contains('â')
                && !value.Contains("áº", StringComparison.Ordinal)
                && !value.Contains("á»", StringComparison.Ordinal)))
        {
            return value;
        }

        var bytes = new List<byte>(value.Length);
        foreach (char character in value)
        {
            if (character == 'Ă')
            {
                bytes.Add(0xc3);
                continue;
            }

            if (character <= '\u00ff')
            {
                bytes.Add((byte)character);
                continue;
            }

            byte? codePageByte = character switch
            {
                '\u20ac' => 0x80,
                '\u201a' => 0x82,
                '\u0192' => 0x83,
                '\u201e' => 0x84,
                '\u2026' => 0x85,
                '\u2020' => 0x86,
                '\u2021' => 0x87,
                '\u02c6' => 0x88,
                '\u2030' => 0x89,
                '\u0160' => 0x8a,
                '\u2039' => 0x8b,
                '\u0152' => 0x8c,
                '\u017d' => 0x8e,
                '\u2018' => 0x91,
                '\u2019' => 0x92,
                '\u201c' => 0x93,
                '\u201d' => 0x94,
                '\u2022' => 0x95,
                '\u2013' => 0x96,
                '\u2014' => 0x97,
                '\u02dc' => 0x98,
                '\u2122' => 0x99,
                '\u0161' => 0x9a,
                '\u203a' => 0x9b,
                '\u0153' => 0x9c,
                '\u017e' => 0x9e,
                '\u0178' => 0x9f,
                _ => null
            };

            if (codePageByte is null)
            {
                return value;
            }

            bytes.Add(codePageByte.Value);
        }

        try
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(bytes.ToArray());
        }
        catch (DecoderFallbackException)
        {
            return value;
        }
    }
}
