using System;

namespace Unit404.Integrante4.Core
{
    // "Mensaje de Ada" card over a checkpoint (ODD S61): shows on the first entry only, T hides it.
    public sealed class AdaCard
    {
        public const float PulseMin = 0.94f;
        public const float PulseMax = 1.06f;
        const float PulseHz = 1.2f;
        const string Prefix = "Ada: ";

        // The card only announces Ada; the message itself is revealed with T in the Ada panel (ODD S67, S68).
        public const string Announcement = "Ada te quiere decir algo";
        public const string KeyHint = "Presiona T";

        bool shown;

        public bool Visible { get; private set; }

        // True when this entry should show the card (first time at this checkpoint).
        public bool Enter()
        {
            if (shown) return false;
            shown = true;
            Visible = true;
            return true;
        }

        public void Dismiss() => Visible = false;

        // Scale factor of the pulsing card at time t (seconds).
        public static float Pulse(float t)
        {
            float wave = (float)Math.Sin(t * PulseHz * 2.0 * Math.PI);
            return (PulseMin + PulseMax) * 0.5f + wave * (PulseMax - PulseMin) * 0.5f;
        }

        // The card's title already names Ada, so the body drops the "Ada: " prefix.
        public static string Body(string line)
        {
            if (string.IsNullOrEmpty(line)) return "";
            return line.StartsWith(Prefix, StringComparison.Ordinal) ? line.Substring(Prefix.Length) : line;
        }
    }
}
