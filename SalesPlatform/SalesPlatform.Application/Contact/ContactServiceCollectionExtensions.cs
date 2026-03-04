using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Contact.Handlers;

namespace SalesPlatform.Application.Contact;

public static class ContactServiceCollectionExtensions
{
    public static IServiceCollection AddContactHandlers(this IServiceCollection services)
    {
        services.AddScoped<CreateContactHandler>();
        services.AddScoped<UpdateContactHandler>();
        services.AddScoped<GetContactByIdHandler>();
        services.AddScoped<GetContactsByCompanyIdHandler>();
        services.AddScoped<DeleteContactHandler>();

        return services;
    }
}