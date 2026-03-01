using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Analytics;
using SalesPlatform.Application.Company;
using SalesPlatform.Application.Contact;
using SalesPlatform.Application.Employee;
using SalesPlatform.Application.FollowUp;
using SalesPlatform.Application.Lead;
using SalesPlatform.Application.NoCallList;
using SalesPlatform.Application.Order;
using SalesPlatform.Application.OrderItem;
using SalesPlatform.Application.Product;

namespace SalesPlatform.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services
    )
    {
        services
            .AddAnalyticsHandlers()
            .AddCompanyHandlers()
            .AddContactHandlers()
            .AddEmployeeHandlers()
            .AddFollowUpHandlers()
            .AddLeadHandlers()
            .AddNoCallListHandlers()
            .AddOrderHandlers()
            .AddOrderItemHandlers()
            .AddProductHandlers();

        return services;
    }
}