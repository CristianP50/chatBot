using Azure.Data.Tables;
using ChatBot.Seed;

var connectionString = args.Length > 0
    ? args[0]
    : Environment.GetEnvironmentVariable("AzureWebJobsStorage");

if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine(
        "Falta la connection string del storage account. Pásala como primer argumento, por ej.:\n" +
        "  dotnet run --project ChatBot.Seed -- \"UseDevelopmentStorage=true\"\n" +
        "o define la variable de entorno AzureWebJobsStorage.");
    return 1;
}

var tableServiceClient = new TableServiceClient(connectionString);

var departmentsTable = tableServiceClient.GetTableClient("Departments");
var optionsTable = tableServiceClient.GetTableClient("DepartmentOptions");

await departmentsTable.CreateIfNotExistsAsync();
await optionsTable.CreateIfNotExistsAsync();

foreach (var department in SeedData.Departments)
{
    await departmentsTable.UpsertEntityAsync(department);
    Console.WriteLine($"Departamento '{department.RowKey}' listo.");
}

foreach (var option in SeedData.Options)
{
    await optionsTable.UpsertEntityAsync(option);
    Console.WriteLine($"Opción '{option.PartitionKey}/{option.RowKey}' lista.");
}

Console.WriteLine("Seed completado.");
return 0;
