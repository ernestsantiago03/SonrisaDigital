using Microsoft.EntityFrameworkCore;
using SonrisaDigital.Data.Common;
using SonrisaDigital.Data.Entities;
using SonrisaDigital.Data.Repositories;
using SonrisaDigital.Services.HistoriasClinicas;
using SonrisaDigital.Services.HistoriasClinicas.DTOs;
using SonrisaDigital.Tests.Support;

namespace SonrisaDigital.Tests.Integration;

/// <summary>
/// Dos operaciones pueden intentar crear la historia clínica de un mismo paciente a la vez. La
/// segunda debe usar la historia que ya creó la primera, en lugar de fallar.
/// </summary>
public sealed class HistoriaClinicaCarreraTests(SqlServerFixture fixture) : IClassFixture<SqlServerFixture>
{
    [Fact]
    public async Task SiOtraOperacionCreoLaHistoriaAntesDelGuardadoLaConsultaUsaLaExistente()
    {
        await using var db = fixture.CreateContext();
        var paciente = await TestData.CrearPacienteAsync(db);
        var odontologo = await TestData.CrearOdontologoAsync(db);

        await using (var otra = fixture.CreateContext())
        {
            otra.HistoriasClinicas.Add(new HistoriaClinica
            {
                PacienteId = paciente.Id,
                FechaCreacion = DateTime.UtcNow
            });
            await otra.SaveChangesAsync();
        }

        var servicio = new HistoriaClinicaService(
            new RepositorioConLecturaObsoleta(new HistoriaClinicaRepository(db)),
            new FakeAuditoriaService(),
            TestSession.Crear(),
            new FakeAuthorizationService());

        var consultaId = await servicio.CreateConsultaAsync(new ConsultaClinicaFormDto
        {
            PacienteId = paciente.Id,
            OdontologoId = odontologo.Id,
            Motivo = "Dolor en molar",
            Diagnostico = "Caries"
        });

        await using var verificacion = fixture.CreateContext();
        var historias = await verificacion.HistoriasClinicas.CountAsync(item => item.PacienteId == paciente.Id);
        var historiaExistente = await verificacion.HistoriasClinicas.SingleAsync(item => item.PacienteId == paciente.Id);
        var consulta = await verificacion.ConsultasClinicas.SingleAsync(item => item.Id == consultaId);

        Assert.Equal(1, historias);
        Assert.Equal(historiaExistente.Id, consulta.HistoriaClinicaId);
    }

    /// <summary>
    /// Simula una lectura desactualizada: la primera búsqueda de la historia no la encuentra
    /// aunque ya exista. Las demás operaciones se delegan al repositorio real.
    /// </summary>
    private sealed class RepositorioConLecturaObsoleta(IHistoriaClinicaRepository interno) : IHistoriaClinicaRepository
    {
        private bool primeraLectura = true;

        public Task<PagedResult<Paciente>> SearchPatientsPagedAsync(
            string? searchTerm, int page, int pageSize, CancellationToken cancellationToken = default) =>
            interno.SearchPatientsPagedAsync(searchTerm, page, pageSize, cancellationToken);

        public Task<Paciente?> GetPatientAsync(int pacienteId, CancellationToken cancellationToken = default) =>
            interno.GetPatientAsync(pacienteId, cancellationToken);

        public Task<HistoriaClinica?> GetByPatientAsync(int pacienteId, CancellationToken cancellationToken = default)
        {
            if (primeraLectura)
            {
                primeraLectura = false;
                return Task.FromResult<HistoriaClinica?>(null);
            }

            return interno.GetByPatientAsync(pacienteId, cancellationToken);
        }

        public Task<IReadOnlyList<ConsultaClinica>> GetConsultasAsync(int pacienteId, CancellationToken cancellationToken = default) =>
            interno.GetConsultasAsync(pacienteId, cancellationToken);

        public Task<ConsultaClinica?> GetConsultaAsync(int consultaId, CancellationToken cancellationToken = default) =>
            interno.GetConsultaAsync(consultaId, cancellationToken);

        public Task<ConsultaClinica?> GetConsultaPorCitaAsync(int citaId, CancellationToken cancellationToken = default) =>
            interno.GetConsultaPorCitaAsync(citaId, cancellationToken);

        public Task<int?> GetOdontologoIdByUserAsync(string userId, CancellationToken cancellationToken = default) =>
            interno.GetOdontologoIdByUserAsync(userId, cancellationToken);

        public Task<IReadOnlyList<Odontologo>> GetOdontologosAsync(CancellationToken cancellationToken = default) =>
            interno.GetOdontologosAsync(cancellationToken);

        public Task<Odontologo?> GetOdontologoAsync(int odontologoId, CancellationToken cancellationToken = default) =>
            interno.GetOdontologoAsync(odontologoId, cancellationToken);

        public Task AddAsync(HistoriaClinica historia, CancellationToken cancellationToken = default) =>
            interno.AddAsync(historia, cancellationToken);

        public Task AddConsultaAsync(ConsultaClinica consulta, CancellationToken cancellationToken = default) =>
            interno.AddConsultaAsync(consulta, cancellationToken);

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            interno.SaveChangesAsync(cancellationToken);

        public void DescartarPendiente(HistoriaClinica historia) =>
            interno.DescartarPendiente(historia);
    }
}
