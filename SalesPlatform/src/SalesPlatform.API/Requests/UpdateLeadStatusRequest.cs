using SalesPlatform.Domain.Enums;

namespace SalesPlatform.API.Requests;

public record UpdateLeadStatusRequest(LeadStatus Status);
