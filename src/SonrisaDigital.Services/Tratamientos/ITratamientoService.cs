using SonrisaDigital.Data.Common;
using SonrisaDigital.Data.Entities;
using SonrisaDigital.Services.Tratamientos.DTOs;

namespace SonrisaDigital.Services.Tratamientos;

public interface ITratamientoService
{
    // Catálogo
    Task<PagedResult<TratamientoListItemDto>> SearchCatalogoAsync(
        string? searchTerm,
        EstadoRegistro? estado,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);

    Task<TratamientoFormDto?> GetCatalogoFormAsync(int id, CancellationToken cancellationToken = default);

    Task<int> CreateCatalogoAsync(TratamientoFormDto model, CancellationToken cancellationToken = default);

    Task UpdateCatalogoAsync(TratamientoFormDto model, CancellationToken cancellationToken = default);

    // Realizados
    Task<PagedResult<TratamientoRealizadoListItemDto>> SearchRealizadosAsync(
        DateOnly? desde,
        DateOnly? hasta,
        EstadoTratamiento? estado,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);

    Task<TratamientoRealizadoDetalleDto?> GetRealizadoAsync(int id, CancellationToken cancellationToken = default);

    Task<TratamientoRealizadoFormDto?> GetRealizadoFormAsync(int id, CancellationToken cancellationToken = default);

    Task<int> CreateRealizadoAsync(TratamientoRealizadoFormDto model, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra como tratamientos realizados los tratamientos del catálogo incluidos en el plan
    /// de una consulta clínica. Los que ya estaban asociados a esa consulta se omiten para no
    /// duplicarlos. Devuelve cuántos se registraron. Requiere el permiso Tratamientos.Crear.
    /// </summary>
    Task<int> RegistrarRealizadosDeConsultaAsync(
        int consultaId,
        int pacienteId,
        int odontologoId,
        DateOnly fecha,
        IReadOnlyCollection<int> tratamientoIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Igual que la sobrecarga anterior, pero permite indicar el monto acordado para cada
    /// tratamiento del plan (la pantalla de la consulta deja ajustar el precio). Un precio
    /// vacío o no mayor que cero usa el precio base del catálogo.
    /// </summary>
    Task<int> RegistrarRealizadosDeConsultaAsync(
        int consultaId,
        int pacienteId,
        int odontologoId,
        DateOnly fecha,
        IReadOnlyCollection<TratamientoPlanItemDto> tratamientos,
        CancellationToken cancellationToken = default);

    Task UpdateRealizadoAsync(TratamientoRealizadoFormDto model, CancellationToken cancellationToken = default);

    Task CancelarRealizadoAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Marca un tratamiento en proceso como completado clínicamente. Los pagos no lo hacen.</summary>
    Task MarcarCompletadoAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Consultas del paciente, para elegir la consulta del tratamiento (opcional).</summary>
    Task<IReadOnlyList<ConsultaOptionDto>> GetConsultasPacienteAsync(int pacienteId, CancellationToken cancellationToken = default);

    /// <summary>Vuelve a en proceso un tratamiento completado.</summary>
    Task ReabrirRealizadoAsync(int id, CancellationToken cancellationToken = default);

    // Opciones de los formularios
    Task<IReadOnlyList<TratamientoOptionDto>> GetTratamientosAsync(bool soloActivos, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PacienteOptionDto>> GetPacientesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OdontologoOptionDto>> GetOdontologosAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PiezaDentalOptionDto>> GetPiezasAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Las piezas dentales con el estado que tienen en el odontograma del paciente.
    /// Se usa en el formulario de tratamientos realizados para elegir la pieza con su
    /// situación clínica actual. Requiere el permiso Tratamientos.Ver.
    /// </summary>
    Task<IReadOnlyList<PiezaPacienteOptionDto>> GetPiezasPacienteAsync(
        int pacienteId,
        CancellationToken cancellationToken = default);
}
