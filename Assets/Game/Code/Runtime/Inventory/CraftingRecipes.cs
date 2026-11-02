namespace RecycleKnight.Prototype
{
    public sealed class CraftingRecipe
    {
        public readonly string id,name,kind;
        public readonly int[] cost;
        public readonly int knowledgeCost;
        public CraftingRecipe(string id,string name,string kind,int p,int a,int b=0,int g=0,int knowledge=10)
        {this.id=id;this.name=name;this.kind=kind;cost=new[]{p,a,b,g};knowledgeCost=knowledge;}
    }
    public static class CraftingRecipes
    {
        public const int KnowledgeCost=10;
        public static readonly string[] MaterialIds={"recycled-plastic","aluminum-foil","battery","gear"};
        public static readonly string[] MaterialNames={"Recycled plastic","Aluminum foil","Battery","Gear"};
        public static readonly string[] Letters={"P","A","B","G"};
        public static readonly CraftingRecipe[] All={
            new CraftingRecipe("plastic-tube","Plastic tube","weapon",1,1,knowledge:0),
            new CraftingRecipe("recycle-broom","Recycle broom","weapon",2,1),
            new CraftingRecipe("mighty-sword","Mighty sword","weapon",2,3,knowledge:20),
            new CraftingRecipe("air-gun","Air gun","weapon",5,5,2,2,knowledge:40),
            new CraftingRecipe("plastic-armor","Plastic armor","armor",2,0),
            new CraftingRecipe("metal-armor","Metal armor","armor",3,2,knowledge:20),
            new CraftingRecipe("energy-armor","Energy armor","armor",0,5,2,1,knowledge:40),
            new CraftingRecipe("autosorting-machine","Autosorting machine","machine",2,2,1,1,knowledge:0)
        };
        public static CraftingRecipe Find(string id)
        // Keep machine knowledge/build access on its own platform, out of the forge UI.
        {foreach(var recipe in All)if(recipe.id==id)return recipe;return null;}
        public static readonly CraftingRecipe[] Forge=System.Array.FindAll(All,r=>r.kind!="machine");
        public static int MaterialIndex(string id)
        {for(int i=0;i<MaterialIds.Length;i++)if(MaterialIds[i]==id)return i;return -1;}
        public static string CostText(CraftingRecipe recipe)
        {
            string result="";for(int i=0;i<4;i++)if(recipe.cost[i]>0)
                result+=(result.Length>0?" + ":"")+recipe.cost[i]+" "+Letters[i];
            return result;
        }
    }
}
