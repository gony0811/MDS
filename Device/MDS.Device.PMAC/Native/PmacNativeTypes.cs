namespace MDS.Device.PMAC.Native
{
    internal enum DtkModeType
    {
        DM_GPASCII = 0,
        DM_GETSENDS_0 = 1,
        DM_GETSENDS_1 = 2,
        DM_GETSENDS_2 = 3,
        DM_GETSENDS_3 = 4,
        DM_GETSENDS_4 = 5
    }

    internal enum DtkStatus : uint
    {
        DS_Ok = 0,
        DS_Exception = 1,
        DS_TimeOut = 2,
        DS_Connected = 3,
        DS_NotConnected = 4,
        DS_Failed = 5,
        DS_InvalidDevice = 11,
        DS_LengthExceeds = 21,
        DS_RunningDownload = 22,
        DS_RunningRead = 23
    }

    internal enum DtkResetType
    {
        DR_Reset = 0,
        DR_FullReset = 1
    }

    public enum HomeExecutionMode
    {
        PLC,
        PC
    }
}
