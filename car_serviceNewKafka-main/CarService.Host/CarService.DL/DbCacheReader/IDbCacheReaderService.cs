public interface IDbCacheReaderService
{
    Task ReadAndPublishAsync(CancellationToken cancellationToken);
}