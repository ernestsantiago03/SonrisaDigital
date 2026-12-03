using SonrisaDigital.Data.Repositories;
using SonrisaDigital.Services.Autenticacion;
using SonrisaDigital.Services.Dashboard;
using SonrisaDigital.Tests.Support;

namespace SonrisaDigital.Tests.Integration;

/// <summary>
/// La tarjeta "Pagos pendientes" del Inicio muestra totales de cobro, así que exige Pagos.Ver.
/// Sin ese permiso, el resumen se niega.
/// </summary>
public sealed class DashboardResumenPagosTests(SqlServerFixture fixture)
    : IClassFixture<SqlServerFixture>
{
    [Fact]
    public async Task ElResumenDePagosRequiereElPermisoDePagos()
    {
        await using var db = fixture.CreateContext();
        var servicio = new DashboardService(
            pacienteRepository: null!,
            odontologoRepository: null!,
            pagoRepository: new PagoRepository(db),
            reporteRepository: new ReporteRepository(db),
            currentUserService: TestSession.Crear(),
            authorizationService: new FakeAuthorizationService(permitir: false));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => servicio.GetResumenPagosAsync());
    }

    [Fact]
    public async Task ConPermisoDePagosSeEntregaElResumen()
    {
        await using var db = fixture.CreateContext();
        var servicio = new DashboardService(
            pacienteRepository: null!,
            odontologoRepository: null!,
            pagoRepository: new PagoRepository(db),
            reporteRepository: new ReporteRepository(db),
            currentUserService: TestSession.Crear(),
            authorizationService: new FakeAuthorizationService());

        var resumen = await servicio.GetResumenPagosAsync();

        Assert.NotNull(resumen);
    }
}
