using DevHangar.Core.Abstractions;

namespace DevHangar.Api.Contracts;

public static class ComposeServiceDtoExtensions
{
    public static ComposeServiceDto ToDto(this ComposeService service)
    {
        return new ComposeServiceDto(service.ServiceName, service.Container.Name, service.Container.State, service.Image, service.IsPrimary);
    }
}
