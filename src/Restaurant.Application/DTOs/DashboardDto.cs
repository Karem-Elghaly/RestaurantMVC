namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class DashboardDto // كل أرقام لوحة الأدمن في كلاس واحد
{
    public decimal TodaySales { get; set; } // مبيعات النهارده

    public int TodayOrdersCount { get; set; } // عدد طلبات النهارده

    public int TotalOrdersCount { get; set; } // إجمالي كل الطلبات

    public int PendingOrdersCount { get; set; } // الطلبات اللي لسه Pending

    public int PendingReservationsCount { get; set; } // الحجوزات اللي مستنية رد

    public decimal TotalRevenue { get; set; } // إجمالي الإيرادات (الطلبات المدفوعة أو المسلّمة)

    public List<TopSellingItemDto> TopSellingItems { get; set; } = new(); // أكتر الأصناف مبيعاً

    public List<DailySalesDto> Last7DaysSales { get; set; } = new(); // مبيعات آخر 7 أيام للرسم البياني
}

public class TopSellingItemDto // صنف من أكتر الأصناف مبيعاً
{
    public string ItemName { get; set; } = string.Empty; // اسم الصنف

    public int QuantitySold { get; set; } // الكمية المباعة

    public decimal Revenue { get; set; } // الإيراد منه
}

public class DailySalesDto // مبيعات يوم واحد
{
    public DateTime Date { get; set; } // اليوم

    public decimal Sales { get; set; } // مبيعاته

    public int OrdersCount { get; set; } // عدد طلباته
}