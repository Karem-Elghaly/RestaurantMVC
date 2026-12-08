using Microsoft.AspNetCore.Authorization;     // عشان [Authorize]
using Microsoft.AspNetCore.SignalR;           // عشان Hub
using Restaurant.Infrastructure.Identity;     // عشان ApplicationRole.Names

namespace Restaurant.Web.Hubs; // مساحة اسم الـ Hubs

// أسماء الأحداث اللي المتصفح بيسمعلها، بنحطها هنا عشان الكتابة تبقى في مكان واحد
public static class HubEvents
{
    public const string OrderStatusChanged = "OrderStatusChanged"; // حالة طلب العميل اتغيرت
    public const string NewOrder = "NewOrder";                     // طلب جديد وصل للمطعم
}

[Authorize] // مينفعش حد يتصل بالـ Hub من غير ما يسجل دخول
public class OrderHub : Hub
{
    public const string StaffGroup = "staff"; // مجموعة الأدمن والموظفين

    // بتتنفذ لما أي متصفح يتصل
    public override async Task OnConnectedAsync()
    {
        var user = Context.User; // المستخدم المتصل

        // الأدمن والموظف بينضموا لمجموعة "staff" عشان يستقبلوا إشعارات الطلبات الجديدة
        if (user is not null &&
            (user.IsInRole(ApplicationRole.Names.Admin) || user.IsInRole(ApplicationRole.Names.Staff)))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, StaffGroup);
        }

        // العميل مش محتاج Group: SignalR بيعرف المستخدم أوتوماتيك من الـ NameIdentifier Claim وبنبعتله بـ Clients.User(id)
        await base.OnConnectedAsync();
    }
}