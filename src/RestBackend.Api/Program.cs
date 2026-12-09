using Microsoft.EntityFrameworkCore;
using RestBackend.Api.Data;
using RestBackend.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidation();

var connString = "Data Source=GameStore.db";

builder.Services.AddDbContext<GameStoreContext>(options =>
    options.UseNpgsql(connString));
    
var app = builder.Build();

app.MapGamesEndpoints();

app.Run();
