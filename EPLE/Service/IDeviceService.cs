using System;
using System.Threading;
using System.Threading.Tasks;

namespace EPLE.Service
{
    public interface IDeviceService : IDisposable
    {
        Task StartAsync(CancellationToken ct = default);
        Task StopAsync(CancellationToken ct = default);
        bool IsRunning { get; }
    }
}
