using System.Text;
using Domain.Enumerator;
using Domain.Exceptions;
using Domain.Services;

namespace Api.Commands;

/// <summary>Creates an administrator from the terminal: dotnet run --project Api -- create-admin</summary>
internal static class CreateAdminCommand
{
    internal const string Name = "create-admin";

    internal static async Task<int> RunAsync(IServiceProvider services)
    {
        var name = Ask("Name");
        var email = Ask("E-mail");
        var password = AskPassword("Password (8 or more characters, with a number)");
        if (AskPassword("Repeat the password") != password) return Fail("The passwords are different.");

        using var scope = services.CreateScope();
        try
        {
            var user = await scope.ServiceProvider.GetRequiredService<IUserService>()
                .CreateAsync(new NewUser(name, email, UserRole.ADMIN, password));
            Console.WriteLine($"Administrator created: {user.Email}");
            return 0;
        }
        catch (DomainException ex)
        {
            return Fail(ex.Message);
        }
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }

    private static string Ask(string label)
    {
        Console.Write($"{label}: ");
        return Console.ReadLine() ?? "";
    }

    private static string AskPassword(string label)
    {
        if (Console.IsInputRedirected) return Ask(label);

        Console.Write($"{label}: ");
        var value = new StringBuilder();
        while (Console.ReadKey(intercept: true) is var key && key.Key != ConsoleKey.Enter)
        {
            if (key.Key == ConsoleKey.Backspace) value.Length = Math.Max(0, value.Length - 1);
            else if (!char.IsControl(key.KeyChar)) value.Append(key.KeyChar);
        }
        Console.WriteLine();
        return value.ToString();
    }
}
