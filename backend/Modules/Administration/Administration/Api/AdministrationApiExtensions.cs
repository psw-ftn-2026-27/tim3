using Microsoft.Extensions.DependencyInjection;

namespace Administration.Api;

public static class AdministrationApiExtensions
{
    public static IMvcBuilder AddAdministrationControllers(this IMvcBuilder mvc)
    {
        return mvc.AddApplicationPart(typeof(AdministrationApiExtensions).Assembly);
    }
}
