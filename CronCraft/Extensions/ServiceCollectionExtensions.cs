using CronCraft.Models;
using CronCraft.Providers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace CronCraft.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds CronCraft and its configuration options to the service collection.
    /// </summary>
    /// <param name="services">The service collection to add CronCraft to.</param>
    /// <param name="configure">
    /// An optional delegate used to configure <see cref="CronSettings"/>.
    /// </param>
    /// <returns>The service collection so that additional calls can be chained.</returns>
    /// <remarks>
    /// Register localization providers as <see cref="ICronLocalizationProvider"/> services.
    /// A matching provider in the options takes precedence. Otherwise the last registered
    /// provider for the configured language is used.
    /// </remarks>
    public static IServiceCollection AddCronCraft(
        this IServiceCollection services,
        Action<CronSettings>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<CronSettings>();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IPostConfigureOptions<CronSettings>, ConfigureCronLocalization>());

        if (configure is not null)
            services.Configure(configure);

        services.AddSingleton<CronCraftService>();

        return services;
    }

    private sealed class ConfigureCronLocalization(IEnumerable<ICronLocalizationProvider> providers)
        : IPostConfigureOptions<CronSettings>
    {
        public void PostConfigure(string? name, CronSettings options)
        {
            if (name != Options.DefaultName || options.Language is null
                || options.GetMatchingLocalizationProvider() is not null)
                return;

            var registered = providers.LastOrDefault(provider =>
                string.Equals(provider.Language, options.Language, StringComparison.OrdinalIgnoreCase));
            if (registered is not null)
                options.LocalizationProvider = registered;
        }
    }
}
