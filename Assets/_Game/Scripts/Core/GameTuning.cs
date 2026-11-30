namespace ElGato
{
    // Every gameplay number in one place. Values that depend on difficulty use GameSave.Pick(easy, normal, hard).
    // Content (jobs, lessons, prices, dialogue) lives in the data classes: JobBoard, GameData, TerminalQuiz.
    public static class GameTuning
    {
        // ---- Chapter 1: job hunt ----
        public const int RejectionsBeforeOffer = 6;

        // ---- Chapter 3: freelance economy ----
        // Each wrong click on a job lowers its pay, but never below this share. Chosen so that even
        // the worst case (every job with many mistakes) still pays for all PC parts: no softlock.
        public const float FreelaMistakePenalty = 0.1f, FreelaMinPay = 0.7f;
        public const int LightBill = 60;
        public const float RepPerFlawlessJob = 0.5f, RepLossSloppyJob = 0.25f; // stars
        public const float RepPayBonusPerStar = 0.05f;                       // +5% pay per star (max +25%)
        public const float UrgentPayMultiplier = 1.5f;                         // today's urgent contract

        // ---- Chapter 2: office minigames ----
        public static float MinigameTimeScale => GameSave.Pick(1.3f, 1f, 0.85f, 0.72f);

        // ---- Chapter 4: livestream ----
        public const float BipEvilThreshold = 4f;   // anger at which BIP turns
        // Secret route (chapter 4): at least this many "ask again" answers and no yelling.
        public const int BipSecretRepeats = 5;
        public const float AngerPerYell = 2f, AngerPerRepeat = 0.5f, AngerPerExplain = -1f;

        // ---- Chapter 5: rooftop escape ----
        // Five regions of the escape (residential roofs, shopping district, abandoned buildings, skyscrapers, the tower).
        public static readonly float[] RunPhaseLength = { 220f, 230f, 240f, 250f, 220f };
        public static readonly float[] RunPhaseSpeed = { 7f, 7.75f, 8.5f, 9.5f, 10.25f }; // slower than before: fast scrolling made players dizzy
        public static int RunHearts => GameSave.Pick(5, 3, 2, 2);
        public static float RunSpeedScale => GameSave.Pick(0.85f, 1f, 1.12f, 1.22f);
        public static float RunGapScale => GameSave.Pick(1.25f, 1f, 0.9f, 0.82f);
        public const float RunGravity = -46f, RunJumpSpeed = 17f, RunSlideTime = 0.7f;
        public const float RunInvulnAfterHit = 1.4f;

        // ---- Chapter 6: tower and boss ----
        public static int BossHearts => GameSave.Pick(5, 3, 2, 2);
        public static float BossWarnScale => GameSave.Pick(1.35f, 1f, 0.8f, 0.68f);
        public static float GuardVision => GameSave.Pick(2.4f, 3.0f, 3.4f, 3.7f);
        public static float GuardSpeedScale => GameSave.Pick(0.85f, 1f, 1.15f, 1.27f);
        public const float BossJumpSpeed = 13f, BossGravity = -38f;

        // ---- Sênior: hacking terminals have a timer (seconds); 0 = no timer ----
        public static float TerminalTime => GameSave.IsSenior ? 25f : 0f;
    }
}
