using System.Globalization;
using System.Security.Cryptography;

namespace BLL.Services;

internal static class Validation
{
    public static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static string Required(string value)
    {
        Check(!string.IsNullOrWhiteSpace(value) && value.Trim().Length <= 200,
            "Заполните обязательные поля. Максимальная длина — 200 символов.");
        return value.Trim();
    }

    public static string Phone(string value)
    {
        value = Required(value);
        Check(value.Count(char.IsDigit) is >= 7 and <= 15 && value.All(c => char.IsDigit(c) || "+- ()".Contains(c)),
            "Проверьте телефон. Введите от 7 до 15 цифр.");
        return value;
    }

    public static string Passport(string value)
    {
        string number = Required(value).Replace(" ", "");
        Check(number.Length == 10 && number.All(char.IsAsciiDigit), "Паспорт должен содержать 10 цифр.");
        return number;
    }

    public static int Integer(string value, int min, int max)
    {
        Check(int.TryParse(value, out int result) && result >= min && result <= max,
            $"Введите целое число от {min} до {max}.");
        return result;
    }

    public static decimal Number(string value, decimal min = 0, decimal max = 999999999999m)
    {
        Check(decimal.TryParse(value.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var result) && result >= min && result <= max &&
            decimal.Round(result, 2) == result, $"Введите число от {min} до {max} с точностью до сотых.");
        return result;
    }
}

internal static class Passwords
{
    private const int Iterations = 600000;
    private static byte[] Derive(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);

    public static string Hash(string password)
    {
        Validation.Check(!string.IsNullOrWhiteSpace(password),
            "Введите пароль");
        var salt = RandomNumberGenerator.GetBytes(16);
        return Convert.ToBase64String(salt) + "." + Convert.ToBase64String(Derive(password, salt));
    }

    public static bool Matches(string password, string stored)
    {
        var parts = stored.Split('.');
        return CryptographicOperations.FixedTimeEquals(Derive(password, Convert.FromBase64String(parts[0])),
            Convert.FromBase64String(parts[1]));
    }
}
