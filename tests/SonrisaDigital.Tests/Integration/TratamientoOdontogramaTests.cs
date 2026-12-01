using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SonrisaDigital.Data;
using SonrisaDigital.Data.Entities;
using SonrisaDigital.Data.Repositories;
using SonrisaDigital.Data.Tenancy;
using SonrisaDigital.Data.Tiempo;
using SonrisaDigital.Services.Auditoria;
using SonrisaDigital.Services.Autenticacion;
using SonrisaDigital.Services.Autorizacion;
using SonrisaDigital.Services.Catalogos;
using SonrisaDigital.Services.Odontograma;
using SonrisaDigital.Services.Tratamientos;
using SonrisaDigital.Services.Tratamientos.DTOs;
using SonrisaDigital.Tests.Support;

namespace SonrisaDigital.Tests.Integration;

/// <summary>
/// La pieza dental del formulario de tratamientos realizados es la misma que la del
/// odontograma: al guardar, la pieza queda marcada como tratada y su historial la registra.
/// </summary>
public sealed class TratamientoOdontogramaTests(SqlServerFixture fixture)
    : IClassFixture<SqlServerFixture>
{
    [Fact]
    public async Task RegistrarUnTratamientoConPiezaMarcaLaPiezaEnElOdontograma()
    {
        var (paciente, odontologo, catalogo, piezas) = await PrepararAsync();
        await using var provider = await CrearProveedorAsync();
        var servicio = provider.GetRequiredService<ITratamientoService>();

        await servicio.CreateRealizadoAsync(
            Formulario(paciente.Id, odontologo.Id, catalogo.Id, piezas[0].Id));

        await using var comprobacion = fixture.CreateContext();

        var registro = await comprobacion.RegistrosOdontograma
            .SingleAsync(item => item.PacienteId == paciente.Id && item.PiezaDentalId == piezas[0].Id);
        Assert.Equal(EstadoOdontograma.TratamientoRealizado, registro.Estado);
        Assert.Equal(odontologo.Id, registro.OdontologoId);

        var historial = await comprobacion.HistorialesOdontograma
            .SingleAsync(item => item.PacienteId == paciente.Id && item.PiezaDentalId == piezas[0].Id);
        Assert.Null(historial.EstadoAnterior);
        Assert.Equal(EstadoOdontograma.TratamientoRealizado, historial.EstadoNuevo);
        Assert.Equal(odontologo.Id, historial.OdontologoId);
        Assert.Contains(catalogo.Nombre, historial.Observaciones);
    }

    [Fact]
    public async Task EditarLaPiezaDelTratamientoMarcaLaNuevaPieza()
    {
        var (paciente, odontologo, catalogo, piezas) = await PrepararAsync();
        await using var provider = await CrearProveedorAsync();
        var servicio = provider.GetRequiredService<ITratamientoService>();

        var id = await servicio.CreateRealizadoAsync(
            Formulario(paciente.Id, odontologo.Id, catalogo.Id, piezas[0].Id));

        await servicio.UpdateRealizadoAsync(
            Formulario(paciente.Id, odontologo.Id, catalogo.Id, piezas[1].Id, id));

        await using var comprobacion = fixture.CreateContext();

        var nueva = await comprobacion.RegistrosOdontograma
            .SingleAsync(item => item.PacienteId == paciente.Id && item.PiezaDentalId == piezas[1].Id);
        Assert.Equal(EstadoOdontograma.TratamientoRealizado, nueva.Estado);

        // La pieza anterior conserva el estado que le dejó el primer registro.
        var anterior = await comprobacion.RegistrosOdontograma
            .SingleAsync(item => item.PacienteId == paciente.Id && item.PiezaDentalId == piezas[0].Id);
        Assert.Equal(EstadoOdontograma.TratamientoRealizado, anterior.Estado);

        Assert.Equal(
            2,
            await comprobacion.HistorialesOdontograma.CountAsync(item => item.PacienteId == paciente.Id));
    }

    [Fact]
    public async Task ElFormularioMuestraElEstadoActualDeLasPiezas()
    {
        var (paciente, odontologo, _, piezas) = await PrepararAsync();

        await using (var db = fixture.CreateContext())
        {
            db.RegistrosOdontograma.Add(new RegistroOdontograma
            {
                PacienteId = paciente.Id,
                PiezaDentalId = piezas[0].Id,
                OdontologoId = odontologo.Id,
                Estado = EstadoOdontograma.Caries,
                FechaModificacion = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        await using var provider = await CrearProveedorAsync();
        var servicio = provider.GetRequiredService<ITratamientoService>();

        var opciones = await servicio.GetPiezasPacienteAsync(paciente.Id);

        var conRegistro = opciones.Single(pieza => pieza.Id == piezas[0].Id);
        Assert.True(conRegistro.TieneRegistro);
        Assert.Equal(EstadoOdontograma.Caries, conRegistro.Estado);
        Assert.Equal($"{odontologo.Nombres} {odontologo.Apellidos}".Trim(), conRegistro.Odontologo);

        var sinRegistro = opciones.Single(pieza => pieza.Id == piezas[1].Id);
        Assert.False(sinRegistro.TieneRegistro);
        Assert.Equal(EstadoOdontograma.Sano, sinRegistro.Estado);
        Assert.Null(sinRegistro.Odontologo);
    }

    [Fact]
    public async Task UnTratamientoSinPiezaNoTocaElOdontograma()
    {
        var (paciente, odontologo, catalogo, _) = await PrepararAsync();
        await using var provider = await CrearProveedorAsync();
        var servicio = provider.GetRequiredService<ITratamientoService>();

        await servicio.CreateRealizadoAsync(
            Formulario(paciente.Id, odontologo.Id, catalogo.Id, piezaId: null));

        await using var comprobacion = fixture.CreateContext();
        Assert.False(await comprobacion.RegistrosOdontograma
            .AnyAsync(item => item.PacienteId == paciente.Id));
        Assert.False(await comprobacion.HistorialesOdontograma
            .AnyAsync(item => item.PacienteId == paciente.Id));
    }

    private async Task<(Paciente Paciente, Odontologo Odontologo, Tratamiento Catalogo, IReadOnlyList<PiezaDental> Piezas)>
        PrepararAsync()
    {
        await using var db = fixture.CreateContext();
        await TestData.AsegurarUsuarioAsync(db);
        await OdontogramaCatalogSeeder.SeedAsync(db);

        var paciente = await TestData.CrearPacienteAsync(db);
        var odontologo = await TestData.CrearOdontologoAsync(db);
        var catalogo = await TestData.CrearTratamientoCatalogoAsync(db);
        var piezas = await db.PiezasDentales
            .AsNoTracking()
            .OrderBy(pieza => pieza.NumeroFDI)
            .ToListAsync();

        return (paciente, odontologo, catalogo, piezas);
    }

    private static TratamientoRealizadoFormDto Formulario(
        int pacienteId,
        int odontologoId,
        int tratamientoId,
        int? piezaId,
        int id = 0) => new()
    {
        Id = id,
        PacienteId = pacienteId,
        TratamientoId = tratamientoId,
        OdontologoId = odontologoId,
        PiezaDentalId = piezaId,
        Fecha = RelojNegocio.HoyDateOnly(),
        Precio = 100m,
        Estado = EstadoTratamiento.EnProceso
    };

    private async Task<ServiceProvider> CrearProveedorAsync()
    {
        await using var db = fixture.CreateContext();
        var cadenaConexion = db.Database.GetConnectionString()
            ?? throw new InvalidOperationException("La base de pruebas no tiene cadena de conexión.");

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(cadenaConexion));

        services.AddSingleton<ITenantProvider>(new TenantMutable { ClinicaId = fixture.ClinicaId });
        services.AddSingleton<ICurrentUserService>(TestSession.Crear(TestSession.UsuarioId, RolesSonrisaDigital.Dueno));
        services.AddSingleton<IAuthorizationService>(new FakeAuthorizationService());
        services.AddSingleton<IAuditoriaService>(new FakeAuditoriaService());
        services.AddSingleton<ICatalogoCache, CatalogoCache>();
        services.AddScoped<ITratamientoRepository, TratamientoRepository>();
        services.AddScoped<IOdontogramaRepository, OdontogramaRepository>();
        services.AddScoped<ITratamientoService, TratamientoService>();

        return services.BuildServiceProvider();
    }
}
