using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using Cinema.Api;
using Cinema.Application;
using Cinema.Domain;
using Cinema.Infrastructure;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Naive.EventStore;
using Naive.EventStore.PostgreSQL;

var builder = WebApplication.CreateBuilder(args);
await using var database = await DemoDatabase.StartAsync(CancellationToken.None);

var services = builder.Services;
services.AddHttpContextAccessor();
services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);
services.AddEventStore(store => store
    .UsePostgreSql(database.GetConnectionString())
    .AddMetadataEnricher<RequestMetadataEnricher>()
    .AddAggregate<Booking, string>(booking => booking
        .UseStreamId(GetEventsHandler.StreamKey)
        .AddEvent<SeatBooked>("seat-booked")
        .AddEvent<BookingCancelled>("booking-cancelled")));

services.AddScoped(typeof(Dispatcher<,>));
services.AddScoped<CountryValidator>();
services.AddScoped<IValidator<BookSeat>, BookSeatValidator>();
services.AddScoped<IHandler<BookSeat, Booking>, BookSeatHandler>();
services.AddScoped<IHandler<CancelBooking, Booking>, CancelBookingHandler>();
services.AddScoped<IHandler<GetBooking, Booking>, GetBookingHandler>();
services.AddScoped<IHandler<GetEvents, IReadOnlyList<StoredEvent>>, GetEventsHandler>();

var app = builder.Build();
app.MapBookingEndpoints();
await app.RunAsync();
