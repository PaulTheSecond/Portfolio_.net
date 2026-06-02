using AutoMapper;
using Microsoft.Extensions.Logging;
using AbstractPlatform.FormEngine.Web.Template.MessageBus.Events;
using AbstractPlatform.FormEngine.Web.Template.Models.ObjectTypeService;
using AbstractPlatform.FormEngine.Web.Template.Services.Interfaces;

namespace AbstractPlatform.FormEngine.BusinessLogic.MessageBus.EventHandlers.IntegrationEvents.Concrete;

public sealed class RmqObjectTypeAddEventHandler
    : ConsumedIntegrationEventBaseHandler<RmqObjectTypeAddModel>, Abstract.IRmqObjectTypeAddEventHandler
{
    public sealed class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<RmqObjectTypeAddModel, ObjectTypeCreateModel>()
                .ForMember(dest => dest.Types, opt => opt.MapFrom(source => source.Types));

            CreateMap<RmqObjectType, ObjectTypeDto>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(source => source.Id))
                .ForMember(dest => dest.FullName, opt => opt.MapFrom(source => source.FullName))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(source => source.Name))
                .ForMember(dest => dest.Properties, opt => opt.MapFrom(source => source.Properties));

            CreateMap<RmqObjectProperty, ObjectTypePropertyDto>()
                .ForMember(dest => dest.SysName, opt => opt.MapFrom(source => source.SysName))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(source => source.Name))
                .ForMember(dest => dest.Type, opt => opt.MapFrom(source => source.Type));
        }
    }

    private readonly IObjectTypeService _objectTypeService;
    private readonly IMapper _mapper;

    public RmqObjectTypeAddEventHandler(ILoggerFactory loggerFactory,
        IObjectTypeService objectTypeService,
        IMapper mapper) : base(loggerFactory)
    {
        _objectTypeService = objectTypeService;
        _mapper = mapper;
    }

    protected override async Task HandleEvent(RmqObjectTypeAddModel message, CancellationToken cancellation)
    {
        await _objectTypeService.RegisterObjectTypes(
            _mapper.Map<RmqObjectTypeAddModel, ObjectTypeCreateModel>(message),
            cancellation);
    }
}
