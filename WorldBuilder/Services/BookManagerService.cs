using System.IO;
using System.Text.Json;
using WorldBuilder.Models;

namespace WorldBuilder.Services;

/// <summary>
/// Service for managing multiple books
/// </summary>
public class BookManagerService
{
    private readonly string _booksDirectory;
    private readonly string _booksIndexFile;
    private readonly JsonSerializerOptions _jsonOptions;

    public BookManagerService()
    {
        // Store books in AppData/Local/WorldBuilder/Books
        _booksDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WorldBuilder",
            "Books");
        
        _booksIndexFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WorldBuilder",
            "books_index.json");

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        // Ensure directory exists
        Directory.CreateDirectory(_booksDirectory);
    }

    /// <summary>
    /// Gets all books metadata
    /// </summary>
    public async Task<List<Book>> GetAllBooksAsync()
    {
        try
        {
            if (!File.Exists(_booksIndexFile))
            {
                // Check for legacy autosave file and migrate
                await MigrateLegacyDataAsync();
                
                // If no legacy data was migrated, create an empty index file
                if (!File.Exists(_booksIndexFile))
                {
                    var emptyBooks = new List<Book>();
                    string emptyJson = JsonSerializer.Serialize(emptyBooks, _jsonOptions);
                    await File.WriteAllTextAsync(_booksIndexFile, emptyJson);
                    return emptyBooks;
                }
            }

            string json = await File.ReadAllTextAsync(_booksIndexFile);
            var books = JsonSerializer.Deserialize<List<Book>>(json, _jsonOptions);
            return books ?? new List<Book>();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading books: {ex.Message}");
            return new List<Book>();
        }
    }

    /// <summary>
    /// Saves book metadata to the index
    /// </summary>
    public async Task SaveBookMetadataAsync(Book book)
    {
        try
        {
            var books = await GetAllBooksAsync();
            
            var existingBook = books.FirstOrDefault(b => b.Id == book.Id);
            if (existingBook != null)
            {
                // Update existing
                books.Remove(existingBook);
            }
            
            books.Add(book);
            
            string json = JsonSerializer.Serialize(books, _jsonOptions);
            await File.WriteAllTextAsync(_booksIndexFile, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving book metadata: {ex.Message}");
        }
    }

    /// <summary>
    /// Saves book project data
    /// </summary>
    public async Task<bool> SaveBookDataAsync(string bookId, ProjectData projectData)
    {
        try
        {
            string bookFilePath = GetBookFilePath(bookId);
            projectData.LastSaved = DateTime.Now;
            
            string json = JsonSerializer.Serialize(projectData, _jsonOptions);
            await File.WriteAllTextAsync(bookFilePath, json);
            
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving book data: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Loads book project data
    /// </summary>
    public async Task<ProjectData?> LoadBookDataAsync(string bookId)
    {
        try
        {
            string bookFilePath = GetBookFilePath(bookId);
            
            if (!File.Exists(bookFilePath))
            {
                return null;
            }

            string json = await File.ReadAllTextAsync(bookFilePath);
            var projectData = JsonSerializer.Deserialize<ProjectData>(json, _jsonOptions);
            return projectData;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading book data: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Deletes a book and its data
    /// </summary>
    public async Task DeleteBookAsync(string bookId)
    {
        try
        {
            // Remove from index
            var books = await GetAllBooksAsync();
            var book = books.FirstOrDefault(b => b.Id == bookId);
            if (book != null)
            {
                books.Remove(book);
                string json = JsonSerializer.Serialize(books, _jsonOptions);
                await File.WriteAllTextAsync(_booksIndexFile, json);
            }

            // Delete book data file
            string bookFilePath = GetBookFilePath(bookId);
            if (File.Exists(bookFilePath))
            {
                File.Delete(bookFilePath);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error deleting book: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// Gets the file path for a specific book's data
    /// </summary>
    private string GetBookFilePath(string bookId)
    {
        return Path.Combine(_booksDirectory, $"{bookId}.json");
    }

    /// <summary>
    /// Migrates legacy single-book autosave to multi-book system
    /// </summary>
    private async Task MigrateLegacyDataAsync()
    {
        try
        {
            string legacyPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WorldBuilder",
                "autosave.json");

            if (File.Exists(legacyPath))
            {
                // Create a book from legacy data
                var legacyBook = new Book
                {
                    Id = Guid.NewGuid().ToString(),
                    Title = "My Book (Migrated)",
                    Author = "Unknown Author",
                    Description = "Migrated from previous version",
                    CreatedDate = File.GetCreationTime(legacyPath),
                    LastModified = File.GetLastWriteTime(legacyPath)
                };

                // Copy the data file
                string newBookPath = GetBookFilePath(legacyBook.Id);
                File.Copy(legacyPath, newBookPath, true);

                // Save the book metadata
                var books = new List<Book> { legacyBook };
                string json = JsonSerializer.Serialize(books, _jsonOptions);
                await File.WriteAllTextAsync(_booksIndexFile, json);

                System.Diagnostics.Debug.WriteLine("Successfully migrated legacy data");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error migrating legacy data: {ex.Message}");
        }
    }
}

