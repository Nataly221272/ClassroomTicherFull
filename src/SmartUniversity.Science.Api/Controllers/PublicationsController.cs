using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartUniversity.Science.Api.Configuration;
using SmartUniversity.Science.Api.DTOs;
using SmartUniversity.Science.Api.Services.Import;
using SmartUniversity.Science.Api.Services.Publications;

namespace SmartUniversity.Science.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/publications")]
public sealed class PublicationsController : ControllerBase
{
    private readonly PublicationService _publications;
    private readonly ImportService _import;

    public PublicationsController(PublicationService publications, ImportService import)
    {
        _publications = publications;
        _import = import;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] PublicationQuery query, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        if (caller is null)
        {
            return Unauthorized();
        }

        return Ok(await _publications.ListAsync(caller.Id, query, cancellationToken));
    }

    [HttpGet("types")]
    public async Task<IActionResult> Types(CancellationToken cancellationToken)
        => Ok(await _publications.TypesAsync(cancellationToken));

    [HttpPost("types")]
    public async Task<IActionResult> AddType([FromBody] CreateTypeRequest request, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        return caller is null ? Unauthorized() : this.From(await _publications.AddTypeAsync(caller, request, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        return caller is null ? Unauthorized() : this.From(await _publications.GetAsync(caller, id, cancellationToken));
    }

    [HttpPost("preview")]
    public async Task<IActionResult> Preview([FromBody] PublicationWriteRequest request, CancellationToken cancellationToken)
        => this.From(await _publications.PreviewAsync(request, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] PublicationWriteRequest request, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        return caller is null ? Unauthorized() : this.From(await _publications.CreateAsync(caller, request, cancellationToken));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] PublicationWriteRequest request, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        return caller is null ? Unauthorized() : this.From(await _publications.UpdateAsync(caller, id, request, cancellationToken));
    }

    [HttpPut("{id:guid}/personal")]
    public async Task<IActionResult> Personal(Guid id, [FromBody] PersonalUpdateRequest request, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        return caller is null ? Unauthorized() : this.From(await _publications.UpdatePersonalAsync(caller, id, request, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        return caller is null ? Unauthorized() : this.From(await _publications.RemoveAsync(caller.Id, id, cancellationToken));
    }

    [HttpPost("{id:guid}/archive")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        return caller is null ? Unauthorized() : this.From(await _publications.ArchiveAsync(caller, id, cancellationToken));
    }

    [HttpPost("{id:guid}/link")]
    public async Task<IActionResult> Link(Guid id, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        return caller is null ? Unauthorized() : this.From(await _publications.LinkAsync(caller, id, cancellationToken));
    }

    [HttpGet("{id:guid}/authors")]
    public async Task<IActionResult> Authors(Guid id, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        if (caller is null)
        {
            return Unauthorized();
        }

        var authors = await _publications.AuthorsAsync(caller.Id, id, cancellationToken);
        return authors.Count == 0 && !await Owns(caller.Id, id, cancellationToken) ? NotFound() : Ok(authors);
    }

    [HttpGet("{id:guid}/sources")]
    public async Task<IActionResult> Sources(Guid id, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        if (caller is null)
        {
            return Unauthorized();
        }

        var sources = await _publications.SourcesAsync(caller.Id, id, cancellationToken);
        return sources.Count == 0 && !await Owns(caller.Id, id, cancellationToken) ? NotFound() : Ok(sources);
    }

    [HttpGet("{id:guid}/citations")]
    public async Task<IActionResult> Citations(Guid id, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        if (caller is null)
        {
            return Unauthorized();
        }

        var citations = await _publications.CitationsAsync(caller.Id, id, cancellationToken);
        return citations.Count == 0 && !await Owns(caller.Id, id, cancellationToken) ? NotFound() : Ok(citations);
    }

    [HttpGet("{id:guid}/history")]
    public async Task<IActionResult> History(Guid id, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        if (caller is null)
        {
            return Unauthorized();
        }

        var history = await _publications.HistoryAsync(caller.Id, id, cancellationToken);
        return history.Count == 0 && !await Owns(caller.Id, id, cancellationToken) ? NotFound() : Ok(history);
    }

    [HttpPost("import")]
    [RequestSizeLimit(2 * 1024 * 1024)]
    public async Task<IActionResult> Import([FromBody] ImportBatchRequest request, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        return caller is null ? Unauthorized() : this.From(await _import.ImportAsync(caller, request, cancellationToken));
    }

    [HttpGet("import/history")]
    public async Task<IActionResult> ImportHistory(CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        return caller is null ? Unauthorized() : Ok(await _import.HistoryAsync(caller.Id, cancellationToken));
    }

    [HttpGet("duplicates")]
    public async Task<IActionResult> Duplicates(CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        return caller is null ? Unauthorized() : Ok(await _publications.DuplicatesAsync(caller, cancellationToken));
    }

    [HttpPost("duplicates/resolve")]
    public async Task<IActionResult> Resolve([FromBody] ResolveDuplicateRequest request, CancellationToken cancellationToken)
    {
        var caller = CallerOrNull();
        return caller is null ? Unauthorized() : this.From(await _publications.ResolveAsync(caller, request, cancellationToken));
    }

    private Caller? CallerOrNull()
    {
        var id = CurrentUser.Id(User);
        return string.IsNullOrEmpty(id) ? null : new Caller(id, CurrentUser.IsAdministrator(User));
    }

    private async Task<bool> Owns(string teacherId, Guid id, CancellationToken cancellationToken)
    {
        var page = await _publications.GetAsync(new Caller(teacherId, false), id, cancellationToken);
        return page.IsSuccess;
    }
}
