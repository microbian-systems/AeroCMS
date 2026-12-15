using Aero.Cms.DefaultHost;
using Aero.Cms.Web.Areas.Api.V1;
using Aero.Cms.Web.Bootstrap;

var builder = WebApplication.CreateBuilder(args);

await builder.AddAeroCmsAsync<Program>(args, AeroCmsDefaultHostCatalog.Configure);
builder.Services.AddAeroCmsDefaultHost();
builder.Services.AddPublicCmsQueryApi();

var app = builder.Build();

app.UseAeroCms();
app.MapPublicCmsQueryApi();
app.MapAeroCmsDefaultHost();

await app.RunAsync();
