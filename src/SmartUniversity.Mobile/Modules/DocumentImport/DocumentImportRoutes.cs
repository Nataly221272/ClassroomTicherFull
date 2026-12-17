namespace SmartUniversity.Mobile.Modules.DocumentImport;

public static class DocumentImportRoutes
{
    public const string Home = "document-import";
    public const string Processing = "document-import-processing";
    public const string Result = "document-import-result";
    public const string Edit = "document-import-edit";
    public const string Confirm = "document-import-confirm";
    public const string History = "document-import-history";
}

internal static class DocumentImportPages
{
    public static T Resolve<T>() where T : class
        => IPlatformApplication.Current?.Services.GetService<T>()
           ?? throw new InvalidOperationException($"Сервис {typeof(T).Name} не зарегистрирован.");
}
