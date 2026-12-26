using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WaveLink.Client.DependencyInjection;

/// <summary>Registers the Wave Link client.</summary>
public static class WaveLinkServiceCollectionExtensions
{
    /// <summary>Adds one <see cref="WaveLinkClient"/> for the whole application. It still has to be connected.</summary>
    /// <param name="services">The services to add it to.</param>
    /// <param name="configure">Changes the options.</param>
    /// <returns>The services.</returns>
    public static IServiceCollection AddWaveLinkClient(
        this IServiceCollection services,
        Action<WaveLinkClientOptions>? configure = null
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        OptionsBuilder<WaveLinkClientOptions> options =
            services.AddOptions<WaveLinkClientOptions>();
        if (configure is not null)
        {
            _ = options.Configure(configure);
        }

        services.TryAddSingleton(static provider => new WaveLinkClient(
            provider.GetRequiredService<IOptions<WaveLinkClientOptions>>().Value,
            provider.GetService<ILogger<WaveLinkClient>>()
        ));
        return services;
    }
}
