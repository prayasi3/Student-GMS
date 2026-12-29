using Microsoft.Extensions.Logging;
using Milestone1.Data;
using Milestone1.Models;
using SQLite;

namespace Milestone1.Services;

public interface IStudentService
{
    Task<PagedResult<Student>> SearchAsync(string? searchText, bool includeInactive, int page, int pageSize);

    Task<Student?> GetAsync(int id);

    Task<OperationResult> SaveAsync(Student student, PhotoUpload? newPhoto);

    Task<OperationResult> SetActiveAsync(int id, bool isActive);

    Task<OperationResult> DeleteAsync(int id);

    Task<int> CountActiveAsync();

    Task<string?> GetPhotoDataUrlAsync(string? fileName);
}

public sealed class StudentService : IStudentService
{
    private readonly AppDatabase _database;
    private readonly AppPaths _paths;
    private readonly ILogger<StudentService> _logger;

    public StudentService(AppDatabase database, AppPaths paths, ILogger<StudentService> logger)
    {
        _database = database;
        _paths = paths;
        _logger = logger;
    }

    public async Task<PagedResult<Student>> SearchAsync(string? searchText, bool includeInactive, int page, int pageSize)
    {
        var db = await _database.GetConnectionAsync();
        var query = db.Table<Student>();

        if (!includeInactive)
        {
            query = query.Where(s => s.IsActive == true);
        }

        var term = searchText?.Trim().ToLower();
        if (!string.IsNullOrEmpty(term))
        {
            // Lower case on both sides makes the search ignore upper and lower case.
            query = query.Where(s => s.FullName.ToLower().Contains(term)
                                     || s.StudentNumber.ToLower().Contains(term)
                                     || s.Programme.ToLower().Contains(term));
        }

        // The database counts and pages, so only one page is loaded into memory.
        var total = await query.CountAsync();
        var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        var safePage = Math.Clamp(page, 1, lastPage);

        var items = await query.OrderBy(s => s.FullName)
                               .Skip((safePage - 1) * pageSize)
                               .Take(pageSize)
                               .ToListAsync();

        return new PagedResult<Student>(items, total, safePage, pageSize);
    }

    public async Task<Student?> GetAsync(int id)
    {
        var db = await _database.GetConnectionAsync();
        return await db.Table<Student>().Where(s => s.Id == id).FirstOrDefaultAsync();
    }

    public async Task<OperationResult> SaveAsync(Student student, PhotoUpload? newPhoto)
    {
        Normalise(student);

        if (student.DateOfBirth.Date >= DateTime.Today)
        {
            return OperationResult.Failure("The date of birth must be in the past.");
        }

        var oldPhoto = student.PhotoFileName;
        string? savedPhoto = null;

        try
        {
            if (newPhoto is not null)
            {
                savedPhoto = $"{Guid.NewGuid():N}{newPhoto.Extension}";
                await File.WriteAllBytesAsync(Path.Combine(_paths.PhotoFolder, savedPhoto), newPhoto.Content);
                student.PhotoFileName = savedPhoto;
            }

            student.UpdatedAt = DateTime.UtcNow;
            var db = await _database.GetConnectionAsync();

            if (student.Id == 0)
            {
                await db.InsertAsync(student);
            }
            else
            {
                await db.UpdateAsync(student);
            }
        }
        catch (SQLiteException ex) when (ex.Result == SQLite3.Result.Constraint)
        {
            student.PhotoFileName = oldPhoto;
            DeletePhoto(savedPhoto);
            return OperationResult.Failure("A different student already has this student ID.");
        }
        catch (IOException ex)
        {
            _logger.LogError(ex, "The profile picture could not be saved.");
            student.PhotoFileName = oldPhoto;
            return OperationResult.Failure("The profile picture could not be saved.");
        }

        if (savedPhoto is not null)
        {
            DeletePhoto(oldPhoto);
        }

        return OperationResult.Success("Student saved.");
    }

    public async Task<OperationResult> SetActiveAsync(int id, bool isActive)
    {
        var student = await GetAsync(id);
        if (student is null)
        {
            return OperationResult.Failure("The student was not found.");
        }

        student.IsActive = isActive;
        student.UpdatedAt = DateTime.UtcNow;
        var db = await _database.GetConnectionAsync();
        await db.UpdateAsync(student);

        return OperationResult.Success(isActive ? "Student activated." : "Student deactivated.");
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var student = await GetAsync(id);
        if (student is null)
        {
            return OperationResult.Failure("The student was not found.");
        }

        var db = await _database.GetConnectionAsync();
        await db.DeleteAsync(student);
        DeletePhoto(student.PhotoFileName);

        return OperationResult.Success("Student deleted.");
    }

    public async Task<int> CountActiveAsync()
    {
        var db = await _database.GetConnectionAsync();
        return await db.Table<Student>().Where(s => s.IsActive == true).CountAsync();
    }

    public async Task<string?> GetPhotoDataUrlAsync(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName))
        {
            return null;
        }

        var path = Path.Combine(_paths.PhotoFolder, Path.GetFileName(fileName));
        if (!File.Exists(path))
        {
            return null;
        }

        var type = Path.GetExtension(path) == ".png" ? "image/png" : "image/jpeg";
        var bytes = await File.ReadAllBytesAsync(path);
        return $"data:{type};base64,{Convert.ToBase64String(bytes)}";
    }

    private static void Normalise(Student student)
    {
        student.StudentNumber = student.StudentNumber.Trim().ToUpperInvariant();
        student.FullName = student.FullName.Trim();
        student.Email = student.Email.Trim();
        student.Programme = student.Programme.Trim();
    }

    private void DeletePhoto(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName))
        {
            return;
        }

        try
        {
            File.Delete(Path.Combine(_paths.PhotoFolder, fileName));
        }
        catch (IOException ex)
        {
            // A picture that stays on disk must not stop the main action.
            _logger.LogWarning(ex, "An old profile picture could not be deleted.");
        }
    }
}