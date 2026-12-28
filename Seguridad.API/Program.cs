using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Seguridad.Database;
using Seguridad.Models.Settings;
using Seguridad.Service.Commands;
using Seguridad.Service.Eva;
using Seguridad.Service.Identity;
using Seguridad.Service.Queries;
using System.Text;
using Seguridad.API.Filters;

var builder = WebApplication.CreateBuilder(args);
ConfigurationManager configuration = builder.Configuration;
// Add services to the container.
//Se suma MCP

builder.Services.Configure<Settings>(opts => configuration.GetSection("Settings").Bind(opts));
builder.Services.AddTransient<IUserTenantCommand, UserTenantCommand>();
builder.Services.AddTransient<IUserTenantQueries, UserTenantQueries>();
builder.Services.AddTransient<IUserQueries, UserQueries>();
builder.Services.AddTransient<IUserCommand, UserCommand>();
builder.Services.AddTransient<IProfileQueries, ProfileQueries>();
builder.Services.AddTransient<IProfileCommand, ProfileCommand>();
builder.Services.AddTransient<IUserService, UserService>();
builder.Services.AddTransient<ITenantQueries, TenantQueries>();
builder.Services.AddTransient<ITenantCommand, TenantCommand>();
builder.Services.AddTransient<IApplicationConfigQueries, ApplicationConfigQueries>();
builder.Services.AddTransient<IApplicationConfigCommand, ApplicationConfigCommand>();
builder.Services.AddTransient<IParamQueries, ParamQueries>();
builder.Services.AddTransient<IParamCommand, ParamCommand>();
builder.Services.AddTransient<IPermissionQueries, PermissionQueries>();
builder.Services.AddTransient<IPermissionCommand, PermissionCommand>();
builder.Services.AddTransient<IAudithCommand, AudithCommand>();
builder.Services.AddTransient<IEvaHelper, EvaHelper>();
builder.Services.AddTransient<IWhatsAppHelper, WhatsAppHelper>();
// Chat del asistente (Claude + MCP de la compañía). Ver Seguridad.Service/Asistente.
builder.Services.AddTransient<Seguridad.Service.Asistente.IAsistenteConfigResolver, Seguridad.Service.Asistente.AsistenteConfigResolver>();
builder.Services.AddTransient<Seguridad.Service.Asistente.IAsistenteService, Seguridad.Service.Asistente.AsistenteService>();
builder.Services.AddDbContext<ApplicationDbContext>(
  options => options.UseSqlServer(
      configuration.GetConnectionString("DefaultConnection")
  ));

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequiredLength = 5;
}).AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();

builder.Services.AddAuthentication(auth =>
{
    auth.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    auth.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options => {
    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidAudience = configuration["Settings:Audince"],
        ValidIssuer = configuration["Settings:Issuer"],
        RequireExpirationTime = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Settings:Key"])),
        ValidateIssuerSigningKey = true
    };
});

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.DictionaryKeyPolicy = null;
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
    // Numeros que llegan entre comillas: integraciones externas mandan campos
    // como facturas[].csh_inv en texto ("700060121"). Sin esto el enlace del
    // modelo falla con JsonException y, por [ApiController], la peticion se
    // devuelve con 400 sin llegar al metodo. Al reenviar a Migracion.API el
    // valor sale ya como numero, asi que alla no hace falta el mismo ajuste.
    options.JsonSerializerOptions.NumberHandling =
        System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString;
});


builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Seguridad.API", Version = "v1" });
    c.SchemaFilter<JsonNodeSchemaFilter>();
});

// CORS: origenes permitidos en appsettings.json -> "Cors:AllowedOrigins"
// (Seguimiento en Azure Static Web Apps, desarrollo local, etc.)
var corsOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("Front", policy => policy
        .WithOrigins(corsOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();


app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Seguridad.API v1"));


app.UseHttpsRedirection();

// CORS debe ir ANTES de UseAuthentication/UseAuthorization para que el
// preflight OPTIONS se responda sin exigir token.
app.UseCors("Front");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
