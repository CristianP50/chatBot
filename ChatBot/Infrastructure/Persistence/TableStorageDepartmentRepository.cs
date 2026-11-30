using Azure;
using Azure.Data.Tables;
using ChatBot.Application;
using ChatBot.Domain;

namespace ChatBot.Infrastructure.Persistence;

public class TableStorageDepartmentRepository : IDepartmentRepository
{
    private const string DepartmentsTableName = "Departments";
    private const string OptionsTableName = "DepartmentOptions";

    private readonly TableClient _departments;
    private readonly TableClient _options;

    public TableStorageDepartmentRepository(TableServiceClient tableServiceClient)
    {
        _departments = tableServiceClient.GetTableClient(DepartmentsTableName);
        _options = tableServiceClient.GetTableClient(OptionsTableName);
    }

    public async Task<IReadOnlyList<DepartmentEntity>> GetActiveDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        await _departments.CreateIfNotExistsAsync(cancellationToken).ConfigureAwait(false);

        var filter = TableClient.CreateQueryFilter(
            $"PartitionKey eq {DepartmentEntity.FixedPartitionKey} and Activo eq {true}");

        var results = new List<DepartmentEntity>();
        await foreach (var department in _departments.QueryAsync<DepartmentEntity>(filter, cancellationToken: cancellationToken))
        {
            results.Add(department);
        }

        return results.OrderBy(d => d.Orden).ToList();
    }

    public async Task<DepartmentEntity?> GetDepartmentAsync(string departmentId, CancellationToken cancellationToken = default)
    {
        await _departments.CreateIfNotExistsAsync(cancellationToken).ConfigureAwait(false);

        var result = await _departments.GetEntityIfExistsAsync<DepartmentEntity>(
            DepartmentEntity.FixedPartitionKey, departmentId, cancellationToken: cancellationToken).ConfigureAwait(false);

        return result.HasValue ? result.Value : null;
    }

    public async Task<IReadOnlyList<DepartmentOptionEntity>> GetActiveOptionsAsync(string departmentId, CancellationToken cancellationToken = default)
    {
        await _options.CreateIfNotExistsAsync(cancellationToken).ConfigureAwait(false);

        var filter = TableClient.CreateQueryFilter(
            $"PartitionKey eq {departmentId} and Activo eq {true}");

        var results = new List<DepartmentOptionEntity>();
        await foreach (var option in _options.QueryAsync<DepartmentOptionEntity>(filter, cancellationToken: cancellationToken))
        {
            results.Add(option);
        }

        return results.OrderBy(o => o.Orden).ToList();
    }

    public async Task<DepartmentOptionEntity?> GetOptionAsync(string departmentId, string optionId, CancellationToken cancellationToken = default)
    {
        await _options.CreateIfNotExistsAsync(cancellationToken).ConfigureAwait(false);

        var result = await _options.GetEntityIfExistsAsync<DepartmentOptionEntity>(
            departmentId, optionId, cancellationToken: cancellationToken).ConfigureAwait(false);

        return result.HasValue ? result.Value : null;
    }
}
