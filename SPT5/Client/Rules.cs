namespace Hawks.DeltaAmmo.Client
{
    internal enum Wound
    {
        None,
        Light,
        Heavy,
        Blast,
    }

    internal sealed class HitWindow
    {
        private readonly double[] times = new double[8];
        private int count,
            sinceLight;

        private bool explosive;

        public Wound Record(double now, bool blast = false)
        {
            if (explosive != blast)
            {
                count = sinceLight = 0;
                explosive = blast;
            }
            if (blast)
            {
                if (count == 4)
                {
                    System.Array.Copy(times, 1, times, 0, 3);
                    count--;
                }
                times[count++] = now;
                if (count < 4 || now - times[0] > 3)
                    return Wound.None;
                count = 0;
                return Wound.Blast;
            }
            if (count == 8)
            {
                System.Array.Copy(times, 1, times, 0, 7);
                count--;
            }
            times[count++] = now;
            sinceLight++;
            if (count == 8 && now - times[0] <= 6)
            {
                count = sinceLight = 0;
                return Wound.Heavy;
            }
            if (sinceLight >= 4 && now - times[count - 4] <= 3)
            {
                sinceLight = 0;
                return Wound.Light;
            }
            return Wound.None;
        }
    }

    internal static class Rules
    {
        public const string Ct = "df0000000000037200000002";
        public const float CtMultiplier = 1.75f;
        public const string Ttv = "df0000000000037280500003";
        public const string Dvc = "df0000000000037130500002";
        public const string Bcp = "df0000000000037280400002";
        public const string VSub = "df0000000000037280300002";
        public const string Apc = "df0000000000037100400002";
        public const float SpeedCap = .45f,
            SlowSeconds = 1.5f;

        public static float Hearing(string id, bool head, bool chest) =>
            id is Bcp or Special.Sub5 && (head || chest) ? 10f
            : id is VSub or Special.Sub4 && head ? 7f
            : 0f;
    }
}
