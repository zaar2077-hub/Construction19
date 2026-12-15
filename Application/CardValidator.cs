using System.Text.RegularExpressions;
using static Construction.Application.Rules;

namespace Construction.Application;

internal static class CardValidator
{
    public static void SupplierDetails(Supplier supplier)
    {
        Text(supplier.Name, supplier.Address, supplier.Bank);
        FullName(supplier.Director, "ФИО руководителя");
        var inn = supplier.Inn;
        Require(inn.Length is 10 or 12 && inn.All(char.IsAsciiDigit), "ИНН должен содержать 10 или 12 цифр.");
        var valid = inn.Length == 10
            ? CheckDigit(inn, [2, 4, 10, 3, 5, 9, 4, 6, 8])
            : CheckDigit(inn, [7, 2, 4, 10, 3, 5, 9, 4, 6, 8])
              && CheckDigit(inn, [3, 7, 2, 4, 10, 3, 5, 9, 4, 6, 8]);
        Require(valid && inn.Any(c => c != '0'), "Проверьте контрольные цифры ИНН.");
        Require(supplier.Account.Length == 20 && supplier.Account.All(char.IsAsciiDigit),
            "Расчётный счёт должен содержать 20 цифр.");
        Require(Regex.IsMatch(supplier.Phone, @"\A(?:\+7|8)[ -]?(?:\([0-9]{3}\)|[0-9]{3})[ -]?[0-9]{3}[ -]?[0-9]{2}[ -]?[0-9]{2}\z"),
            "Телефон руководителя укажите в формате +7 (999) 123-45-67 или 89991234567.");
    }

    private static bool CheckDigit(string inn, ReadOnlySpan<int> weights)
    {
        int sum = 0;
        for (int i = 0; i < weights.Length; i++)
            sum += (inn[i] - '0') * weights[i];
        return sum % 11 % 10 == inn[weights.Length] - '0';
    }

    private static void FullName(string name, string field) =>
        Require(Regex.IsMatch(name.Trim(), @"\A\p{L}+(?:[’' -]\p{L}+)*\z"),
            $"{field} может содержать буквы, пробелы, дефисы и апострофы.");

    public static void WorkerDetails(Builder person, DateOnly today)
    {
        FullName(person.Name, "ФИО строителя");
        Require(!string.IsNullOrWhiteSpace(person.Address), "Укажите адрес проживания.");
        Require(person.Gender is "М" or "Ж", "Выберите пол.");
        Require(person.Birth < today, "Дата рождения должна быть раньше сегодняшней даты.");
        var age = today.Year - person.Birth.Year;
        if (person.Birth.AddYears(age) > today) age--;
        Require(person.Years >= 0 && person.Years <= age - 14,
            "Проверьте стаж и дату рождения. В программе стаж отсчитывается с 14 лет.");
    }
}
