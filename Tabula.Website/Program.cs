using Tabula.Website;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddTabulaWebsite(builder.Configuration);

var app = builder.Build();
app.UseTabulaWebsite();
await app.RunAsync();
