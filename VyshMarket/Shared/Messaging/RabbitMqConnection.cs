using RabbitMQ.Client;

namespace Shared.Messaging;
public class RabbitMqConnection : IDisposable {
    public const string PaymentRequestsQueue = "payment_requests";
    public const string PaymentResultsQueue = "payment_results";
    private readonly ConnectionFactory _factory;
    private readonly object _lock = new();
    private IConnection? _connection;
    public RabbitMqConnection(string host, string username, string password) {
            _factory = new ConnectionFactory {
            HostName = host,
            UserName = username,
            Password = password,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
            DispatchConsumersAsync = true
        };
    }

    public IModel CreateChannel() {
        lock (_lock) {
            if (_connection == null || !_connection.IsOpen) {
                _connection?.Dispose();
                _connection = _factory.CreateConnection();
            }
            var channel = _connection.CreateModel();
            channel.QueueDeclare(
                queue: PaymentRequestsQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null
            );
            channel.QueueDeclare(
                queue: PaymentResultsQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null
            );

            return channel;
        }
    }
    public void Dispose() {
        lock (_lock) {
            _connection?.Dispose();
            _connection = null;
        }
    }
}