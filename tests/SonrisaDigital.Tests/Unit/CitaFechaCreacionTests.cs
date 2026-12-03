using SonrisaDigital.Data.Entities;
using SonrisaDigital.Data.Tiempo;

namespace SonrisaDigital.Tests.Unit;

/// <summary>
/// La fecha de creación de una cita se guarda en UTC, como el resto de marcas de creación,
/// y la pantalla la convierte a la hora del negocio al mostrarla.
/// </summary>
public sealed class CitaFechaCreacionTests
{
    [Fact]
    public void UnaCitaNuevaGuardaSuFechaDeCreacionEnUtc()
    {
        var antes = DateTime.UtcNow.AddSeconds(-1);

        var cita = new Cita();

        Assert.Equal(DateTimeKind.Utc, cita.FechaCreacion.Kind);
        Assert.InRange(cita.FechaCreacion, antes, DateTime.UtcNow.AddSeconds(1));
    }

    [Fact]
    public void LaFechaDeCreacionSeMuestraEnLaHoraDelNegocio()
    {
        var utc = new DateTime(2036, 3, 10, 14, 30, 0, DateTimeKind.Utc);

        var local = RelojNegocio.DeUtc(utc);

        Assert.Equal(new DateTime(2036, 3, 10, 10, 30, 0), local);
    }
}
