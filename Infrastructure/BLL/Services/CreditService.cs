using Interfaces.DTO;
using Interfaces.Services;
using static BLL.Services.Validation;

namespace BLL.Services;

public sealed class CreditService : ICreditService
{
    public const decimal AnnualRate = 25m;
    internal static decimal Money(decimal n) => Math.Round(n, 2, MidpointRounding.AwayFromZero);

    public Loan Calculate(decimal total, Financing terms)
    {
        Check(terms.Months is >= 1 and <= 120, "Срок кредита — от 1 до 120 месяцев.");
        Check(terms.DownPayment >= 0 && terms.DownPayment < total && Money(terms.DownPayment) == terms.DownPayment,
            "Взнос должен быть неотрицательным и меньше суммы сделки. При обмене без доплаты отключите кредит.");
        decimal principal = total - terms.DownPayment;
        decimal rate = AnnualRate / 1200m;
        decimal factor = 1;
        for (int i = 0; i < terms.Months; i++) factor *= 1 + rate;
        decimal monthly = Money(principal * rate * factor / (factor - 1));
        Check(monthly > Money(principal * rate), "Для такой суммы выберите более короткий срок.");
        return new(terms.DownPayment, terms.Months, principal, AnnualRate, monthly);
    }

    public IReadOnlyList<Payment> Schedule(Loan loan)
    {
        var rows = new List<Payment>();
        decimal balance = loan.Principal;
        for (int i = 1; i <= loan.Months && balance > 0; i++)
        {
            decimal interest = Money(balance * loan.Rate / 1200m);
            decimal principal = i == loan.Months ? balance : Math.Min(balance, loan.Monthly - interest);
            balance -= principal;
            rows.Add(new(i, principal, interest, principal + interest, balance));
        }
        return rows;
    }
}
