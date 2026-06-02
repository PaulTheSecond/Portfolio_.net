using Microsoft.Extensions.Options;
using AbstractPlatform.FormEngine.BusinessLogic.MessageBus.EventHandlers.IntegrationEvents.Abstract;
using AbstractPlatform.FormEngine.Web.Template.MessageBus.Events;

namespace AbstractPlatform.FormEngine.BusinessLogic.MessageBus.Listeners;

public sealed class MessageBusListener : MessageBusListenerBase
{
    private readonly ServiceNameOptions _serviceNameOptions;

    public MessageBusListener(
        IServiceProvider services,
        IRabbitReceiver rabbitHelper,
        IOptions<ServiceNameOptions> serviceNameOptions)
           : base(services, rabbitHelper)
    {
        _serviceNameOptions = serviceNameOptions.Value;
    }

    public override Task StartAsync(CancellationToken cancellation)
    {
        return SubscribeHandle<RmqObjectTypeAddModel, IRmqObjectTypeAddEventHandler>(_serviceNameOptions.ServiceName, cancellation);
    }
}
