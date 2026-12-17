using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace GestaoEspacosDesportivos;

public static class Web
{
    public static void Main(string[] args)
    {
        var sistema = new Sistema();
        if (args.Contains("consola")) { Program.Correr(sistema); return; }

        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(o => o.Cookie.SameSite = SameSiteMode.Strict);
        var app = builder.Build();
        app.UseDefaultFiles();
        app.UseStaticFiles();
        app.UseAuthentication();
        var tranca = new object();

        Utilizador? Atual(HttpContext c) =>
            sistema.Utilizadores.FirstOrDefault(u => u.Id.ToString() == c.User.FindFirstValue("id"));

        app.MapGet("/api/dados", (HttpContext c) =>
        {
            lock (tranca)
            {
                sistema.AtualizarEstados();
                var eu = Atual(c);
                return Results.Json(new
                {
                    eu = eu == null ? null : new { eu.Id, eu.Nome, eu.Email, eu.Perfil },
                    espacos = sistema.Espacos.Select(e => new { e.Id, e.Nome, e.Tipo, e.Localizacao, e.CapacidadeMaxima, e.Disponivel }),
                    equipamentos = sistema.Espacos.SelectMany(e => e.Equipamentos.Select(q =>
                        new { q.Id, q.Nome, Espaco = e.Nome, Quantidade = q.QuantidadeDisponivel, q.Estado })),
                    reservas = sistema.Reservas.Where(r => eu is Administrador || r.Utilizador == eu).Select(Linha)
                });
            }
        });

        app.MapPost("/api/{acao}", async (string acao, Dictionary<string, string> f, HttpContext c) =>
        {
            try
            {
                if (acao == "entrar")
                {
                    var u = sistema.IniciarSessao(V(f, "email"), V(f, "password")) ?? throw new ArgumentException("Login inválido.");
                    var id = new ClaimsIdentity([new Claim("id", u.Id.ToString())], "cookie");
                    await c.SignInAsync(new ClaimsPrincipal(id));
                    return Ok($"Sessão iniciada como {u.Perfil}.");
                }
                if (acao == "sair") { await c.SignOutAsync(); return Ok("Sessão terminada."); }
                lock (tranca) return Executar(sistema, acao, f, Atual(c));
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
            {
                return Results.Json(new { mensagem = ex.Message }, statusCode: 400);
            }
        });
        app.Run();
    }

    static IResult Ok(string m) => Results.Json(new { mensagem = m });
    static string V(Dictionary<string, string> f, string k) => f.GetValueOrDefault(k, "").Trim();
    static int N(Dictionary<string, string> f, string k) => int.TryParse(V(f, k), out int n) && n >= 0
        ? n : throw new ArgumentException($"Valor inválido em {k}.");
    static DateTime Dia(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    static TimeSpan Hora(string s) => TimeSpan.Parse(s, CultureInfo.InvariantCulture);
    static object Linha(Reserva r) => new
    {
        r.Id, Espaco = r.Espaco.Nome, Utilizador = r.Utilizador.Nome, Data = r.Data.ToString("yyyy-MM-dd"),
        Inicio = r.HoraInicio.ToString(@"hh\:mm"), Fim = r.HoraFim.ToString(@"hh\:mm"), Estado = r.Estado.ToString()
    };

    static IResult Executar(Sistema s, string acao, Dictionary<string, string> f, Utilizador? eu)
    {
        if (acao == "registar")
        {
            if (V(f, "nome") == "" || !V(f, "email").Contains('@') || V(f, "password") == "")
                throw new ArgumentException("Preencha nome, email válido e password.");
            return Ok(s.AdicionarUtilizador(V(f, "nome"), V(f, "email"), V(f, "password"))
                ? "Utilizador registado." : "Esse email já existe.");
        }
        if (acao == "verificar")
        {
            var (d, i, fim) = (Dia(V(f, "data")), Hora(V(f, "horaInicio")), Hora(V(f, "horaFim")));
            return Results.Json(new { mensagem = "Consulta efetuada.", tabelas = new Dictionary<string, object> {
                ["Disponibilidade"] = s.Espacos.Select(e => new { e.Id, e.Nome, Livre = e.VerificarDisponibilidade(d, i, fim) ? "Sim" : "Não" }) } });
        }
        if (eu == null) throw new ArgumentException("Tem de iniciar sessão.");

        EspacoDesportivo Espaco(string k) => s.Espacos.FirstOrDefault(e => e.Id.ToString() == V(f, k)
            || e.Nome.Equals(V(f, k), StringComparison.OrdinalIgnoreCase)) ?? throw new ArgumentException("Espaço inexistente.");
        Reserva MinhaReserva() => s.Reservas.FirstOrDefault(r => r.Id == N(f, "idReserva") && (eu is Administrador || r.Utilizador == eu))
            ?? throw new ArgumentException("Reserva inexistente.");

        switch (acao)
        {
            case "alterarPerfil":
                if (s.Utilizadores.Any(u => u != eu && u.Email.Equals(V(f, "email"), StringComparison.OrdinalIgnoreCase)))
                    throw new ArgumentException("Esse email já existe.");
                eu.AlterarPerfil(V(f, "nome"), V(f, "email"), V(f, "password"));
                s.Guardar(); return Ok("Perfil atualizado.");
            case "criarReserva":
                if (eu is not UtilizadorNormal un) throw new ArgumentException("Use uma conta de utilizador normal.");
                var nova = s.CriarReserva(un, Espaco("espaco"), Dia(V(f, "data")), Hora(V(f, "horaInicio")), Hora(V(f, "horaFim")));
                return Ok(nova == null ? "Conflito de horários ou data passada." : $"Reserva {nova.Id} criada.");
            case "alterarReserva":
                return Ok(s.AlterarReserva(MinhaReserva(), Dia(V(f, "data")), Hora(V(f, "horaInicio")), Hora(V(f, "horaFim")))
                    ? "Reserva alterada." : "Não foi possível: estado, data ou conflito.");
            case "cancelarReserva":
                var rc = MinhaReserva(); rc.Cancelar(); s.Guardar(); return Ok($"Estado: {rc.Estado}.");
        }

        if (eu is not Administrador admin) throw new ArgumentException("Apenas para administradores.");
        switch (acao)
        {
            case "confirmarReserva":
                var r = MinhaReserva(); admin.ConfirmarReserva(r); s.Guardar(); return Ok($"Estado: {r.Estado}.");
            case "adicionarEspaco":
                if (V(f, "nomeEspaco") == "") throw new ArgumentException("Indique o nome.");
                s.AdicionarEspaco(V(f, "nomeEspaco"), V(f, "tipo"), V(f, "localizacao"), N(f, "capacidadeMaxima"));
                return Ok("Espaço adicionado.");
            case "alterarEspaco":
                var e = Espaco("idEspaco");
                e.Alterar(V(f, "nomeEspaco"), V(f, "tipo"), V(f, "localizacao"), V(f, "capacidadeMaxima") == "" ? 0 : N(f, "capacidadeMaxima"));
                e.AtualizarDisponibilidade(V(f, "disponivel") == "true");
                s.Guardar(); return Ok("Espaço alterado.");
            case "removerEspaco":
                return Ok(s.RemoverEspaco(Espaco("idEspaco")) ? "Espaço removido." : "Tem reservas ativas.");
            case "registarEquipamento":
                s.AdicionarEquipamento(Espaco("idEspaco"), V(f, "nomeEquipamento"), N(f, "quantidadeDisponivel"));
                return Ok("Equipamento registado.");
            case "atualizarEquipamento":
                var q = s.Espacos.SelectMany(x => x.Equipamentos).FirstOrDefault(x => x.Id == N(f, "idEquipamento"))
                    ?? throw new ArgumentException("Equipamento inexistente.");
                q.AtualizarQuantidade(N(f, "quantidadeDisponivel")); q.AtualizarEstado(V(f, "estado"));
                s.Guardar(); return Ok("Equipamento atualizado.");
            case "gerarRelatorio" or "consultarEstatisticas":
                var de = V(f, "dataInicio") == "" ? DateTime.Today.AddDays(-30) : Dia(V(f, "dataInicio"));
                var ate = V(f, "dataFim") == "" ? DateTime.Today.AddDays(30) : Dia(V(f, "dataFim"));
                if (ate < de) throw new ArgumentException("Período inválido.");
                var alvo = V(f, "espacoFiltro") == "" ? s.Espacos.ToList() : [Espaco("espacoFiltro")];
                var lista = s.Reservas.Where(x => x.Data >= de && x.Data <= ate && alvo.Contains(x.Espaco)).ToList();
                // Ocupação: horas confirmadas ou concluídas sobre 14 horas por dia (08h-22h)
                double Taxa(IEnumerable<Reserva> l, int n) => n == 0 ? 0 : Math.Round(100 * l
                    .Where(x => x.Estado is EstadoReserva.Confirmada or EstadoReserva.Concluida)
                    .Sum(x => (x.HoraFim - x.HoraInicio).TotalHours) / (14.0 * n * ((ate - de).Days + 1)), 2);
                return Results.Json(new { mensagem = "Relatório gerado.", total = lista.Count, ocupacao = Taxa(lista, alvo.Count),
                    tabelas = new Dictionary<string, object> {
                        ["Espaços mais utilizados"] = alvo.Select(x => new { x.Nome,
                                Reservas = lista.Count(y => y.Espaco == x), Ocupacao = Taxa(lista.Where(y => y.Espaco == x), 1) + "%",
                                Grafico = new string('█', Math.Min(30, lista.Count(y => y.Espaco == x))) })
                            .OrderByDescending(x => x.Reservas),
                        ["Reservas no período"] = lista.Select(Linha) } });
        }
        throw new ArgumentException("Ação desconhecida.");
    }
}