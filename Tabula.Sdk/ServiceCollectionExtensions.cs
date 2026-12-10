using Tabula.Library.Constants;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Tabula.Sdk;

/// <summary>
/// Where the WebApi is and the key to call it, bound from the "TabulaApi" section.
/// </summary>
public sealed class TabulaClientOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "TabulaApi";

    /// <summary>Gets or sets the WebApi base URL, e.g. http://webapi:8080/.</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>Gets or sets the key sent in x-api-key.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the request timeout.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(4);
}

/// <summary>
/// Registers <see cref="TabulaClient"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the typed client with its base address and x-api-key header.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration holding the "TabulaApi" section.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddTabulaClient(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(TabulaClientOptions.SectionName).Get<TabulaClientOptions>() ?? new TabulaClientOptions();
        if (!Uri.TryCreate(options.Url, UriKind.Absolute, out var baseAddress))
        {
            throw new InvalidOperationException("TabulaApi:Url must be an absolute URL (env TabulaApi__Url).");
        }

        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException("TabulaApi:ApiKey is required (env TabulaApi__ApiKey).");
        }

        // A trailing slash makes relative paths ("library/home") append to the base path instead of replacing it.
        var normalizedBase = baseAddress.AbsoluteUri.EndsWith('/') ? baseAddress : new Uri(baseAddress.AbsoluteUri + "/");

        services.AddHttpClient<TabulaClient>(client =>
        {
            client.BaseAddress = normalizedBase;
            client.Timeout = options.Timeout;
            client.DefaultRequestHeaders.Add(ApiHeaders.ApiKey, options.ApiKey);
        });

        return services;
    }
}
