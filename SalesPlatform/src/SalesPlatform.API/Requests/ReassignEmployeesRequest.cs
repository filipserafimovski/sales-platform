namespace SalesPlatform.API.Requests;

public sealed record ReassignEmployeesRequest(long FromManagerId, long ToManagerId);
