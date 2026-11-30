using Azure;
using Azure.Data.Tables;
using ChatBot.Application;
using ChatBot.Domain;

namespace ChatBot.Infrastructure.Persistence;

public class TableStorageProcessedMessageRepository : IProcessedMessageRepository
{
    private const string TableName = "ProcessedMessages";

    private readonly TableClient _table;

    public TableStorageProcessedMessageRepository(TableServiceClient tableServiceClient)
    {
        _table = tableServiceClient.GetTableClient(TableName);
    }

    public async Task<bool> TryMarkAsProcessedAsync(string phoneNumber, string messageId, CancellationToken cancellationToken = default)
    {
        await _table.CreateIfNotExistsAsync(cancellationToken).ConfigureAwait(false);

        var entity = new ProcessedMessageEntity
        {
            PartitionKey = phoneNumber,
            RowKey = messageId,
            ProcesadoEnUtc = DateTimeOffset.UtcNow
        };

        try
        {
            await _table.AddEntityAsync(entity, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (RequestFailedException ex) when (ex.Status == 409)
        {
            return false;
        }
    }
}
