using Microsoft.Extensions.Logging;
using Milestone1.Data;
using Milestone1.Services;

namespace Milestone1;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>()
            .ConfigureFonts(fonts => fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular"));

        builder.Services.AddMauiBlazorWebView();

        // Data layer
        builder.Services.AddSingleton(new AppPaths(FileSystem.AppDataDirectory));
        builder.Services.AddSingleton<AppDatabase>();

        // Business layer
        builder.Services.AddSingleton<IAuthService, AuthService>();
        builder.Services.AddSingleton<IStudentService, StudentService>();
        builder.Services.AddSingleton<ISubjectService, SubjectService>();
        builder.Services.AddSingleton<ILoggerProvider, FileLoggerProvider>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}