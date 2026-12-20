using Microsoft.EntityFrameworkCore;
using PaymentsService.Data;
using PaymentsService.Messaging;
using PaymentsService.Services;
using Shared.Messaging;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddDbContext<PaymentsDbContext>(options => {options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));});
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddSingleton<RabbitMqConnection>(provider => {
    var configuration = provider.GetRequiredService<IConfiguration>();
    return new RabbitMqConnection(configuration["RabbitMQ:Host"]!, configuration["RabbitMQ:Username"]!,configuration["RabbitMQ:Password"]!);
});
builder.Services.AddHostedService<PaymentRequestConsumer>();
builder.Services.AddHostedService<InboxProcessor>();
builder.Services.AddHostedService<OutboxPublisher>();
var app = builder.Build();
using (var scope = app.Services.CreateScope()) {
    var context = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
    await context.Database.EnsureCreatedAsync();
}

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();