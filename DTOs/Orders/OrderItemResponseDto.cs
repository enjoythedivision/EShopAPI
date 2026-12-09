namespace EshopAPI.DTOs
{
    public class OrderItemResponseDto
    {
        public string ProductTitle { get; set; } = string.Empty;
        public string ProductArtist { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }
}
