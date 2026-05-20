using System;

namespace LostMemories.Combat
{
    // Serializable stackable item data used by the shop, inventory, and item actions.
    [Serializable]
    public sealed class ItemStack
    {
        public string Name;
        public string Description;
        public ItemKind Kind;
        public int Value;
        public int Price;
        public int Quantity;
        public int MaxQuantity;

        public ItemStack(string name, string description, ItemKind kind, int value, int price, int quantity, int maxQuantity)
        {
            Name = name;
            Description = description;
            Kind = kind;
            Value = value;
            Price = price;
            Quantity = quantity;
            MaxQuantity = maxQuantity;
        }

        public ItemStack Clone()
        {
            return new ItemStack(Name, Description, Kind, Value, Price, Quantity, MaxQuantity);
        }
    }
}
