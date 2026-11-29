using RabbitMQ.Client;
using System.Text;

namespace Wavy
{
    public class RabbitMQPublisher : IDisposable
    {
        private readonly IConnection _connection;
        private readonly IModel _channel;
        private const string ExchangeName = "sensor_data";

        public RabbitMQPublisher()
        {
            var factory = new ConnectionFactory()
            {
                HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost",
                Port = 5672,
                UserName = Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? "guest",
                Password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "guest"
            };

            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();

            // Criar exchange do tipo Topic
            _channel.ExchangeDeclare(
                exchange: ExchangeName,
                type: ExchangeType.Topic,
                durable: false
            );
        }

        public void PublicarDados(string sensorType, string mensagem)
        {
            var body = Encoding.UTF8.GetBytes(mensagem);
            _channel.BasicPublish(
                exchange: ExchangeName,
                routingKey: $"sensor.{sensorType.ToLower()}",
                basicProperties: null,
                body: body
            );
        }

        public void Dispose()
        {
            _channel?.Close();
            _connection?.Close();
            GC.SuppressFinalize(this);
        }
    }
}