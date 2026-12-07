using System.Text;
using Amazon.Runtime;
using Amazon.S3;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Options;
using EventSalesDashboard.Infrastructure.Persistence;
using EventSalesDashboard.Infrastructure.Services.Auth;
using EventSalesDashboard.Infrastructure.Services.Email;
using EventSalesDashboard.Infrastructure.Services.Image;
using EventSalesDashboard.Infrastructure.Services.Storage;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EventSalesDashboard.Infrastructure;

public static class DependencyInjection
{
  public static IServiceCollection AddInfrastructure(
      this IServiceCollection services)
  {
    services.AddOptions<DatabaseOptions>()
        .BindConfiguration(DatabaseOptions.SectionName)
        .ValidateDataAnnotations()
        .ValidateOnStart();

    services.AddOptions<JwtOptions>()
        .BindConfiguration(JwtOptions.SectionName)
        .ValidateDataAnnotations()
        .ValidateOnStart();

    services.AddOptions<S3Options>()
        .BindConfiguration(S3Options.SectionName)
        .ValidateDataAnnotations()
        .ValidateOnStart();

    services.AddOptions<EmailOptions>()
        .BindConfiguration(EmailOptions.SectionName)
        .ValidateDataAnnotations()
        .ValidateOnStart();

    services.AddDbContext<EventSalesDashboardContext>((serviceProvider, options) =>
        {
          var dbOptions = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
          options.UseNpgsql(dbOptions.ConnectionString);
        });

    services.AddIdentityCore<User>(options =>
        {
          options.Password.RequiredLength = 8;
          options.User.RequireUniqueEmail = true;
          options.SignIn.RequireConfirmedEmail = true;
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<EventSalesDashboardContext>()
        .AddSignInManager()
        .AddDefaultTokenProviders();

    services.AddAuthentication(options =>
        {
          options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
          options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer();

    services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
        .Configure<IOptions<JwtOptions>>((bearerOptions, jwtOptionsAccessor) =>
        {
          var jwtOptions = jwtOptionsAccessor.Value;

          bearerOptions.TokenValidationParameters = new TokenValidationParameters
          {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                      Encoding.UTF8.GetBytes(jwtOptions.Key))
          };
        });

    services.AddAuthorizationBuilder()
        .AddPolicy(AuthPolicies.VerifiedEmail, policy =>
        {
          policy.RequireAuthenticatedUser();
          policy.AddRequirements(new EmailConfirmedRequirement());
        });

    services.AddScoped<IAuthorizationHandler, EmailConfirmedHandler>();

    services.AddScoped<ITokenService, TokenService>();
    services.AddTransient<IEmailSender, MailKitEmailSender>();
    services.AddTransient<IBlobStorage, S3BlobStorage>();
    services.AddSingleton<IImageProcessor, ImageProcessor>();
    services.AddSingleton<IImageUrlService, ImageUrlService>();
    services.AddSingleton<IAmazonS3>(sp =>
    {
      var options = sp.GetRequiredService<IOptions<S3Options>>().Value;
      var credentials = new BasicAWSCredentials(options.AccessKey, options.SecretAccessKey);
      var config = new AmazonS3Config
      {
        ServiceURL = options.Endpoint,
        AuthenticationRegion = options.Region,
        ForcePathStyle = true
      };

      return new AmazonS3Client(credentials, config);
    });

    return services;
  }
}
