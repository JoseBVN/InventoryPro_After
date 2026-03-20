using System;

namespace InventoryPro_After
{
    public class InventoryItem
    {
        public int      Id          { get; set; }
        public string   Name        { get; set; }
        public string   Category    { get; set; }
        public int      Qty         { get; set; }
        public decimal  Price       { get; set; }
        public string   Supplier    { get; set; }
        public DateTime LastUpdated { get; set; }
        public string   Status      { get; set; }
        public string   Notes       { get; set; }
        public string   Warehouse   { get; set; }

        public InventoryItem(int id, string name, string category, int qty,
            decimal price, string supplier, DateTime lastUpdated, string status,
            string notes = "", string warehouse = "Warehouse B")
        {
            Id = id; Name = name; Category = category; Qty = qty;
            Price = price; Supplier = supplier; LastUpdated = lastUpdated;
            Status = status; Notes = notes; Warehouse = warehouse;
        }
    }
}
