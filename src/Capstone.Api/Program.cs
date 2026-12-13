using Capstone.Api.Wiring;

var builder = WebApplication.CreateBuilder(args);
var wiring = new Lab10Wiring();
wiring.AddServices(builder.Services);

var app = builder.Build();
wiring.MapEndpoints(app);
app.Run();
