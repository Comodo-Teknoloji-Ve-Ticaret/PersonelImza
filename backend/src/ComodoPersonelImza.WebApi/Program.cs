using ComodoPersonelImza.Application.Interfaces;
using ComodoPersonelImza.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IPersonelImzaService, InMemoryPersonelImzaService>();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.SetIsOriginAllowed(_ => true)
     .AllowAnyHeader()
     .AllowAnyMethod()));

var app = builder.Build();
app.UseCors();

var api = app.MapGroup("/api");

api.MapGet("/health", () => Results.Ok(new { status = "ok", service = "ComodoPersonelImza" }));
api.MapGet("/packages", (IPersonelImzaService svc) => Results.Ok(svc.GetPackages()));
api.MapGet("/dossiers", (IPersonelImzaService svc) => Results.Ok(svc.GetDossiers()));
api.MapGet("/dossiers/{id}", (string id, IPersonelImzaService svc) =>
    svc.GetDossierById(id) is { } d ? Results.Ok(d) : Results.NotFound());
api.MapPost("/dossiers", (CreateDossierRequest req, IPersonelImzaService svc) =>
    Results.Ok(svc.CreateDossier(req)));

api.MapGet("/public/sign/{token}", (string token, IPersonelImzaService svc) =>
    svc.GetDossierByToken(token) is { } d ? Results.Ok(d) : Results.NotFound());

api.MapPost("/public/sign/{token}/approve-page", (string token, ApprovePageRequest req, IPersonelImzaService svc) =>
    svc.ApprovePage(token, req) is { } d ? Results.Ok(d) : Results.NotFound());

api.MapPost("/public/sign/{token}/approve-all", (string token, IPersonelImzaService svc) =>
    svc.ApproveAllPages(token, "192.168.1.25") is { } d ? Results.Ok(d) : Results.NotFound());

api.MapPost("/public/sign/{token}/complete", (string token, CompleteSigningRequest req, IPersonelImzaService svc) =>
    svc.CompleteDossier(token, req) is { } d ? Results.Ok(d) : Results.NotFound());

app.Run();
