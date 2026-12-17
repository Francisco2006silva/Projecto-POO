using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace GestaoEspacosDesportivos
{
    // As classes do domínio têm campos privados e Utilizador é abstrata,
    // por isso o JSON usa estes registos simples.
    public record UtilizadorDados(int Id, string Nome, string Email, string Password, bool Admin);
    public record EquipamentoDados(int Id, string Nome, int Quantidade, string Estado);
    public record EspacoDados(int Id, string Nome, string Tipo, string Localizacao, int Capacidade, bool Disponivel, List<EquipamentoDados> Equipamentos);
    public record ReservaDados(int Id, int UtilizadorId, int EspacoId, DateTime Data, TimeSpan Inicio, TimeSpan Fim, EstadoReserva Estado);
    public record Dados(List<UtilizadorDados> Utilizadores, List<EspacoDados> Espacos, List<ReservaDados> Reservas);

    public class Persistencia
    {
        private const string Caminho = "dados.json";

        public void Guardar(List<Utilizador> utilizadores, List<EspacoDesportivo> espacos, List<Reserva> reservas)
        {
            var dados = new Dados(
                utilizadores.Select(u => new UtilizadorDados(u.Id, u.Nome, u.Email, u.Password, u is Administrador)).ToList(),
                espacos.Select(e => new EspacoDados(e.Id, e.Nome, e.Tipo, e.Localizacao, e.CapacidadeMaxima, e.Disponivel,
                    e.Equipamentos.Select(q => new EquipamentoDados(q.Id, q.Nome, q.QuantidadeDisponivel, q.Estado)).ToList())).ToList(),
                reservas.Select(r => new ReservaDados(r.Id, r.Utilizador.Id, r.Espaco.Id, r.Data, r.HoraInicio, r.HoraFim, r.Estado)).ToList());

            File.WriteAllText(Caminho, JsonSerializer.Serialize(dados, new JsonSerializerOptions { WriteIndented = true }));
        }

        public (List<Utilizador>, List<EspacoDesportivo>, List<Reserva>) Carregar()
        {
            var utilizadores = new List<Utilizador>();
            var espacos = new List<EspacoDesportivo>();
            var reservas = new List<Reserva>();
            if (!File.Exists(Caminho)) return (utilizadores, espacos, reservas);

            Dados dados = JsonSerializer.Deserialize<Dados>(File.ReadAllText(Caminho))!;

            foreach (var u in dados.Utilizadores)
            {
                utilizadores.Add(u.Admin
                    ? new Administrador(u.Id, u.Nome, u.Email, u.Password)
                    : new UtilizadorNormal(u.Id, u.Nome, u.Email, u.Password));
                utilizadores[^1].RestaurarPassword(u.Password);
            }

            foreach (var e in dados.Espacos)
            {
                var espaco = new EspacoDesportivo(e.Id, e.Nome, e.Tipo, e.Localizacao, e.Capacidade);
                foreach (var q in e.Equipamentos)
                    {
                    var eq = new Equipamento(q.Id, q.Nome, q.Quantidade);
                    eq.AtualizarEstado(q.Estado);
                    espaco.AdicionarEquipamento(eq);
                }
                espaco.AtualizarDisponibilidade(e.Disponivel);
                espacos.Add(espaco);
            }

            foreach (var r in dados.Reservas)
            {
                var u = utilizadores.OfType<UtilizadorNormal>().First(x => x.Id == r.UtilizadorId);
                var e = espacos.First(x => x.Id == r.EspacoId);
                var reserva = new Reserva(u, e, r.Data, r.Inicio, r.Fim);
                reserva.Restaurar(r.Id, r.Estado);
                u.AssociarReserva(reserva);
                e.AdicionarReserva(reserva);
                reservas.Add(reserva);
            }
            return (utilizadores, espacos, reservas);
        }
    }
}