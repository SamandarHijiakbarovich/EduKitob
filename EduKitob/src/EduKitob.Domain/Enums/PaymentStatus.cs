namespace EduKitob.Domain.Enums;

public enum PaymentStatus
{
    Kutilmoqda = 1,        // To'lov kutilmoqda (hali to'lanmagan)
    TasdiqKutilmoqda = 2,  // Chek yuklandi, admin tasdig'i kutilmoqda
    Tolangan = 3,          // To'langan / tasdiqlangan
    BekorQilindi = 4       // To'lov bekor qilindi
}
