namespace SmartUniversity.DocumentImport.Api.Services.DocumentReaders;

public sealed class DocumentContent
{
    public List<DocumentPage> Pages { get; } = [];
    public List<string> Warnings { get; } = [];
}

public sealed class DocumentPage
{
    public int Number { get; init; }
    public List<TextBlock> Blocks { get; } = [];
    public List<DocumentTable> Tables { get; } = [];
}

public sealed class TextBlock
{
    public string Text { get; init; } = string.Empty;
    public int PageNumber { get; init; }
}

public sealed class DocumentTable
{
    public int PageNumber { get; init; }
    public List<DocumentRow> Rows { get; } = [];
}

public sealed class DocumentRow
{
    public int Index { get; init; }
    public List<DocumentCell> Cells { get; } = [];
}

public sealed class DocumentCell
{
    public int Column { get; init; }
    public string Text { get; init; } = string.Empty;
    public bool HorizontalContinuation { get; init; }
    public bool VerticalContinuation { get; init; }
}
