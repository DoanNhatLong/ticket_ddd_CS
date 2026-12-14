using Elastic.Clients.Elasticsearch;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using TrainBooking.Application.Stations;
using TrainBooking.Application.TrainTrips.Search;
using TrainBooking.Domain.Bookings;
using TrainBooking.Domain.Events;
using TrainBooking.Domain.Otp;
using TrainBooking.Domain.Promotions;
using TrainBooking.Domain.TrainTrips;
using TrainBooking.Domain.Trains;
using TrainBooking.Domain.Users;
using TrainBooking.Infrastructure.Entity;
using TrainBooking.Infrastructure.Redis;
using TrainBooking.Infrastructure.Repositories.BookingRepository;
using TrainBooking.Infrastructure.Repositories.SeatRepository;
using TrainBooking.Infrastructure.Repositories.TrainTripRepository;
using TrainBooking.Infrastructure.Repositories.UserRepository;
using TrainBooking.Infrastructure.Repositories.PromotionRepository;
using TrainBooking.Infrastructure.Repositories.EventRepository;
using TrainBooking.Infrastructure.Search;

namespace TrainBooking.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers infrastructure services: MySQL DbContext, repositories, Redis cache and Elasticsearch client.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        AddPersistence(services, configuration);
        AddCaching(services, configuration);
        AddSearch(services, configuration);

        return services;
    }

    private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. " +
                "For local development set it with 'dotnet user-secrets'.");
        }

        // Explicit server version instead of ServerVersion.AutoDetect: AutoDetect opens a DB
        // connection every time DbContext options are built (once per scope/request).
        var serverVersionText = configuration["Database:ServerVersion"];
        if (string.IsNullOrWhiteSpace(serverVersionText))
        {
            throw new InvalidOperationException(
                "'Database:ServerVersion' is not configured (e.g. \"8.0.46-mysql\").");
        }

        var serverVersion = ServerVersion.Parse(serverVersionText);

        services.AddDbContext<AppDbContext>(options =>
            options.UseMySql(connectionString, serverVersion));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<ITrainTripRepository, TrainTripRepository>();
        services.AddScoped<IPromotionRepository, PromotionRepository>();
        // Stale-cache experiment: event readings are cached in each API copy's own memory.
        services.AddMemoryCache();
        services.AddScoped<TicketedEventRepository>();
        services.AddScoped<ITicketedEventRepository>(sp => new LocallyCachedTicketedEventRepository(
            sp.GetRequiredService<TicketedEventRepository>(),
            sp.GetRequiredService<IMemoryCache>()));
        // The seat layout of a train is served from Redis; CachedSeatRepository decorates the EF Core one.
        services.AddScoped<SeatRepository>();
        services.AddScoped<ISeatRepository>(sp => new CachedSeatRepository(
            sp.GetRequiredService<SeatRepository>(),
            sp.GetRequiredService<IDistributedCache>(),
            sp.GetRequiredService<ILogger<CachedSeatRepository>>()));
    }

    private static void AddCaching(IServiceCollection services, IConfiguration configuration)
    {
        var redisConnectionString = configuration.GetConnectionString("Redis");
        if (string.IsNullOrWhiteSpace(redisConnectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'Redis' is not configured (e.g. \"localhost:6380,abortConnect=false\").");
        }

        // One multiplexer for the whole app, shared by the distributed cache and the OTP store.
        // With abortConnect=false it is created even when Redis is down and reconnects in the background.
        var redis = ConnectionMultiplexer.Connect(redisConnectionString);
        services.AddSingleton<IConnectionMultiplexer>(redis);

        // Inject IDistributedCache wherever caching is needed.
        services.AddStackExchangeRedisCache(options =>
        {
            options.ConnectionMultiplexerFactory = () => Task.FromResult<IConnectionMultiplexer>(redis);
            options.InstanceName = "TrainBooking:";
        });

        services.AddSingleton<IOtpStore, RedisOtpStore>();
    }

    private static void AddSearch(IServiceCollection services, IConfiguration configuration)
    {
        var urlText = configuration["Elasticsearch:Url"];
        if (!Uri.TryCreate(urlText, UriKind.Absolute, out var url))
        {
            throw new InvalidOperationException(
                "'Elasticsearch:Url' is not configured or is not a valid URL (e.g. \"http://localhost:9200\").");
        }

        var trainTripIndex = configuration["Elasticsearch:TrainTripIndex"];
        if (string.IsNullOrWhiteSpace(trainTripIndex))
        {
            throw new InvalidOperationException(
                "'Elasticsearch:TrainTripIndex' is not configured (e.g. \"train-trips\").");
        }

        var stationIndex = configuration["Elasticsearch:StationIndex"];
        if (string.IsNullOrWhiteSpace(stationIndex))
        {
            throw new InvalidOperationException(
                "'Elasticsearch:StationIndex' is not configured (e.g. \"stations\").");
        }

        services.AddSingleton(new ElasticsearchOptions(url, trainTripIndex, stationIndex));

        // The client is thread-safe and manages its own connections: one instance for the whole app.
        // Creating it does not connect, so the API still starts when Elasticsearch is down.
        services.AddSingleton(new ElasticsearchClient(
            new ElasticsearchClientSettings(url).RequestTimeout(TimeSpan.FromSeconds(5))));

        services.AddSingleton<SearchIndexBuilder>();
        services.AddScoped<IStationSuggester, ElasticsearchStationSuggester>();
        services.AddScoped<ITrainTripSearch, ElasticsearchTrainTripSearch>();
    }
}
