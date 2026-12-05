using MyStudyApp.Data.Database;
using MyStudyApp.Data.Queries;
using MyStudyApp.Data.Repositories;

namespace MyStudyApp.Services;

/// <summary>Composition root thủ công (không dùng DI container, theo plan item 3).</summary>
public sealed class AppServices : IDisposable
{
    private AppServices(DatabaseManager database)
    {
        Database = database;
        Subjects = new SubjectRepository(database.Connection);
        Questions = new QuestionRepository(database.Connection);
        Progress = new ProgressRepository(database.Connection);
        Catalog = new CatalogQueries(database.Connection);
        Study = new StudyQueries(database.Connection);
    }

    public static AppServices Create() => new(DatabaseManager.OpenDatabase());

    /// <summary>Tạo composition root trên một file DB chỉ định (dùng cho test và cửa sổ dev).</summary>
    public static AppServices Create(string databasePath) => new(DatabaseManager.OpenDatabase(databasePath));

    public DatabaseManager Database { get; }

    public SubjectRepository Subjects { get; }

    public QuestionRepository Questions { get; }

    public ProgressRepository Progress { get; }

    public CatalogQueries Catalog { get; }

    public StudyQueries Study { get; }

    public void Dispose() => Database.Dispose();
}
