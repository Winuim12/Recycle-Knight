using System;

namespace RecycleKnight.Prototype
{
    [Serializable]
    public sealed class QuestOneProgress
    {
        public int version;
        public bool arrived,companionParked,briefed,tutorialDone;
        public int map1Runs;
        public int recyclingQuestStep,recyclingSortedBaseline;
        public int specialistQuestStep;
        public int treeQuestStep;
        public int craftingQuestStep;
        public int autosorterQuestStep;
        public bool bossBriefed;
        public bool treeUnlocked,craftingUnlocked,autosorterUnlocked,map2Unlocked,bossUnlocked;
        public bool Enabled=>version==1;
    }
}
