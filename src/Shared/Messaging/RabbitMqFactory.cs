using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Shared.Options;

namespace Shared.Messaging;

public class RabbitMqFactory
{
    private readonly RabbitMqOptions _opt;
    public RabbitMqFactory(IOptions<RabbitMqOptions> opt) => _opt = opt.Value;
    public IConnection Create() => new ConnectionFactory
    {
        HostName = _opt.HostName,
        UserName = _opt.UserName,
        Password = _opt.Password,
        DispatchConsumersAsync = true
    }.CreateConnection();
    public RabbitMqOptions Options => _opt;
}
