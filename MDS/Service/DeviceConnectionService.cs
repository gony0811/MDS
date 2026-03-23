using System;
using System.Threading.Tasks;

namespace MDS.Service
{
    public class DeviceConnectionService : IDisposable
    {
        private readonly MotionService _motionService = new();

        public MotionService MotionService => _motionService;

        public bool IsConnected => _motionService.IsRunning;

        /// <summary>
        /// DB에서 장치 데이터를 로드합니다. 연결 없이 호출 가능.
        /// </summary>
        public async Task LoadAsync()
        {
            await _motionService.LoadFromDatabaseAsync();
        }

        /// <summary>
        /// 로드된 장치를 연결하고 상태 모니터링을 시작합니다.
        /// </summary>
        public async Task ConnectAsync()
        {
            if (_motionService.IsRunning) return;

            if (_motionService.DeviceInfos.Count == 0)
                await _motionService.LoadFromDatabaseAsync();

            _motionService.ConnectAll();
            await _motionService.StartAsync();
        }

        /// <summary>
        /// 컨트롤러 연결을 해제하고 모니터링을 중지합니다. 로드 데이터는 유지됩니다.
        /// </summary>
        public async Task DisconnectAsync()
        {
            await _motionService.StopAsync();
            _motionService.DisconnectAll();
        }

        public void Dispose()
        {
            _motionService.Dispose();
        }
    }
}
