namespace ExamFlow.Application.DTOs.Catalog;

public class CatalogMetadataResponseDto
{
    public List<SubjectDto> Subjects { get; set; } = new();

    public List<GradeLevelDto> GradeLevels { get; set; } = new();
}
