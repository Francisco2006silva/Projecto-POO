using System;
using System.Collections.Generic;
using System.Linq;

namespace GestaoEspacosDesportivos
{
    static class Consola
    {
        public static string Ler(string pergunta)
        {
            Console.Write(pergunta);
            string? texto = Console.ReadLine();
            if (texto == null) Environment.Exit(0); // fim do input
            return texto.Trim();
        }

        public static string LerObrigatorio(string pergunta)
        {
            string texto;
            do texto = Ler(pergunta); while (texto.Length == 0);
            return texto;
        }

        public static int LerNumero(string pergunta)
        {
            int n;
            while (!int.TryParse(Ler(pergunta), out n) || n < 0)
                Console.WriteLine("Introduza um número inteiro, 0 ou superior.");
            return n;
        }

        public static T? Escolher<T>(IEnumerable<T> itens, Func<T, string> texto) where T : class
        {
            List<T> lista = itens.ToList();
            if (lista.Count == 0)
            {
                Console.WriteLine("Não há nada para mostrar.");
                return null;
            }
            for (int i = 0; i < lista.Count; i++) Console.WriteLine($"[{i + 1}] {texto(lista[i])}");
            int n = LerNumero("Número (0 para voltar): ");
            return n >= 1 && n <= lista.Count ? lista[n - 1] : null;
        }
    }

    class Program
    {
        public static void Correr(Sistema sistema)
        {
            while (true)
            {
                sistema.AtualizarEstados();
                Console.WriteLine("\n=== GESTÃO DE ESPAÇOS DESPORTIVOS ===");
                Console.WriteLine("1. Registar\n2. Iniciar sessão\n0. Sair");
                switch (Consola.Ler("Opção: "))
                {
                    case "1": Registar(sistema); break;
                    case "2": Entrar(sistema); break;
                    case "0": return;
                    default: Console.WriteLine("Opção inválida."); break;
                }
            }
        }

        static void Registar(Sistema sistema)
        {
            string nome = Consola.LerObrigatorio("Nome: ");
            string email = Consola.LerObrigatorio("Email: ");
            string password = Consola.LerObrigatorio("Password: ");
            Console.WriteLine(sistema.AdicionarUtilizador(nome, email, password)
                ? "Utilizador registado." : "Já existe um utilizador com esse email.");
        }

        static void Entrar(Sistema sistema)
        {
            Utilizador? u = sistema.IniciarSessao(Consola.Ler("Email: "), Consola.Ler("Password: "));
            if (u is Administrador admin) MenuAdministrador(sistema, admin);
            else if (u is UtilizadorNormal normal) MenuUtilizador(sistema, normal);
            else Console.WriteLine("Email ou password errados.");
        }

        static void MenuUtilizador(Sistema sistema, UtilizadorNormal user)
        {
            UIReserva ui = new UIReserva(sistema);
            while (true)
            {
                Console.WriteLine($"\n--- MENU DE {user.Nome} ---");
                Console.WriteLine("1. Ver espaços\n2. Criar reserva\n3. As minhas reservas\n4. Cancelar reserva\n5. O meu perfil\n0. Terminar sessão");
                switch (Consola.Ler("Opção: "))
                {
                    case "1":
                        foreach (var e in sistema.Espacos)
                            Console.WriteLine($"{e.Nome} - {e.Tipo} ({e.Localizacao}), lotação {e.CapacidadeMaxima}");
                        if (sistema.Espacos.Count == 0) Console.WriteLine("Nenhum espaço registado.");
                        break;
                    case "2": ui.CriarReserva(user); break;
                    case "3":
                        user.ConsultarReservas().ForEach(Console.WriteLine);
                        if (user.ConsultarReservas().Count == 0) Console.WriteLine("Sem reservas.");
                        break;
                    case "4":
                        Reserva? r = Consola.Escolher(user.ConsultarReservas().Where(x => x.EstaAtiva), x => x.ToString());
                        if (r != null)
                        {
                            user.CancelarReserva(r);
                            sistema.Guardar();
                            Console.WriteLine("Reserva cancelada.");
                        }
                        break;
                    case "5": user.ConsultarPerfil(); break;
                    case "0": return;
                    default: Console.WriteLine("Opção inválida."); break;
                }
            }
        }

        static void MenuAdministrador(Sistema sistema, Administrador admin)
        {
            while (true)
            {
                Console.WriteLine("\n--- MENU ADMINISTRADOR ---");
                Console.WriteLine("1. Adicionar espaço\n2. Remover espaço\n3. Adicionar equipamento\n4. Listar espaços\n5. Confirmar reserva\n6. Listar utilizadores\n7. Relatório\n0. Terminar sessão");
                switch (Consola.Ler("Opção: "))
                {
                    case "1":
                        sistema.AdicionarEspaco(Consola.LerObrigatorio("Nome: "), Consola.LerObrigatorio("Tipo: "),
                            Consola.LerObrigatorio("Localização: "), Consola.LerNumero("Capacidade: "));
                        Console.WriteLine("Espaço adicionado.");
                        break;
                    case "2":
                        var remover = Consola.Escolher(sistema.Espacos, e => e.Nome);
                        if (remover != null)
                            Console.WriteLine(sistema.RemoverEspaco(remover) ? "Espaço removido." : "Tem reservas ativas.");
                        break;
                    case "3":
                        var espaco = Consola.Escolher(sistema.Espacos, e => e.Nome);
                        if (espaco != null)
                            sistema.AdicionarEquipamento(espaco, Consola.LerObrigatorio("Equipamento: "), Consola.LerNumero("Quantidade: "));
                        break;
                    case "4": admin.GerirEspacos(sistema.Espacos); break;
                    case "5":
                        var r = Consola.Escolher(sistema.Reservas.Where(x => x.Estado == EstadoReserva.Pendente), x => x.ToString());
                        if (r != null)
                        {
                            admin.ConfirmarReserva(r);
                            sistema.Guardar();
                            Console.WriteLine("Reserva confirmada.");
                        }
                        break;
                    case "6": admin.GerirUtilizadores(sistema.Utilizadores); break;
                    case "7": admin.GerarRelatorios(sistema); break;
                    case "0": return;
                    default: Console.WriteLine("Opção inválida."); break;
                }
            }
        }
    }
}