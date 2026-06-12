namespace HealthyFoodOrdering.Models
{
    public static class OrderStatus
    {
        public const string WaitingPayment = "WaitingPayment";
        public const string WaitingConfirm = "WaitingConfirm";
        public const string Pending = "Pending";
        public const string Confirmed = "Confirmed";
        public const string Preparing = "Preparing";
        public const string Delivering = "Delivering";
        public const string Paid = "Paid";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";

        public static readonly IReadOnlyList<string> All = new[]
        {
            WaitingPayment,
            WaitingConfirm,
            Pending,
            Confirmed,
            Preparing,
            Delivering,
            Paid,
            Completed,
            Cancelled
        };

        public static readonly IReadOnlyList<string> QrWorkflow = new[]
        {
            WaitingPayment,
            WaitingConfirm,
            Paid,
            Pending,
            Confirmed,
            Preparing,
            Delivering,
            Completed
        };

        public static readonly IReadOnlyList<string> CodWorkflow = new[]
        {
            Pending,
            Confirmed,
            Preparing,
            Delivering,
            WaitingPayment,
            WaitingConfirm,
            Paid,
            Completed
        };

        public static bool IsValid(string? status)
        {
            return !string.IsNullOrWhiteSpace(status)
                && All.Contains(status);
        }

        public static string? GetNextStatus(string? status)
        {
            return GetNextStatus(status, QrWorkflow);
        }

        public static string? GetNextStatus(string? status, string? paymentMethod)
        {
            return GetNextStatus(status, GetWorkflow(paymentMethod));
        }

        private static string? GetNextStatus(string? status, IReadOnlyList<string> workflow)
        {
            var currentIndex = workflow
                .Select((value, index) => new { value, index })
                .FirstOrDefault(x => x.value == status)
                ?.index;

            if (currentIndex == null || currentIndex >= workflow.Count - 1)
            {
                return null;
            }

            return workflow[currentIndex.Value + 1];
        }

        public static bool CanMoveToNext(string? currentStatus, string? nextStatus)
        {
            return GetNextStatus(currentStatus) == nextStatus;
        }

        public static bool CanMoveToNext(string? currentStatus, string? nextStatus, string? paymentMethod)
        {
            return GetNextStatus(currentStatus, paymentMethod) == nextStatus;
        }

        public static IReadOnlyList<string> GetWorkflow(string? paymentMethod)
        {
            return paymentMethod == "QR" ? QrWorkflow : CodWorkflow;
        }

        public static string GetDisplayName(string? status)
        {
            return status switch
            {
                WaitingPayment => "Chờ thanh toán",
                WaitingConfirm => "Chờ xác nhận thanh toán",
                Pending => "Chờ xác nhận đơn hàng",
                Confirmed => "Đã xác nhận đơn hàng",
                Preparing => "Đang chuẩn bị",
                Delivering => "Đang giao",
                Paid => "Đã thanh toán",
                Completed => "Hoàn thành",
                Cancelled => "Đã hủy",
                _ => status ?? "Không xác định"
            };
        }

        public static string GetDisplayName(string? status, string? paymentMethod)
        {
            if (status == Pending && paymentMethod != "QR")
            {
                return "Chờ xác nhận đơn hàng";
            }

            if (status == WaitingPayment && paymentMethod == "COD")
            {
                return "Chờ khách thanh toán";
            }

            if (status == WaitingPayment && paymentMethod == "QR")
            {
                return "Chờ chuyển khoản";
            }

            if (status == WaitingConfirm)
            {
                return "Chờ xác nhận thanh toán";
            }

            return GetDisplayName(status);
        }

        public static string GetBadgeClass(string? status)
        {
            return status switch
            {
                WaitingPayment => "badge-status badge-waiting",
                WaitingConfirm => "badge-status badge-confirm",
                Pending => "badge-status badge-pending",
                Confirmed => "badge-status badge-confirmed",
                Preparing => "badge-status badge-preparing",
                Delivering => "badge-status badge-delivering",
                Paid => "badge-status badge-paid",
                Completed => "badge-status badge-completed",
                Cancelled => "badge-status badge-cancelled",
                _ => "badge-status badge-default"
            };
        }
    }
}
