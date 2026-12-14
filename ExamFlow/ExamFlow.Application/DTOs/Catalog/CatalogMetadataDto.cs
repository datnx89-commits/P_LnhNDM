namespace ExamFlow.Application.DTOs.Catalog;

public class CatalogMetadataDto
{
    public List<CatalogSubjectDto> Subjects { get; set; } = new();

    public List<CatalogGradeLevelDto> GradeLevels { get; set; } = new();
}

public class CatalogSubjectDto
{
    public long Id { get; set; }

    public string? Code { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class CatalogGradeLevelDto
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}
