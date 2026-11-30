using ChatBot.Domain;

namespace ChatBot.Application;

/// <summary>
/// Lectura del catálogo de departamentos y opciones (el "guion" del menú). Ninguna
/// implementación debe requerir cambios de código para agregar un departamento u opción nueva.
/// </summary>
public interface IDepartmentRepository
{
    Task<IReadOnlyList<DepartmentEntity>> GetActiveDepartmentsAsync(CancellationToken cancellationToken = default);

    Task<DepartmentEntity?> GetDepartmentAsync(string departmentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DepartmentOptionEntity>> GetActiveOptionsAsync(string departmentId, CancellationToken cancellationToken = default);

    Task<DepartmentOptionEntity?> GetOptionAsync(string departmentId, string optionId, CancellationToken cancellationToken = default);
}
