using Tabula.WebApi;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddTabula(builder.Configuration, builder.Environment);

var app = builder.Build();
app.UseTabula();
await app.RunAsync();
