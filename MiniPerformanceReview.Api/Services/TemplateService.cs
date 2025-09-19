using Microsoft.EntityFrameworkCore;
using MiniPerformanceReview.Api.Data;
using MiniPerformanceReview.Api.Domain.Entities;
using MiniPerformanceReview.Api.DTOs;

namespace MiniPerformanceReview.Api.Services;

public interface ITemplateService
{
    Task<FormTemplate> CreateTemplateAsync(int hrId, CreateTemplateRequest req);
    Task<FormTemplate> UpdateTemplateAsync(int hrId, int templateId, UpdateTemplateRequest req);
    Task DeleteTemplateAsync(int hrId, int templateId);
    Task<FormTemplate?> GetTemplateAsync(int templateId);
}

public class TemplateService : ITemplateService
{
    private readonly AppDbContext _db;
    public TemplateService(AppDbContext db) { _db = db; }

    public async Task<FormTemplate> CreateTemplateAsync(int hrId, CreateTemplateRequest req)
    {
        var template = new FormTemplate { HrId = hrId, TemplateName = req.TemplateName };
        _db.FormTemplates.Add(template);
        await _db.SaveChangesAsync();

        foreach (var q in req.Questions)
            _db.FormQuestions.Add(new FormQuestion { TemplateId = template.TemplateId, QuestionText = q.QuestionText, QuestionType = q.QuestionType });

        await _db.SaveChangesAsync();
        return await _db.FormTemplates.Include(t => t.Questions).FirstAsync(t => t.TemplateId == template.TemplateId);
    }

    public async Task<FormTemplate> UpdateTemplateAsync(int hrId, int templateId, UpdateTemplateRequest req)
    {
        var template = await _db.FormTemplates.Include(t => t.Questions).FirstOrDefaultAsync(t => t.TemplateId == templateId && t.HrId == hrId);
        if (template == null) throw new InvalidOperationException("Template not found");

        template.TemplateName = req.TemplateName;

        foreach (var q in req.Questions)
        {
            if (q.QuestionId.HasValue)
            {
                var existing = template.Questions.FirstOrDefault(x => x.QuestionId == q.QuestionId.Value);
                if (existing == null) continue;

                if (q.Remove) _db.FormQuestions.Remove(existing);
                else { existing.QuestionText = q.QuestionText; existing.QuestionType = q.QuestionType; }
            }
            else
            {
                _db.FormQuestions.Add(new FormQuestion { TemplateId = template.TemplateId, QuestionText = q.QuestionText, QuestionType = q.QuestionType });
            }
        }

        await _db.SaveChangesAsync();
        return await _db.FormTemplates.Include(t => t.Questions).FirstAsync(t => t.TemplateId == template.TemplateId);
    }

    public async Task DeleteTemplateAsync(int hrId, int templateId)
    {
        var template = await _db.FormTemplates.FirstOrDefaultAsync(t => t.TemplateId == templateId && t.HrId == hrId);
        if (template == null) return;
        _db.FormTemplates.Remove(template);
        await _db.SaveChangesAsync();
    }

    public Task<FormTemplate?> GetTemplateAsync(int templateId) =>
        _db.FormTemplates.Include(t => t.Questions).FirstOrDefaultAsync(t => t.TemplateId == templateId);
}
