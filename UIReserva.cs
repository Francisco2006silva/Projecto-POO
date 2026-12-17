using System;
using System.Globalization;

namespace GestaoEspacosDesportivos
{
    public class UIReserva
    {
        private readonly Sistema sistema;

        public UIReserva(Sistema sistema) => this.sistema = sistema;

        public void CriarReserva(UtilizadorNormal utilizador)
        {
            EspacoDesportivo? espaco = Consola.Escolher(sistema.Espacos, e => $"{e.Nome} - {e.Tipo} ({e.Localizacao})");
            if (espaco == null) return;

            if (!DateTime.TryParseExact(Consola.Ler("Data (aaaa-mm-dd): "), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime data) || data < DateTime.Today
                || !TimeSpan.TryParse(Consola.Ler("Hora de início (hh:mm): "), CultureInfo.InvariantCulture, out TimeSpan inicio)
                || !TimeSpan.TryParse(Consola.Ler("Hora de fim (hh:mm): "), CultureInfo.InvariantCulture, out TimeSpan fim)
                || !Reserva.HorarioValido(inicio, fim))
            {
                Console.WriteLine("Data ou horário inválido.");
                return;
            }

            Reserva? nova = sistema.CriarReserva(utilizador, espaco, data, inicio, fim);
            Console.WriteLine(nova == null ? "Espaço indisponível nesse horário." : $"Reserva criada: {nova}");
        }
    }
}