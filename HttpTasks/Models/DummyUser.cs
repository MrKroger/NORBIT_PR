namespace Norbit.HttpTasks.Models;

/// <summary>
/// Пользователь из тестового REST API.
/// </summary>
/// <param name="Id">Идентификатор пользователя.</param>
/// <param name="Name">Имя пользователя.</param>
/// <param name="Salary">Зарплата.</param>
/// <param name="Age">Возраст.</param>
public sealed record DummyUser(
    int Id,
    string Name,
    decimal Salary,
    int Age);
