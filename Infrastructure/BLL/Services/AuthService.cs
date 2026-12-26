using DomainModel.Entities;
using Interfaces;
using Interfaces.DTO;
using Interfaces.Repository;
using Interfaces.Services;
using static BLL.Services.Validation;

namespace BLL.Services;

public sealed class AuthService(IRepository<User> users, IRepository<Client> clients,
    IRepository<Employee> employees, IUnitOfWork work) : IAuthService
{
    public Account? Current { get; private set; }

    public Account SignIn(string login, string password)
    {
        var user = users.All.SingleOrDefault(u => u.Login == login.Trim());
        if (user == null || !Passwords.Matches(password, user.PasswordHash))
            throw new InvalidOperationException("Неверный логин или пароль.");
        string name = user.ClientId is int id ? clients.Get(id).FullName :
            employees.Get(user.EmployeeId!.Value).FullName;
        return Current = new Account(user.UserId, name, (Access)user.Role, user.EmployeeId);
    }

    public void Register(string name, string phone, string passport, string login, string password)
    {
        login = Required(login);
        passport = Passport(passport);
        Check(!users.All.Any(x => x.Login == login), "Логин уже занят.");
        Check(!clients.All.Any(x => x.Passport == passport),
            "Клиент уже зарегистрирован в салоне. Обратитесь к администратору для привязки учётной записи.");
        users.Add(new User
        {
            Login = login, PasswordHash = Passwords.Hash(password), Role = UserRole.Client,
            Client = new Client { FullName = Required(name), Phone = Phone(phone), Passport = passport }
        });
        work.Save();
    }

    public void SignOut() => Current = null;

    public Account Require(params Access[] roles)
    {
        if (Current is not { } account || !roles.Contains(account.Role) ||
            !users.All.Any(x => x.UserId == account.Id && x.Role == (UserRole)account.Role &&
                x.EmployeeId == account.EmployeeId))
            throw new InvalidOperationException("Нет доступа к операции. Проверьте права и войдите заново.");
        return account;
    }
}
