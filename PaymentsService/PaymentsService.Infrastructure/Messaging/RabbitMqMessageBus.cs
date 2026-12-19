// using System.Text;
// using System.Text.Json;
// using Microsoft.Extensions.Configuration;
// using PaymentsService.Application.Interfaces;
// using RabbitMQ.Client;

// namespace PaymentsService.Infrastructure.Messaging;

// public class RabbitMqMessageBus : IMessageBus, IAsyncDisposable
// {
//     private readonly IConnection _connection;
//     private readonly IChannel _channel;

//     public RabbitMqMessageBus(IConfiguration config)
//     {
//         var factory = new ConnectionFactory
//         {
//             HostName = config["RabbitMq:Host"] ?? "localhost",
//             UserName = config["RabbitMq:User"] ?? "guest",
//             Password = config["RabbitMq:Pass"] ?? "guest"
//         };
//         _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
//         _channel = _connection.CreateChannelAsync().GetAwaiter().GetResult();
//         _channel.ExchangeDeclareAsync("payments", ExchangeType.Topic, durable: true)
//             .GetAwaiter().GetResult();
//     }

//     public async Task PublishAsync<T>(T message, CancellationToken ct = default) where T : class
//     {
//         var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
//         await _channel.BasicPublishAsync(
//             exchange: "payments",
//             routingKey: typeof(T).Name,
//             body: body,
//             cancellationToken: ct);
//     }

//     public async ValueTask DisposeAsync()
//     {
//         await _channel.DisposeAsync();
//         await _connection.DisposeAsync();
//     }
// }