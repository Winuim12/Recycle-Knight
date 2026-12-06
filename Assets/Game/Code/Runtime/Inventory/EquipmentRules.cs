namespace RecycleKnight.Prototype
{
    public static class EquipmentRules
    {
        public static int Damage(string id)=>id=="plastic-tube"?2:id=="recycle-broom"?5:id=="mighty-sword"||id=="air-gun"?10:0;
        public static int Armor(string id)=>id=="plastic-armor"?1:id=="metal-armor"?2:id=="energy-armor"?3:0;
    }
    [System.Serializable]
    public sealed class ArmorWear
    {
        public string key;
        public int spent;
    }
}
