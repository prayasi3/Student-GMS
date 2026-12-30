using Milestone1.Data;
using Milestone1.Models;
using SQLite;

namespace Milestone1.Services;

/// <summary>A subject and the sum of the weightings of its components.</summary>
public record SubjectSummary(Subject Subject, double TotalWeighting)
{
    public bool IsComplete => Math.Abs(TotalWeighting - 100) < 0.001;
}

public interface ISubjectService
{
    Task<IReadOnlyList<SubjectSummary>> GetSummariesAsync();

    Task<Subject?> GetAsync(int id);

    Task<IReadOnlyList<AssessmentComponent>> GetComponentsAsync(int subjectId);

    Task<OperationResult> SaveAsync(Subject subject);

    Task<OperationResult> DeleteAsync(int subjectId);

    Task<OperationResult> SaveComponentAsync(AssessmentComponent component);

    Task<OperationResult> DeleteComponentAsync(int componentId);
}

public sealed class SubjectService : ISubjectService
{
    private const double Tolerance = 0.001;

    private readonly AppDatabase _database;

    public SubjectService(AppDatabase database)
    {
        _database = database;
    }

    public async Task<IReadOnlyList<SubjectSummary>> GetSummariesAsync()
    {
        var db = await _database.GetConnectionAsync();
        var subjects = await db.Table<Subject>().OrderBy(s => s.Code).ToListAsync();
        var components = await db.Table<AssessmentComponent>().ToListAsync();

        // One lookup avoids one database query for each subject.
        var bySubject = components.ToLookup(c => c.SubjectId);

        return subjects.Select(s => new SubjectSummary(s, bySubject[s.Id].Sum(c => c.Weighting)))
                       .ToList();
    }

    public async Task<Subject?> GetAsync(int id)
    {
        var db = await _database.GetConnectionAsync();
        return await db.Table<Subject>().Where(s => s.Id == id).FirstOrDefaultAsync();
    }

    public async Task<IReadOnlyList<AssessmentComponent>> GetComponentsAsync(int subjectId)
    {
        var db = await _database.GetConnectionAsync();
        return await db.Table<AssessmentComponent>()
                       .Where(c => c.SubjectId == subjectId)
                       .OrderBy(c => c.Id)
                       .ToListAsync();
    }

    public async Task<OperationResult> SaveAsync(Subject subject)
    {
        subject.Code = subject.Code.Trim().ToUpperInvariant();
        subject.Name = subject.Name.Trim();

        try
        {
            var db = await _database.GetConnectionAsync();
            if (subject.Id == 0)
            {
                await db.InsertAsync(subject);
            }
            else
            {
                await db.UpdateAsync(subject);
            }
        }
        catch (SQLiteException ex) when (ex.Result == SQLite3.Result.Constraint)
        {
            return OperationResult.Failure("A different subject already has this code.");
        }

        return OperationResult.Success("Subject saved.");
    }

    public async Task<OperationResult> DeleteAsync(int subjectId)
    {
        var db = await _database.GetConnectionAsync();

        // One transaction: the subject and its components are removed together.
        await db.RunInTransactionAsync(connection =>
        {
            connection.Table<AssessmentComponent>().Delete(c => c.SubjectId == subjectId);
            connection.Delete<Subject>(subjectId);
        });

        return OperationResult.Success("Subject deleted.");
    }

    public async Task<OperationResult> SaveComponentAsync(AssessmentComponent component)
    {
        component.Name = component.Name.Trim();

        if (component.MaxMarks <= 0 || component.Weighting <= 0)
        {
            return OperationResult.Failure("Maximum marks and weighting must be more than 0.");
        }

        var existing = await GetComponentsAsync(component.SubjectId);
        var otherWeighting = existing.Where(c => c.Id != component.Id).Sum(c => c.Weighting);

        if (otherWeighting + component.Weighting > 100 + Tolerance)
        {
            var available = Math.Max(0, 100 - otherWeighting);
            return OperationResult.Failure($"The total weighting cannot be more than 100%. Available: {available:0.##}%.");
        }

        try
        {
            var db = await _database.GetConnectionAsync();
            if (component.Id == 0)
            {
                await db.InsertAsync(component);
            }
            else
            {
                await db.UpdateAsync(component);
            }
        }
        catch (SQLiteException ex) when (ex.Result == SQLite3.Result.Constraint)
        {
            return OperationResult.Failure("This subject already has a component with this name.");
        }

        return OperationResult.Success("Component saved.");
    }

    public async Task<OperationResult> DeleteComponentAsync(int componentId)
    {
        var db = await _database.GetConnectionAsync();
        await db.DeleteAsync<AssessmentComponent>(componentId);
        return OperationResult.Success("Component deleted.");
    }
}