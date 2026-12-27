using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using Cinema.Api;
using Cinema.Api.Models.Requests;
using Cinema.Api.Models.Requests.Validators;
using Cinema.Application.Bookings;
using Cinema.Application.Bookings.Commands.Book;
using Cinema.Application.Bookings.Commands.Cancel;
using Cinema.Application.Bookings.Queries.Get;
using Cinema.Application.Bookings.Queries.GetEvents;
using Cinema.Application.Common;
using Cinema.Infrastructure;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Naive.EventStore;

var builder = WebApplication.CreateBuilder(args);
await using var database = await DemoDatabase.StartAsync(CancellationToken.None);

var services = builder.Services;
services.AddHttpContextAccessor();
services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);
services.AddCinemaEventStore(database.GetConnectionString());

services.AddScoped(typeof(Dispatcher<,>));
services.AddScoped<IValidator<BookSeatRequest>, BookSeatRequestValidator>();
services.AddScoped<IHandler<BookSeatCommand, BookingDto>, BookSeatHandler>();
services.AddScoped<IHandler<CancelBookingCommand, BookingDto>, CancelBookingHandler>();
services.AddScoped<IHandler<GetBookingQuery, BookingDto>, GetBookingHandler>();
services.AddScoped<IHandler<GetEventsQuery, IReadOnlyList<StoredEvent>>, GetEventsHandler>();

var app = builder.Build();
app.MapBookingEndpoints();
await app.RunAsync();
