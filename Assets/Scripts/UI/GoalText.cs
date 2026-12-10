namespace MetroKapisi.UI
{
    /// <summary>Texts of a level goal, shared by the shift plate and the result board.</summary>
    public static class GoalText
    {
        /// <summary>What the goal asks for: "35 yolcu bindir".</summary>
        public static string Describe(Hedef goal)
        {
            string amount = goal.deger.ToString("0");
            switch (goal.tur)
            {
                case HedefTuru.Binen: return amount + " yolcu bindir";
                case HedefTuru.Itilen: return amount + " yolcu iterek sıkıştır";
                case HedefTuru.AzamiGecikme: return "Gecikme en fazla " + amount + " sn";
                case HedefTuru.DurdurulanKosucu: return amount + " koşucu durdur";
                default: return amount + " kusursuz itiş";
            }
        }

        /// <summary>Where the player stands: "21/35", or the worst delay so far ("4,2") for the delay goal.</summary>
        public static string Value(Simulasyon sim, Hedef goal)
        {
            float progress = sim.HedefIlerleme(goal);
            if (goal.tur == HedefTuru.AzamiGecikme) return UiFormat.Decimal(progress);
            return progress.ToString("0") + "/" + goal.deger.ToString("0");
        }
    }
}
