namespace Restaurant.Web.ViewModels; // مساحة اسم الـ ViewModels

// record: كلاس صغير للقراءة فقط، مناسب لتمرير 3 قيم لـ Partial
public record FavoriteButtonModel(int MenuItemId, string Name, bool IsFavorite);