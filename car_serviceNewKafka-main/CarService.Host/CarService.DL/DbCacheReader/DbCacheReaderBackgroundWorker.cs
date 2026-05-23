using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CarService.DL.DbCacheReader
{
    public class DbCacheReaderBackgroundWorker : BackgroundService
    {
        private readonly IDbCacheReaderService _service;
        private readonly int _intervalSeconds;

        public DbCacheReaderBackgroundWorker(IDbCacheReaderService service, IConfiguration config)
        {
            _service = service;
            _intervalSeconds = config.GetValue<int>("DbCacheReader:IntervalSeconds", 10);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Read full collection on startup
            await _service.ReadAndPublishAsync(stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(_intervalSeconds), stoppingToken);
                await _service.ReadAndPublishAsync(stoppingToken);
            }
        }
    }
}
