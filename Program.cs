using Microsoft.AspNetCore.Http.HttpResults;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
var projetos = new List<Projeto>();
app.MapPost("/projetos", (CreateProjetoDto dto) =>
{
    try
    {
        var novoId = projetos.Any() ? projetos.Max(c => c.Id) + 1 : 1;
        var projeto = new Projeto(novoId, dto.Nome);

        projetos.Add(projeto);
        var projetoDto = new ProjetoResponseDto
        (
            projeto.Id,
            projeto.Nome,
            projeto.CriadoEm
        );
        return Results.Created($"/projetos/{projetoDto.Id}", projetoDto);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(ex.Message);
    }

});
app.MapGet("/projetos", () =>
 {
     var lista = projetos.
     Select(p => new ProjetoResponseDto(p.Id, p.Nome, p.CriadoEm)).
     ToList();
     return Results.Ok(lista);
 });
app.MapGet("/projetos/{id:int}", (int id) =>
{

    var projeto = projetos.FirstOrDefault(p => p.Id == id);
    if (projeto is null) return Results.NotFound("Não existe projeto com esse Id");

    var dto = new ProjetoResponseDto(projeto.Id, projeto.Nome, projeto.CriadoEm);
    return Results.Ok(dto);
});
app.MapPut("/projetos/{id:int}", (int id, CreateProjetoDto dto) =>
{
    var projeto = projetos.FirstOrDefault(p => p.Id == id);
    if (projeto is null) return Results.NotFound();
    try
    {
        projeto.AtualizarNome(dto.Nome);
        return Results.NoContent();
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(ex.Message);
    }
});
app.MapPost("/projetos/{projetoId:int}/tarefas", (int projetoId, CreateTarefaDto dto) =>
{
    var projeto = projetos.FirstOrDefault(p => p.Id == projetoId);
    if (projeto is null) return Results.NotFound();
    var novoId = projeto.Tarefas.Any() ? projeto.Tarefas.Max(t => t.Id) + 1 : 1;
    try
    {
        var tarefa = new Tarefa(novoId, dto.Titulo, dto.Descricao, dto.Prioridade, projetoId);
        projeto.Tarefas.Add(tarefa);
        return Results.Created($"/projetos/{projetoId}/tarefas/{tarefa.Id}", tarefa);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(ex.Message);
    }
});
app.MapGet("/projetos/{projetoId:int}/tarefas", (int projetoId) =>
{
    var projeto = projetos.FirstOrDefault(p => p.Id == projetoId);
    if (projeto is null) return Results.NotFound("Projeto não encontrado ");
    return Results.Ok(projeto.Tarefas);
});
app.MapDelete("/projetos/{id:int}", (int id) =>
{
    var projeto = projetos.FirstOrDefault(p => p.Id == id);
    if (projeto is null) return Results.NotFound("Não existe um projeto com esse id");

    if (projeto.Tarefas.Any()) return Results.BadRequest("O projeto possui tarefas e não pode ser excluído");
    projetos.Remove(projeto);
    return Results.NoContent();
});
app.MapPatch("/projetos/{projetoId:int}/tarefas/{id:int}/concluir", (int projetoId, int id) =>
{
    var projeto = projetos.FirstOrDefault(p => p.Id == projetoId);
    if (projeto is null) return Results.NotFound("Não existe um projeto com esse Id");
    var tarefa = projeto.Tarefas.FirstOrDefault(t => t.Id == id);
    if (tarefa is null) return Results.NotFound("Tarefa não encontrada nesse projeto.");
    try
    {
        tarefa.Concluir();
        return Results.NoContent();
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(ex.Message);
    }

});
app.Run();
class Projeto
{
    public int Id { get; private set; }
    public string Nome { get; private set; } = "";
    public DateTime CriadoEm { get; private set; } = DateTime.UtcNow;
    public List<Tarefa> Tarefas { get; private set; } = new();

    public Projeto(int id, string nome)
    {
        if (string.IsNullOrWhiteSpace(nome) || nome.Trim().Length < 3)
        {
            throw new ArgumentException("Nome do projeto deve ter no mínimo 3 caracteres", nameof(nome));
        }
        Id = id;
        Nome = nome.Trim();
        CriadoEm = DateTime.UtcNow;
    }
    public void AtualizarNome(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome) || nome.Trim().Length < 3)
        {
            throw new ArgumentException("Nome do projeto deve ter no mínimo 3 caracteres");
        }
        Nome = nome.Trim();
    }
}
class Tarefa
{
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public string Descricao { get; set; } = "";
    public StatusTarefa Status { get; private set; } = StatusTarefa.Pendente;
    public PrioridadeTarefa Prioridade { get; set; }
    public int ProjetoId { get; set; }
    public DateTime? ConcluidoEm { get; private set; }

    public Tarefa(int id, string titulo, string descricao, PrioridadeTarefa prioridade, int projetoId)
    {
        if (string.IsNullOrWhiteSpace(titulo) || titulo.Trim().Length < 3)
        {
            throw new ArgumentException("O titulo deve ter no mínimo 3 caracteres");
        }
        if (projetoId <= 0)
        {
            throw new ArgumentException("O id do projeto não pode ser menor ou igual a 0");
        }
        Id = id;
        Titulo = titulo.Trim();
        Descricao = descricao.Trim();
        Prioridade = prioridade;
        ProjetoId = projetoId;
    }
    public void Concluir()
    {
        if (Status == StatusTarefa.Concluida)
        {
            throw new InvalidOperationException("A tarefa já esta concluída ");
        }
        Status = StatusTarefa.Concluida;
        ConcluidoEm = DateTime.UtcNow;
    }
}
enum StatusTarefa { Pendente, EmAndamento, Concluida }
enum PrioridadeTarefa { Baixa, Media, Alta }
record CreateTarefaDto(string Titulo, string Descricao, PrioridadeTarefa Prioridade);
record CreateProjetoDto(string Nome);
record ProjetoResponseDto(int Id, string Nome, DateTime CriadoEm);