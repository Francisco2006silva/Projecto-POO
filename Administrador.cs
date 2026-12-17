using System;
using System.Collections.Generic;

namespace GestaoEspacosDesportivos
{
    public class Administrador : Utilizador
    {
        public Administrador(int id, string nome, string email, string password)
            : base(id, nome, email, password, "Administrador")
        {
        }

        public void GerirUtilizadores(IEnumerable<Utilizador> utilizadores)
        {
            foreach (Utilizador u in utilizadores) u.ConsultarPerfil();
        }

        public void GerirEspacos(IEnumerable<EspacoDesportivo> espacos)
        {
            foreach (EspacoDesportivo e in espacos)
            {
                Console.WriteLine($"#{e.Id} | {e.Nome} | {e.Tipo} | {e.Localizacao} | Lotação: {e.CapacidadeMaxima}");
                foreach (Equipamento eq in e.Equipamentos) Console.WriteLine($"    {eq}");
            }
        }

        public void ConfirmarReserva(Reserva reserva) => reserva.Confirmar();

        public void GerarRelatorios(Sistema sistema)
        {
            Console.WriteLine($"Utilizadores: {sistema.Utilizadores.Count}");
            Console.WriteLine($"Espaços: {sistema.Espacos.Count}");
            Console.WriteLine($"Reservas: {sistema.Reservas.Count}");
        }
    }
}