using System.Text.RegularExpressions;
using PhoneNumbers;

namespace SalesPlatform.Domain.Validation
{
    public static partial class PhoneNumberNormalizer
    {
        private const string DefaultRegionEnvironmentVariable =
            "SALESPLATFORM_DEFAULT_PHONE_REGION";
        private const string FallbackDefaultRegion = "US";

        public static string? Normalize(string? phone, string? defaultRegion = null)
        {
            if (string.IsNullOrWhiteSpace(phone))
            {
                return null;
            }

            var util = PhoneNumberUtil.GetInstance();
            var region = ResolveDefaultRegion(defaultRegion);

            try
            {
                var number = util.Parse(NormalizeExtensionAlias(phone.Trim()), region);
                if (!util.IsPossibleNumber(number))
                {
                    throw new ArgumentException("Invalid phone number.");
                }

                var normalized = util.Format(number, PhoneNumberFormat.E164);
                return string.IsNullOrWhiteSpace(number.Extension)
                    ? normalized
                    : $"{normalized} ext {number.Extension}";
            }
            catch (NumberParseException ex)
            {
                throw new ArgumentException("Invalid phone number.", ex);
            }
        }

        private static string ResolveDefaultRegion(string? defaultRegion)
        {
            var configuredRegion = string.IsNullOrWhiteSpace(defaultRegion)
                ? Environment.GetEnvironmentVariable(DefaultRegionEnvironmentVariable)
                : defaultRegion;

            return string.IsNullOrWhiteSpace(configuredRegion)
                ? FallbackDefaultRegion
                : configuredRegion.Trim().ToUpperInvariant();
        }

        private static string NormalizeExtensionAlias(string phone)
        {
            return ExtensionAliasRegex().Replace(phone, " ext $1");
        }

        [GeneratedRegex(@"(?i)(?:\s+|[,;])ex\.?\s*(\d+)\s*$")]
        private static partial Regex ExtensionAliasRegex();
    }
}
