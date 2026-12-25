using BookStore.Core.Interfaces;
using BookStore.Infrastructure;
using BookStore.Infrastructure.Email;
using BookStore.UseCases.Activity;
using BookStore.Web.Shop;
using BookStore.Web.Staff;
using Microsoft.AspNetCore.Authentication;

namespace BookStore.Web.Configurations;

public static class ServiceConfigs
{
  public static IServiceCollection AddServiceConfigs(this IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger, WebApplicationBuilder builder)
  {
    services.AddInfrastructureServices(builder.Configuration, logger)
            .AddMediatorSourceGen(logger);

    services.AddAuthentication(StaffSessionAuthentication.SchemeName)
      .AddScheme<AuthenticationSchemeOptions, StaffSessionAuthentication>(StaffSessionAuthentication.SchemeName, null)
      .AddScheme<AuthenticationSchemeOptions, CustomerSessionAuthentication>(CustomerSessionAuthentication.SchemeName, null);
    services.AddAuthorization();
    services.AddHttpContextAccessor().AddScoped<ICurrentStaff, CurrentStaff>();

    if (builder.Environment.IsDevelopment())
    {
      // Use a local test email server - configured in Aspire
      // See: https://ardalis.com/configuring-a-local-test-email-server/
      services.AddScoped<IEmailSender, MimeKitEmailSender>();

      // Otherwise use this:
      //builder.Services.AddScoped<IEmailSender, FakeEmailSender>();
    }
    else
    {
      services.AddScoped<IEmailSender, MimeKitEmailSender>();
    }

    logger.LogInformation("{Project} services registered", "Mediator Source Generator and Email Sender");

    return services;
  }


}
