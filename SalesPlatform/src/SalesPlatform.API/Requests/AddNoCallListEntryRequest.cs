namespace SalesPlatform.API.Requests;

public record AddNoCallListEntryRequest(long? ContactId, long? CompanyId, string Reason);
