using System.ComponentModel.DataAnnotations;

namespace HealthyFoodOrdering.ViewModels
{
    public class CheckoutVM
    {
        [Required(ErrorMessage = "Vui lòng nhập họ và tên người nhận")]
        [StringLength(50,
            MinimumLength = 2,
            ErrorMessage = "Họ và tên phải từ 2 đến 50 ký tự")]
        [RegularExpression(
            @"^[\p{L}\s]+$",
            ErrorMessage = "Họ và tên không được chứa số hoặc ký tự đặc biệt")]
        public string ReceiverName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [RegularExpression(
            @"^(0[3|5|7|8|9])+([0-9]{8})$",
            ErrorMessage = "Số điện thoại không hợp lệ"
        )]
        public string Phone { get; set; } = "";

        public string Address { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ cụ thể")]
        [MinLength(5, ErrorMessage = "Địa chỉ cụ thể phải có ít nhất 5 ký tự")]
        public string Street { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập thôn/phường/xã")]
        public string Ward { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập quận/huyện")]
        public string District { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập tỉnh/thành phố")]
        public string Province { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng chọn loại địa chỉ")]
        public string AddressType { get; set; } = "Nhà riêng";

        [Required(ErrorMessage = "Vui lòng chọn hình thức thanh toán")]
        public string PaymentMethod { get; set; } = "COD";
    }
}
