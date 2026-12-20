using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using OrdersService.Data;
using OrdersService.Messaging;
using OrdersService.Services;
using Shared.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options => {options.JsonSerializerOptions.Converters.Add( new JsonStringEnumConverter());});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddDbContext<OrdersDbContext>(options => {options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));});
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddSingleton<RabbitMqConnection>(provider => {
    var configuration = provider.GetRequiredService<IConfiguration>();
    return new RabbitMqConnection(configuration["RabbitMQ:Host"]!, configuration["RabbitMQ:Username"]!, configuration["RabbitMQ:Password"]!);
});

builder.Services.AddHostedService<OutboxPublisher>();
builder.Services.AddHostedService<PaymentResultConsumer>();
var app = builder.Build();
using (var scope = app.Services.CreateScope()) {
    var context = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
    await context.Database.EnsureCreatedAsync();
}

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();