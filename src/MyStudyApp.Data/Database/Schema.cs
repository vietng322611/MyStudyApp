namespace MyStudyApp.Data.Database;

internal static class Schema
{
    public const string Sql = @"
CREATE TABLE IF NOT EXISTS Subject (
    SubjectId INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Question (
    QuestionId INTEGER PRIMARY KEY AUTOINCREMENT,
    SubjectId INTEGER NOT NULL,
    Content TEXT NOT NULL,
    Explanation TEXT,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT NOT NULL,
    FOREIGN KEY (SubjectId) REFERENCES Subject(SubjectId)
);

CREATE TABLE IF NOT EXISTS AnswerOption (
    AnswerOptionId INTEGER PRIMARY KEY AUTOINCREMENT,
    QuestionId INTEGER NOT NULL,
    Content TEXT NOT NULL,
    IsCorrect INTEGER NOT NULL CHECK (IsCorrect IN (0,1)),
    DisplayOrder INTEGER NOT NULL CHECK (DisplayOrder IN (1,2,3,4)),
    FOREIGN KEY (QuestionId) REFERENCES Question(QuestionId),
    UNIQUE (QuestionId, DisplayOrder)
);

CREATE TABLE IF NOT EXISTS QuestionProgress (
    QuestionId INTEGER PRIMARY KEY,
    Status TEXT NOT NULL CHECK (Status IN ('Correct','Incorrect')),
    LastAnsweredAt TEXT NOT NULL,
    FOREIGN KEY (QuestionId) REFERENCES Question(QuestionId)
);
";
}
