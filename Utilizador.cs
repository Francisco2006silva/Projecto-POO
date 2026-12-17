using System;
using System.Security.Cryptography;

namespace GestaoEspacosDesportivos
{
    // Classe abstrata: não se criam Utilizadores diretamente,
    // apenas Administradores ou UtilizadoresNormais.
    public abstract class Utilizador
    {
        private string password;

        public int Id { get; private set; }
        public string Nome { get; set; }
        public string Email { get; private set; }
        public string Perfil { get; private set; }

        // Só para a Persistencia poder gravar a password
        internal string Password => password;

        protected Utilizador(int id, string nome, string email, string password, string perfil)
        {
            Id = id;
            Nome = nome;
            Email = email;
            this.password = Cifrar(password, RandomNumberGenerator.GetBytes(16));
            Perfil = perfil;
        }

        private static string Cifrar(string texto, byte[] sal) => Convert.ToBase64String(sal) + ":" +
            Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(texto, sal, 100_000, HashAlgorithmName.SHA256, 32));

        internal void RestaurarPassword(string cifrada) => password = cifrada;

        public void AlterarPerfil(string nome, string email, string novaPassword)
        {
            if (nome != "") Nome = nome;
            if (email != "") Email = email;
            if (novaPassword != "") password = Cifrar(novaPassword, RandomNumberGenerator.GetBytes(16));
        }

        public bool IniciarSessao(string email, string password)
        {
            return Email.Equals(email, StringComparison.OrdinalIgnoreCase)
                   && this.password == Cifrar(password, Convert.FromBase64String(this.password.Split(':')[0]));
        }

        public void ConsultarPerfil()
        {
            Console.WriteLine("\n--- O MEU PERFIL ---");
            Console.WriteLine($"ID: {Id}");
            Console.WriteLine($"Nome: {Nome}");
            Console.WriteLine($"Email: {Email}");
            Console.WriteLine($"Perfil: {Perfil}");
        }
    }
}