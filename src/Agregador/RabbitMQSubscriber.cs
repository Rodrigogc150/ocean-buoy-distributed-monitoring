using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System;
using System.Text;

public class RabbitMQSubscriber : IDisposable
{
    private IConnection connection;
    private IModel channel;
    private readonly Action<string, string> messageHandler;
    private const string ExchangeName = "sensor_data";

    public RabbitMQSubscriber(Action<string, string> onMessageReceived, string hostName = "localhost")
    {
        messageHandler = onMessageReceived;

        var factory = new ConnectionFactory() { HostName = hostName };
        connection = factory.CreateConnection();
        channel = connection.CreateModel();

        // Garantir que o mesmo exchange do Publisher é usado
        channel.ExchangeDeclare(exchange: ExchangeName, type: ExchangeType.Topic);
        var queueName = channel.QueueDeclare().QueueName;

        // Subscrição a todos os sensores (sensor.Acelerometro, etc)
        channel.QueueBind(queue: queueName, exchange: ExchangeName, routingKey: "sensor.*");

        var consumer = new EventingBasicConsumer(channel);
        consumer.Received += (model, ea) =>
        {
            var routingKey = ea.RoutingKey;
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);

            messageHandler?.Invoke(routingKey, message);
        };

        channel.BasicConsume(queue: queueName, autoAck: true, consumer: consumer);
    }

    public void Dispose()
    {
        channel?.Close();
        connection?.Close();
        GC.SuppressFinalize(this);
    }
}
