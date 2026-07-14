using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using PersonalFinanceTracker.Application.Behaviors;
using PersonalFinanceTracker.Application.Mapping;
using PersonalFinanceTracker.Application.Services;

namespace PersonalFinanceTracker.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddAutoMapper(typeof(ApplicationMappingProfile).Assembly);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddMediatR(configuration => configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<IBudgetService, BudgetService>();
        services.AddScoped<IBudgetAlertService, BudgetAlertService>();
        services.AddScoped<ISavingsGoalService, SavingsGoalService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<INotificationService, NotificationService>();
        return services;
    }
}
