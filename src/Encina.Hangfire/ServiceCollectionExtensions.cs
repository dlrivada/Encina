using Encina.Hangfire.Health;
using Encina.Messaging.Health;
using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Encina.Hangfire;

/// <summary>
/// Extension methods for configuring Encina with Hangfire integration.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Encina Hangfire integration to the service collection.
    /// Registers job adapters for executing requests and notifications as background jobs.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional configuration action.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <c>null</c>.</exception>
    public static IServiceCollection AddEncinaHangfire(
        this IServiceCollection services,
        Action<EncinaHangfireOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new EncinaHangfireOptions();
        configure?.Invoke(options);

        // Register adapters as transient (Hangfire creates new instances per job)
        services.TryAddTransient(typeof(HangfireRequestJobAdapter<,>));
        services.TryAddTransient(typeof(HangfireNotificationJobAdapter<>));

        // Register health check if enabled
        if (options.ProviderHealthCheck.Enabled)
        {
            services.AddSingleton(options.ProviderHealthCheck);
            services.AddSingleton<IEncinaHealthCheck, HangfireHealthCheck>();
        }

        return services;
    }

    /// <summary>
    /// Enqueues a request to be executed as a Hangfire background job.
    /// </summary>
    /// <typeparam name="TRequest">The type of request.</typeparam>
    /// <typeparam name="TResponse">The type of response.</typeparam>
    /// <param name="client">The Hangfire background job client.</param>
    /// <param name="request">The request to execute.</param>
    /// <returns>The Hangfire job ID.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> or <paramref name="request"/> is <c>null</c>.</exception>
    public static string EnqueueRequest<TRequest, TResponse>(
        this IBackgroundJobClient client,
        TRequest request)
        where TRequest : IRequest<TResponse>
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(request);

        return client.Enqueue<HangfireRequestJobAdapter<TRequest, TResponse>>(
            adapter => adapter.ExecuteAsync(request, default));
    }

    /// <summary>
    /// Enqueues a request to be executed as a Hangfire background job, opting in to persisting
    /// the handler's response (and any failure) in Hangfire's own job storage.
    /// </summary>
    /// <typeparam name="TRequest">The type of request.</typeparam>
    /// <typeparam name="TResponse">The type of response.</typeparam>
    /// <param name="client">The Hangfire background job client.</param>
    /// <param name="request">The request to execute.</param>
    /// <returns>The Hangfire job ID.</returns>
    /// <remarks>
    /// Use only when <typeparamref name="TResponse"/> and any resulting <see cref="EncinaError"/>
    /// are known not to carry personal or health data (#1173); Hangfire's job storage sits outside
    /// Encina's retention, erasure and encryption controls. <see cref="EnqueueRequest{TRequest, TResponse}"/>
    /// is the safe default and does not persist the response.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> or <paramref name="request"/> is <c>null</c>.</exception>
    public static string EnqueueRequestWithResult<TRequest, TResponse>(
        this IBackgroundJobClient client,
        TRequest request)
        where TRequest : IRequest<TResponse>
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(request);

        return client.Enqueue<HangfireRequestJobAdapter<TRequest, TResponse>>(
            adapter => adapter.ExecuteAndReturnResultAsync(request, default));
    }

    /// <summary>
    /// Schedules a request to be executed as a Hangfire background job after a delay.
    /// </summary>
    /// <typeparam name="TRequest">The type of request.</typeparam>
    /// <typeparam name="TResponse">The type of response.</typeparam>
    /// <param name="client">The Hangfire background job client.</param>
    /// <param name="request">The request to execute.</param>
    /// <param name="delay">The delay before execution.</param>
    /// <returns>The Hangfire job ID.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> or <paramref name="request"/> is <c>null</c>.</exception>
    public static string ScheduleRequestWithDelay<TRequest, TResponse>(
        this IBackgroundJobClient client,
        TRequest request,
        TimeSpan delay)
        where TRequest : IRequest<TResponse>
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(request);

        return client.Schedule<HangfireRequestJobAdapter<TRequest, TResponse>>(
            adapter => adapter.ExecuteAsync(request, default),
            delay);
    }

    /// <summary>
    /// Schedules a request to be executed as a Hangfire background job at a specific time.
    /// </summary>
    /// <typeparam name="TRequest">The type of request.</typeparam>
    /// <typeparam name="TResponse">The type of response.</typeparam>
    /// <param name="client">The Hangfire background job client.</param>
    /// <param name="request">The request to execute.</param>
    /// <param name="enqueueAt">The time to execute the job.</param>
    /// <returns>The Hangfire job ID.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> or <paramref name="request"/> is <c>null</c>.</exception>
    public static string ScheduleRequestAt<TRequest, TResponse>(
        this IBackgroundJobClient client,
        TRequest request,
        DateTimeOffset enqueueAt)
        where TRequest : IRequest<TResponse>
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(request);

        return client.Schedule<HangfireRequestJobAdapter<TRequest, TResponse>>(
            adapter => adapter.ExecuteAsync(request, default),
            enqueueAt);
    }

    /// <summary>
    /// Enqueues a notification to be published as a Hangfire background job.
    /// </summary>
    /// <typeparam name="TNotification">The type of notification.</typeparam>
    /// <param name="client">The Hangfire background job client.</param>
    /// <param name="notification">The notification to publish.</param>
    /// <returns>The Hangfire job ID.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> or <paramref name="notification"/> is <c>null</c>.</exception>
    public static string EnqueueNotification<TNotification>(
        this IBackgroundJobClient client,
        TNotification notification)
        where TNotification : INotification
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(notification);

        return client.Enqueue<HangfireNotificationJobAdapter<TNotification>>(
            adapter => adapter.PublishAsync(notification, default));
    }

    /// <summary>
    /// Schedules a notification to be published as a Hangfire background job after a delay.
    /// </summary>
    /// <typeparam name="TNotification">The type of notification.</typeparam>
    /// <param name="client">The Hangfire background job client.</param>
    /// <param name="notification">The notification to publish.</param>
    /// <param name="delay">The delay before execution.</param>
    /// <returns>The Hangfire job ID.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> or <paramref name="notification"/> is <c>null</c>.</exception>
    public static string ScheduleNotificationWithDelay<TNotification>(
        this IBackgroundJobClient client,
        TNotification notification,
        TimeSpan delay)
        where TNotification : INotification
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(notification);

        return client.Schedule<HangfireNotificationJobAdapter<TNotification>>(
            adapter => adapter.PublishAsync(notification, default),
            delay);
    }

    /// <summary>
    /// Schedules a notification to be published as a Hangfire background job at a specific time.
    /// </summary>
    /// <typeparam name="TNotification">The type of notification.</typeparam>
    /// <param name="client">The Hangfire background job client.</param>
    /// <param name="notification">The notification to publish.</param>
    /// <param name="enqueueAt">The time to execute the job.</param>
    /// <returns>The Hangfire job ID.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> or <paramref name="notification"/> is <c>null</c>.</exception>
    public static string ScheduleNotificationAt<TNotification>(
        this IBackgroundJobClient client,
        TNotification notification,
        DateTimeOffset enqueueAt)
        where TNotification : INotification
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(notification);

        return client.Schedule<HangfireNotificationJobAdapter<TNotification>>(
            adapter => adapter.PublishAsync(notification, default),
            enqueueAt);
    }

    /// <summary>
    /// Adds a recurring request job to Hangfire.
    /// </summary>
    /// <typeparam name="TRequest">The type of request.</typeparam>
    /// <typeparam name="TResponse">The type of response.</typeparam>
    /// <param name="manager">The recurring job manager.</param>
    /// <param name="recurringJobId">The unique identifier for the recurring job.</param>
    /// <param name="request">The request to execute.</param>
    /// <param name="cronExpression">The CRON expression for scheduling.</param>
    /// <param name="options">The recurring job options (optional).</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="manager"/>, <paramref name="recurringJobId"/>, <paramref name="request"/> or
    /// <paramref name="cronExpression"/> is <c>null</c>.
    /// </exception>
    public static void AddOrUpdateRecurringRequest<TRequest, TResponse>(
        this IRecurringJobManager manager,
        string recurringJobId,
        TRequest request,
        string cronExpression,
        RecurringJobOptions? options = null)
        where TRequest : IRequest<TResponse>
    {
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(recurringJobId);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(cronExpression);

        manager.AddOrUpdate<HangfireRequestJobAdapter<TRequest, TResponse>>(
            recurringJobId,
            adapter => adapter.ExecuteAsync(request, default),
            cronExpression,
            options ?? new RecurringJobOptions());
    }

    /// <summary>
    /// Adds a recurring notification job to Hangfire.
    /// </summary>
    /// <typeparam name="TNotification">The type of notification.</typeparam>
    /// <param name="manager">The recurring job manager.</param>
    /// <param name="recurringJobId">The unique identifier for the recurring job.</param>
    /// <param name="notification">The notification to publish.</param>
    /// <param name="cronExpression">The CRON expression for scheduling.</param>
    /// <param name="options">The recurring job options (optional).</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="manager"/>, <paramref name="recurringJobId"/>, <paramref name="notification"/> or
    /// <paramref name="cronExpression"/> is <c>null</c>.
    /// </exception>
    public static void AddOrUpdateRecurringNotification<TNotification>(
        this IRecurringJobManager manager,
        string recurringJobId,
        TNotification notification,
        string cronExpression,
        RecurringJobOptions? options = null)
        where TNotification : INotification
    {
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(recurringJobId);
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentNullException.ThrowIfNull(cronExpression);

        manager.AddOrUpdate<HangfireNotificationJobAdapter<TNotification>>(
            recurringJobId,
            adapter => adapter.PublishAsync(notification, default),
            cronExpression,
            options ?? new RecurringJobOptions());
    }
}
