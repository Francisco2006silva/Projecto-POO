using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace GestaoEspacosDesportivos
{
    // Guarda os dados em memória e grava-os depois de cada alteração
    public class Sistema
    {
        private readonly Persistencia persistencia = new Persistencia();
        private readonly List<Utilizador> utilizadores;
        private readonly List<EspacoDesportivo> espacos;
        private readonly List<Reserva> reservas;

        public IReadOnlyList<Utilizador> Utilizadores => utilizadores;
        public IReadOnlyList<EspacoDesportivo> Espacos => espacos;
        public IReadOnlyList<Reserva> Reservas => reservas;

        public Sistema()
        {
            try { (utilizadores, espacos, reservas) = persistencia.Carregar(); }
            catch (Exception ex)
            {
                // Ficheiro corrompido: guarda uma cópia e começa vazio
                Console.WriteLine($"Erro ao ler os dados: {ex.Message}");
                File.Copy("dados.json", "dados.corrompido.json", true);
                (utilizadores, espacos, reservas) = (new(), new(), new());
            }
        }

        public void Guardar() => persistencia.Guardar(utilizadores, espacos, reservas);

        public bool AdicionarUtilizador(string nome, string email, string password)
        {
            if (utilizadores.Any(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase)))
                return false;
            int id = utilizadores.Select(u => u.Id).DefaultIfEmpty().Max() + 1;
            utilizadores.Add(utilizadores.Count == 0 // o primeiro é o administrador
                ? new Administrador(id, nome, email, password)
                : new UtilizadorNormal(id, nome, email, password));
            Guardar();
            return true;
        }

        public Utilizador? IniciarSessao(string email, string password) =>
            utilizadores.FirstOrDefault(u => u.IniciarSessao(email, password));

        public void AdicionarEspaco(string nome, string tipo, string local, int capacidade)
        {
            int id = espacos.Select(e => e.Id).DefaultIfEmpty().Max() + 1;
            espacos.Add(new EspacoDesportivo(id, nome, tipo, local, capacidade));
            Guardar();
        }

        public bool RemoverEspaco(EspacoDesportivo espaco)
        {
            if (espaco.Reservas.Any(r => r.EstaAtiva)) return false;
            espacos.Remove(espaco);
            reservas.RemoveAll(r => r.Espaco == espaco);
            foreach (var u in utilizadores.OfType<UtilizadorNormal>()) u.RemoverReservasDoEspaco(espaco);
            Guardar();
            return true;
        }

        public void AdicionarEquipamento(EspacoDesportivo espaco, string nome, int quantidade)
        {
            int id = espacos.SelectMany(e => e.Equipamentos).Select(e => e.Id).DefaultIfEmpty().Max() + 1;
            espaco.AdicionarEquipamento(new Equipamento(id, nome, quantidade));
            Guardar();
        }

        // Pendentes cuja hora passou expiram; confirmadas que terminaram são concluídas
        public void AtualizarEstados()
        {
            foreach (var r in reservas)
            {
                if (r.Estado == EstadoReserva.Pendente && r.Data + r.HoraInicio <= DateTime.Now) r.Expirar();
                else if (r.Estado == EstadoReserva.Confirmada && r.Data + r.HoraFim <= DateTime.Now) r.Concluir();
            }
            Guardar();
        }

        public bool AlterarReserva(Reserva r, DateTime data, TimeSpan inicio, TimeSpan fim)
        {
            if (!r.EstaAtiva || data + inicio <= DateTime.Now || !r.Espaco.VerificarDisponibilidade(data, inicio, fim, r))
                return false;
            r.Reagendar(data, inicio, fim);
            Guardar();
            return true;
        }

        public Reserva? CriarReserva(UtilizadorNormal u, EspacoDesportivo e, DateTime data, TimeSpan inicio, TimeSpan fim)
        {
            if (data + inicio <= DateTime.Now) return null;
            Reserva? nova = u.CriarReserva(e, data, inicio, fim);
            if (nova != null)
            {
                reservas.Add(nova);
                Guardar();
            }
            return nova;
        }
    }
}