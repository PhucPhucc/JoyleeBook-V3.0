using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace JoyleeBook.PaymentService.Api.Data;

public sealed class PaymentDbContextFactory : IDesignTimeDbContextFactory<PaymentDbContext>
{
    public PaymentDbContext CreateDbContext(string[] args)
    {
        string? connectionString = null;
        for (var i = 0; i < args.Length; i++)
        {
            if ((args[i] == "--connection" || args[i] == "-c") && i + 1 < args.Length)
            {
                connectionString = args[i + 1];
                break;
            }
        }

        connectionString ??= Environment.GetEnvironmentVariable("ConnectionStrings__Database")
                             ?? Environment.GetEnvironmentVariable("CONNECTIONSTRINGS__DATABASE")
                             ?? "Server=sqlserver-db,1433;Database=PaymentDb;User Id=joyleebook_payment;Password=DesignTimePassword;Encrypt=True;TrustServerCertificate=True";

        var optionsBuilder = new DbContextOptionsBuilder<PaymentDbContext>();
        optionsBuilder.UseSqlServer(connectionString);
        return new PaymentDbContext(optionsBuilder.Options);
    }
}
