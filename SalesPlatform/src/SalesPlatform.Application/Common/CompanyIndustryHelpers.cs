using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Common;

public static class CompanyIndustryHelpers
{
    public static string? NormalizeCustomIndustryName(
        CompanyIndustry industry,
        string? customIndustryName
    )
    {
        if (industry != CompanyIndustry.Other)
        {
            return null;
        }

        var normalized = customIndustryName?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new BusinessRuleException(
                "Custom industry name is required when industry is Other."
            );
        }

        if (normalized.Length > 120)
        {
            throw new BusinessRuleException("Custom industry name cannot exceed 120 characters.");
        }

        return normalized;
    }

    public static string FormatIndustry(CompanyIndustry industry, string? customIndustryName)
    {
        return industry == CompanyIndustry.Other
            ? NormalizeCustomIndustryName(industry, customIndustryName)!
            : industry.ToString();
    }
}
