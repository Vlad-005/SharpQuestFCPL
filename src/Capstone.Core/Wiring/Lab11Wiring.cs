using System.Collections.ObjectModel;
using Capstone.Core.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab11Wiring : ILab11Wiring
{
    private readonly Lab02Wiring _lab02 = new();
    private readonly Lab04Wiring _lab04 = new();

    public IItem CreateSample(int seed) => _lab02.CreateSample(seed);
    public IReadOnlyList<Type> KindTypes => _lab04.KindTypes;
    public IItem CreateOfKind(int kindIndex, int seed) => _lab04.CreateOfKind(kindIndex, seed);

    public IItemDatabase Open(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("A database path is required.", nameof(path));

        var fullPath = Path.GetFullPath(path);
        var folder = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder);

        if (File.Exists(fullPath))
        {
            try
            {
                using var connection = new SqliteConnection($"Data Source={fullPath};Mode=ReadOnly");
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "PRAGMA schema_version;";
                command.ExecuteScalar();
            }
            catch (SqliteException ex)
            {
                throw new InvalidDataException("The file is not a valid SQLite database.", ex);
            }
        }

        try
        {
            return new InventoryDatabase(fullPath);
        }
        catch (Exception ex) when (ex is SqliteException or InvalidOperationException)
        {
            throw new InvalidDataException("The file is not a valid SQLite database.", ex);
        }
    }
}
