using UnityEngine;

// One Unity process owns scene import, baking and regressions.
public static class CompanionSuite {
    public static void Run(){
        FryVoiceMaker.Bake();
        PersonalityReview.Run();
        FryVoiceReview.Run();
        DailyLifeReview.Run();
        FryCompanionReview.Run();
        FryFirstPlay.CheckHome();
        Debug.Log("CompanionSuite PASS");
    }
}
