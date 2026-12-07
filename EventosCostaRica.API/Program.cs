using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using EventosCostaRica.API.Filtros;
using EventosCostaRica.API.Middleware;
using EventosCostaRica.Application.Configuracion;
using EventosCostaRica.Application.Dtos;
using EventosCostaRica.Application.Seguridad;

var builder = WebApplication.CreateBuilder(args);

const string PoliticaCors = "WebMvc";

builder.Services.AddControllers(options =>
{
    // Filtro global (Unidad 6): manejo centralizado de excepciones de los controladores
    options.Filters.Add<FiltroExcepcionesApi>();
})
.ConfigureApiBehaviorOptions(options =>
{
    // Los errores de Data Annotations se devuelven con el mismo formato Respuesta { esCorrecto, mensaje, codigo }
    options.InvalidModelStateResponseFactory = contexto =>
    {
        var errores = contexto.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
        return new BadRequestObjectResult(RespuestaFactory.Error<object>(string.Join(" ", errores)));
    };
});

// Repositorios, servicios, Identity, AutoMapper y BD: el mismo registro que usa la Web MVC
builder.Services.AgregarEventosCostaRica(builder.Configuration);

// ----- Autenticacion JWT: todos los endpoints protegidos validan el token y el rol -----
var configuracionJwt = builder.Configuration.GetSection(ConfiguracionJwt.Seccion).Get<ConfiguracionJwt>()
    ?? throw new InvalidOperationException("Falta la sección Jwt en appsettings.json");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = configuracionJwt.Emisor,
            ValidAudience = configuracionJwt.Audiencia,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuracionJwt.Clave)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

// ----- CORS: la Web MVC (otro puerto) llama a esta API desde el navegador con AJAX -----
var origenes = builder.Configuration.GetSection("Cors:OrigenesPermitidos").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy(PoliticaCors, politica => politica
        .WithOrigins(origenes)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

// ----- Swagger (documentacion y pruebas de la API) -----
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "API interna Eventos Costa Rica",
        Version = "v1",
        Description = "Cartelera, carrito, compras, reseñas, dashboard y administración. Autenticación JWT por rol."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Pegue el token obtenido en POST /api/auth/login"
    });
    options.AddSecurityRequirement(documento => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", documento)] = []
    });

    var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    options.IncludeXmlComments(xml);
});

var app = builder.Build();

// La base de datos (migraciones + datos semilla) la inicializa la Web MVC al arrancar

app.UseMiddleware<MiddlewareGlobalExceptionHandler>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.DocumentTitle = "API Eventos Costa Rica");
}

app.UseHttpsRedirection();
app.UseCors(PoliticaCors);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
