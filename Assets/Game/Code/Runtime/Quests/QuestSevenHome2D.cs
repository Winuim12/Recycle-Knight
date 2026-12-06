using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Navigation-only quest: the campaign's real Map2 victory flag owns completion.
    public sealed class QuestSevenHome2D : MonoBehaviour
    {
        private QuestOneHome2D home;private PrototypeRunState state;
        public bool Eligible=>state!=null&&state.AutosorterQuestAvailable&&state.Guidance.autosorterQuestStep>=6;
        public bool Pending=>Eligible&&!state.Map2Completed;
        public string CurrentObjective=>Pending?"Quest 7: Take the bus to Map 2 and clear it successfully.":
            "Quest 7 complete: Map 2 cleared!";
        public Vector3 NavigationTarget=>home!=null&&home.Bus!=null?home.Bus.transform.position:transform.position;
        public void Initialize(QuestOneHome2D owner){home=owner;state=PrototypeRunState.GetOrCreate();}
    }
}
