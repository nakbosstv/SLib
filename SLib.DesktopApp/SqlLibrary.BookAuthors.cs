using System.Data;
using Microsoft.Data.SqlClient;

namespace SLib.DesktopApp;

public sealed partial class SqlLibrary
{
    internal void SaveBook(DataTable schema, Dictionary<string, object?> values, DataRow? original,
        IReadOnlySet<int> previousAuthors, IReadOnlySet<int> selectedAuthors,
        IReadOnlySet<int>? previousCategories = null, IReadOnlySet<int>? selectedCategories = null)
    {
        RequireStaff();
        using var connection = Connect();
        using var transaction = connection.BeginTransaction();
        using var save = new SqlCommand("", connection, transaction);
        int bookId = SaveRow(save, "Books", schema, values, original, returnIdentity: original == null)
            ?? original!.Field<int>("BookId");

        using var link = new SqlCommand("", connection, transaction);
        link.Parameters.Add("@book", SqlDbType.Int).Value = bookId;
        var authorParameter = link.Parameters.Add("@author", SqlDbType.Int);
        link.CommandText = "DELETE dbo.BookAuthors WHERE BookId=@book AND AuthorId=@author";
        foreach (int author in previousAuthors.Except(selectedAuthors))
        {
            authorParameter.Value = author;
            link.ExecuteNonQuery();
        }

        link.CommandText = """
            IF NOT EXISTS (SELECT 1 FROM dbo.BookAuthors WITH (UPDLOCK,HOLDLOCK) WHERE BookId=@book AND AuthorId=@author)
                INSERT dbo.BookAuthors (BookId, AuthorId, AuthorOrder)
                SELECT @book, @author, COALESCE(MAX(CONVERT(int, AuthorOrder)), 0) + 1
                FROM dbo.BookAuthors WITH (UPDLOCK,HOLDLOCK) WHERE BookId=@book;
            """;
        foreach (int author in selectedAuthors.Except(previousAuthors))
        {
            authorParameter.Value = author;
            link.ExecuteNonQuery();
        }

        if (previousCategories != null && selectedCategories != null)
        {
            using var catLink = new SqlCommand("", connection, transaction);
            catLink.Parameters.Add("@book", SqlDbType.Int).Value = bookId;
            var catParam = catLink.Parameters.Add("@cat", SqlDbType.Int);
            catLink.CommandText = "DELETE dbo.BookCategories WHERE BookId=@book AND CategoryId=@cat";
            foreach (int cat in previousCategories.Except(selectedCategories))
            {
                catParam.Value = cat;
                catLink.ExecuteNonQuery();
            }

            catLink.CommandText = """
                IF NOT EXISTS (SELECT 1 FROM dbo.BookCategories WITH (UPDLOCK,HOLDLOCK) WHERE BookId=@book AND CategoryId=@cat)
                    INSERT dbo.BookCategories (BookId, CategoryId) VALUES (@book, @cat);
                """;
            foreach (int cat in selectedCategories.Except(previousCategories))
            {
                catParam.Value = cat;
                catLink.ExecuteNonQuery();
            }
        }

        transaction.Commit();
    }
}
