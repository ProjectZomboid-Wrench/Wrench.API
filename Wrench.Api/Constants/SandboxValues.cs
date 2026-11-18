namespace Wrench.Constants;

public static partial class SandboxValues
{
    /// <summary>Values for <c>SandboxVars.WaterShutModifier</c>; the default is 14.</summary>
    public static class WaterShutModifier
    {
        /// <summary>Instant; Game will start with water already off</summary>
        public const int Instant = -1;

        public const int OneDay = 1;
        public const int TwoDays = 2;
        public const int FourDays = 4;
        public const int EightDays = 8;
        public const int FourteenDays = 14;
        public const int TwentyEightDays = 28;
    }

    /// <summary>Values for <c>SandboxVars.ElecShutModifier</c>; the default is 14.</summary>
    public static class ElecShutModifier
    {
        /// <summary>Instant; Game will start with electricity already off</summary>
        public const int Instant = -1;

        public const int OneDay = 1;
        public const int TwoDays = 2;
        public const int FourDays = 4;
        public const int EightDays = 8;
        public const int FourteenDays = 14;
        public const int TwentyEightDays = 28;
    }
}