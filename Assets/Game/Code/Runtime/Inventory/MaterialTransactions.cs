namespace RecycleKnight.Prototype
{
    // Shared ingredient preflight; callers retain ownership of save/output commit order.
    public static class MaterialTransactions
    {
        public static bool HasIngredients(InventoryStorage inventory,CraftingRecipe recipe)
        {
            if(inventory==null||recipe==null)return false;
            for(int i=0;i<CraftingRecipes.MaterialIds.Length;i++)
                if(inventory.Quantity(CraftingRecipes.MaterialIds[i],"material")<recipe.cost[i])return false;
            return true;
        }
        public static void ConsumeIngredients(InventoryStorage inventory,CraftingRecipe recipe)
        {
            for(int i=0;i<CraftingRecipes.MaterialIds.Length;i++)
                inventory.Consume(CraftingRecipes.MaterialIds[i],"material",recipe.cost[i]);
        }
    }
}
