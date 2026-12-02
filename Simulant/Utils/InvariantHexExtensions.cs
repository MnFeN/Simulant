using System.Globalization;

namespace Simulant.Utils
{
    public static class InvarianHexExtensions
    {

        /// <summary> Convert a hexadecimal <see cref="string"/> to an <see cref="uint"/>. </summary>
        /// <remarks> Uses <see cref="NumberStyles.HexNumber"/> and <see cref="CultureInfo.InvariantCulture"/>.</remarks>
        public static uint ParseHexUInt(this string s)
            => uint.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        /// <summary> Attempt to convert a hexadecimal <see cref="string"/> to an <see cref="uint"/>. </summary>
        /// <remarks> Uses <see cref="NumberStyles.HexNumber"/> and <see cref="CultureInfo.InvariantCulture"/>.</remarks>
        public static bool TryParseHexUInt(this string s, out uint result)
            => uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out result);

        /// <summary> Convert a hexadecimal <see cref="string"/> to an <see cref="uint"/>. </summary>
        /// <remarks> Uses <see cref="NumberStyles.HexNumber"/> and <see cref="CultureInfo.InvariantCulture"/>. Allow leading "0x".</remarks>
        public static int ParseHexInt(this string s)
            => int.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        /// <summary> Attempt to convert a hexadecimal <see cref="string"/> to an <see cref="int"/>. </summary>
        /// <remarks> Uses <see cref="NumberStyles.HexNumber"/> and <see cref="CultureInfo.InvariantCulture"/>. Allow leading "0x".</remarks>
        public static bool TryParseHexInt(this string s, out int result)
            => int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out result);

        /// <summary>将十六进制字符串解析为 <see cref="ulong"/>。</summary>
        public static ulong ParseHexULong(this string s)
            => ulong.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        /// <summary>尝试将十六进制字符串解析为 <see cref="ulong"/>。</summary>
        public static bool TryParseHexULong(this string s, out ulong result)
            => ulong.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out result);

        /// <summary>将十六进制字符串解析为 <see cref="long"/>。</summary>
        public static long ParseHexLong(this string s)
            => long.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        /// <summary>尝试将十六进制字符串解析为 <see cref="long"/>。</summary>
        public static bool TryParseHexLong(this string s, out long result)
            => long.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out result);

    }
}
