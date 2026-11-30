using ChatBot.Domain;

namespace ChatBot.Application;

/// <summary>
/// Traduce el catálogo de departamentos/opciones (Table Storage) al modelo genérico de
/// lista interactiva. Agregar un departamento u opción nuevo no requiere tocar esta clase.
/// </summary>
public interface IMenuPresenter
{
    InteractiveListMessage BuildMainMenu(IReadOnlyList<DepartmentEntity> departments);

    InteractiveListMessage BuildSubmenu(DepartmentEntity department, IReadOnlyList<DepartmentOptionEntity> options);
}
