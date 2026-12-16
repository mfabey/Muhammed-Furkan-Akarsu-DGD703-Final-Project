namespace MetroKapisi.UI
{
    /// <summary>Texts of a level goal, shared by the shift plate and the result board.</summary>
    public static class GoalText
    {
        /// <summary>What the goal asks for: "Board 35 passengers".</summary>
        public static string Describe(Hedef goal)
        {
            string amount = goal.deger.ToString("0");
            switch (goal.tur)
            {
                case HedefTuru.Binen: return Loc.F("goal.board", amount);
                case HedefTuru.Itilen: return Loc.F("goal.squeeze", amount);
                case HedefTuru.AzamiGecikme: return Loc.F("goal.delay", amount);
                case HedefTuru.DurdurulanKosucu: return Loc.F("goal.runners", amount);
                default: return Loc.F("goal.perfect", amount);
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
