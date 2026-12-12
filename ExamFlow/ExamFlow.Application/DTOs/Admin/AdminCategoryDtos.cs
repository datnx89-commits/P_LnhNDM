namespace ExamFlow.Application.DTOs.Admin;

public class AdminSubjectDto
{
    public long Id { get; set; }

    public string? Code { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsHidden { get; set; }

    public int FolderCount { get; set; }

    public int CollectionCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

public class AdminCreateSubjectRequestDto
{
    public string? Code { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class AdminUpdateSubjectRequestDto
{
    public string? Code { get; set; }

    public bool ClearCode { get; set; }

    public string? Name { get; set; }

    public bool? IsHidden { get; set; }
}

public class AdminGradeLevelDto
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public bool IsHidden { get; set; }

    public int FolderCount { get; set; }

    public int CollectionCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

public class AdminCreateGradeLevelRequestDto
{
    public string Name { get; set; } = string.Empty;

    public int? SortOrder { get; set; }
}

public class AdminUpdateGradeLevelRequestDto
{
    public string? Name { get; set; }

    public int? SortOrder { get; set; }

    public bool? IsHidden { get; set; }
}
