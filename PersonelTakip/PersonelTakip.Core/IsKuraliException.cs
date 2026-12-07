namespace PersonelTakip.Core;

/// <summary>Kullanıcıya gösterilecek iş kuralı ihlali.</summary>
public class IsKuraliException(string mesaj) : Exception(mesaj);
