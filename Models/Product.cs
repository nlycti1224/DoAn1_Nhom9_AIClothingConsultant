namespace AIClothingConsultant.Web.Models
{
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public int Price { get; set; }
        public string ThumbColor { get; set; } = "#F3E1FF";
        public string Icon { get; set; } = "👗";
        public string ImageFileName { get; set; } = "";
        public string Description { get; set; } = "";
        public bool IsWishlisted { get; set; } = false;
        public string Size { get; set; } = "";
        public string Color { get; set; } = "";
        public string Gender { get; set; } = "Unisex";
        public string ProductUrl { get; set; } = "";
        public string SkuCode { get; set; } = "";
        public string FitType { get; set; } = "";
        public string Style { get; set; } = "";
        public string Occasion { get; set; } = "";
        public string VariantsSummary { get; set; } = "";

        public string FormattedPrice => $"{Price:N0} ₫";
        public string ImageUrl => string.IsNullOrEmpty(ImageFileName)
            ? ""
            : (ImageFileName.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
               || ImageFileName.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
               || ImageFileName.StartsWith("/")
                ? ImageFileName
                : $"/images/{ImageFileName}");
    }

    public class ProductVariant
    {
        public string Sku { get; set; } = "";
        public string ProductId { get; set; } = "";
        public string Color { get; set; } = "";
        public string Size { get; set; } = "";
        public int Price { get; set; }
        public int Stock { get; set; }
    }

    public class CartItem
    {
        public Product Product { get; set; } = null!;
        public int Quantity { get; set; } = 1;
        public int Subtotal => Product.Price * Quantity;
    }
}
