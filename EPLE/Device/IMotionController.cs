namespace EPLE.Device
{
    public interface IMotionController
    {
        int AxisCount { get; }

        // Servo control
        void Enable(int axisIndex, bool enable);
        void Home(int axisIndex);
        void Stop(int axisIndex);
        void EStop(int axisIndex);
        void EStopAll();

        // Motion commands
        void MoveAbs(int axisIndex, double position);
        void MoveAbs(int axisIndex, double position, double velocity, double accelTime, double sCurveTime);
        void MoveRel(int axisIndex, double distance);
        void MoveRel(int axisIndex, double distance, double velocity, double accelTime, double sCurveTime);
        void MoveJog(int axisIndex, double velocity);
        void JogStop(int axisIndex);

        // 2D map compensation
        void Apply2dMapCompensation(int axisIndex, double[] xMap, double[] yMap, double[] compensation);

        // Status queries
        bool IsHomeDone(int axisIndex);
        bool IsInPosition(int axisIndex);
        bool IsBusy(int axisIndex);
        bool IsEnabled(int axisIndex);
        double GetFeedbackPosition(int axisIndex);
        double GetActualVelocity(int axisIndex);
        AxisStatus GetAxisStatus(int axisIndex);
    }
}
