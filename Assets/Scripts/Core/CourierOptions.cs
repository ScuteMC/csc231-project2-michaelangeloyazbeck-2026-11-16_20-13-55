namespace VesperTwilightCourier
{
    public static class CourierOptions
    {
        const string CalmKey = "Vesper.Calm", FireKey = "Vesper.HoldFire", EchoKey = "Vesper.Echo";
        public static bool Calm { get; private set; } = CourierSave.GetInt(CalmKey) == 1;
        public static bool HoldFire { get; private set; } = CourierSave.GetInt(FireKey) == 1;
        public static bool Echo { get; private set; } = CourierSave.GetInt(EchoKey) == 1;

        static bool Flip(string key, bool enabled)
        {
            CourierSave.SetInt(key, enabled ? 0 : 1);
            CourierSave.Save();
            return !enabled;
        }

        public static void ToggleCalm() => Calm = Flip(CalmKey, Calm);
        public static void ToggleFire() => HoldFire = Flip(FireKey, HoldFire);
        public static void ToggleEcho() => Echo = Flip(EchoKey, Echo);
    }
}
