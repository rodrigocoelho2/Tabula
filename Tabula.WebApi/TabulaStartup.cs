using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Tabula.WebApi.Extensions.Authentication;
using Tabula.WebApi.Extensions.Data;
using Tabula.WebApi.Extensions.Globalization;
using Tabula.WebApi.Extensions.Mvc;
using Tabula.WebApi.Features;
using Tabula.WebApi.Features.Bgg.Services;
using Tabula.WebApi.Features.Games.Repositories;
using Tabula.WebApi.Features.Games.Services;
using Tabula.WebApi.Features.Plays.Repositories;
using Tabula.WebApi.Features.Plays.Services;
using Tabula.WebApi.Features.Rules.Repositories;
using Tabula.WebApi.Features.Rules.Services;
using Tabula.WebApi.Features.Users.Repositories;
using Tabula.WebApi.Features.Users.Services;

namespace Tabula.WebApi;

/// <summary>
/// Service registration and request pipeline of the WebApi.
/// </summary>
internal static class TabulaStartup
{
    private const string UserAgent = "Tabula/1.0 (+https://github.com/rodrigocoelho2/Tabula)";

    /// <summary>
    /// Registers every service. All services and repositories are singletons; each repository is registered before its
    /// service. With the claude-cli key the rules assistant is on; with a BoardGameGeek token, BGG search is.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration.</param>
    /// <param name="environment">The hosting environment.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddTabula(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
    {
        services.AddOptions<TabulaOptions>()
            .Bind(configuration.GetSection(TabulaOptions.SectionName))
            .Validate(static o => !string.IsNullOrWhiteSpace(o.ApiKey), "Tabula:ApiKey is required (env Tabula__ApiKey, TABULA_API_KEY in .env).")
            .ValidateOnStart();

        services.AddControllers()
            .ConfigureApplicationPartManager(manager => manager.FeatureProviders.Add(new InternalControllerFeatureProvider()))
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddAuthentication(ApiKeyAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationHandler.SchemeName, null);
        services.AddAuthorization();

        if (environment.IsDevelopment())
        {
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(o => o.EnableAnnotations());
        }

        // Outgoing calls: BoardGameGeek, the games' pictures (downloaded once), and Claude (a big rulebook can take a while to read).
        services.AddHttpClient(BggClient.HttpClientName, static client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        });
        services.AddHttpClient(CoverService.HttpClientName, static client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        });
        services.AddHttpClient(RulesAiClient.HttpClientName, static client =>
        {
            client.Timeout = TimeSpan.FromMinutes(5);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        });

        // Infrastructure
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IGlobalizationHelper, GlobalizationHelper>();
        services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();
        services.AddSingleton<BggClient>();
        services.AddSingleton<RulesAiClient>();

        // Repositories
        services.AddSingleton<IUserRepository, UserRepository>();
        services.AddSingleton<IGameRepository, GameRepository>();
        services.AddSingleton<ICoverRepository, CoverRepository>();
        services.AddSingleton<IPlayRepository, PlayRepository>();
        services.AddSingleton<IRuleRepository, RuleRepository>();

        // Services
        services.AddSingleton<IUserService, UserService>();
        services.AddSingleton<IGameService, GameService>();
        services.AddSingleton<ICoverService, CoverService>();
        services.AddSingleton<IPlayService, PlayService>();
        services.AddSingleton<IRulesService, RulesService>();

        return services;
    }

    /// <summary>
    /// Configures the request pipeline.
    /// </summary>
    /// <param name="app">The application.</param>
    /// <returns>The application.</returns>
    public static WebApplication UseTabula(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        var settings = app.Services.GetRequiredService<IOptions<TabulaOptions>>().Value;
        app.Logger.LogInformation(
            "Rules assistant: {Ai}",
            settings.HasAi ? "Claude (" + settings.Model + ")" : "off (set TABULA_AI_API_KEY, the key of the claude-cli container)");
        app.Logger.LogInformation(
            "BoardGameGeek: {Bgg}",
            settings.HasBgg ? "on" : "off (set BGG_TOKEN to search BGG; the starter shelf and adding by hand work without it)");

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        return app;
    }
}
