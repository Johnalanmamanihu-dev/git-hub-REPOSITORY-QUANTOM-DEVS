using System;
using System.Globalization;
using System.Linq;
using System.Net.Mail;
using System.Windows.Forms;

namespace RefugioGamaliel.Utilidades;

/// <summary>
/// Reglas y filtros compartidos para evitar entradas inválidas en formularios y servicios.
/// </summary>
public static class Validacion
{
    public const decimal MaxKg = 99999999.99m;

    public static bool EsSoloLetrasYEspacios(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        foreach (char c in texto.Trim())
        {
            if (!char.IsLetter(c) && c != ' ')
                return false;
        }
        return true;
    }

    public static bool ContieneLetras(string? texto)
        => !string.IsNullOrWhiteSpace(texto) && texto.Any(char.IsLetter);

    public static bool EsCorreoValido(string? correo)
    {
        if (string.IsNullOrWhiteSpace(correo))
            return false;

        string limpio = correo.Trim();
        if (limpio.Length > 100 || limpio.Any(char.IsWhiteSpace))
            return false;

        return MailAddress.TryCreate(limpio, out var addr)
            && string.Equals(addr.Address, limpio, StringComparison.Ordinal)
            && addr.Host.Contains('.')
            && !addr.Host.StartsWith('.')
            && !addr.Host.EndsWith('.');
    }

    public static bool TryLeerDecimalPositivo(string? texto, out decimal valor, bool permitirCero = false, decimal maximo = MaxKg)
    {
        valor = 0;
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        string normalizado = texto.Trim().Replace(',', '.');
        if (!decimal.TryParse(normalizado, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out valor))
            return false;

        return (permitirCero ? valor >= 0m : valor > 0m) && valor <= maximo;
    }

    /// <summary>
    /// Impide escribir o pegar números y símbolos en campos que solo aceptan letras y espacios.
    /// </summary>
    public static void ConfigurarSoloLetrasYEspacios(TextBox textBox, int maxLength, Func<bool>? activo = null)
    {
        textBox.MaxLength = maxLength;
        bool limpiando = false;

        textBox.KeyPress += (s, e) =>
        {
            if (activo != null && !activo())
                return;

            if (!char.IsControl(e.KeyChar) && !char.IsLetter(e.KeyChar) && e.KeyChar != ' ')
                e.Handled = true;
        };

        textBox.TextChanged += (s, e) =>
        {
            if (limpiando || (activo != null && !activo()))
                return;

            limpiando = true;
            try
            {
                LimpiarNoLetras(textBox);
            }
            finally
            {
                limpiando = false;
            }
        };
    }

    public static void LimpiarNoLetras(TextBox textBox)
    {
        string original = textBox.Text;
        if (string.IsNullOrEmpty(original))
            return;

        int pos = textBox.SelectionStart;
        var chars = new char[original.Length];
        int count = 0;
        int nuevoPos = 0;

        for (int i = 0; i < original.Length; i++)
        {
            char c = original[i];
            if (char.IsLetter(c) || c == ' ')
            {
                chars[count++] = c;
                if (i < pos)
                    nuevoPos++;
            }
        }

        if (count == original.Length)
            return;

        textBox.Text = new string(chars, 0, count);
        textBox.SelectionStart = Math.Min(nuevoPos, textBox.TextLength);
    }

    /// <summary>
    /// Permite únicamente dígitos y un único separador decimal ('.' o ',') en campos numéricos de peso.
    /// </summary>
    public static void ConfigurarDecimalPositivo(TextBox textBox, int maxLength = 11)
    {
        textBox.MaxLength = maxLength;
        bool limpiando = false;

        textBox.KeyPress += (s, e) =>
        {
            if (char.IsControl(e.KeyChar) || char.IsDigit(e.KeyChar))
                return;

            if (e.KeyChar == '.' || e.KeyChar == ',')
            {
                string texto = textBox.Text;
                string seleccion = textBox.SelectedText;
                string restante = string.IsNullOrEmpty(seleccion)
                    ? texto
                    : texto.Remove(textBox.SelectionStart, textBox.SelectionLength);

                if (!restante.Contains('.') && !restante.Contains(','))
                    return;
            }

            e.Handled = true;
        };

        textBox.TextChanged += (s, e) =>
        {
            if (limpiando)
                return;

            string original = textBox.Text;
            if (string.IsNullOrEmpty(original))
                return;

            int pos = textBox.SelectionStart;
            var chars = new char[original.Length];
            int count = 0;
            int nuevoPos = 0;
            bool tieneSeparador = false;

            for (int i = 0; i < original.Length; i++)
            {
                char c = original[i];
                bool valido = char.IsDigit(c);
                if (!valido && (c == '.' || c == ',') && !tieneSeparador)
                {
                    valido = true;
                    tieneSeparador = true;
                }

                if (valido)
                {
                    chars[count++] = c;
                    if (i < pos)
                        nuevoPos++;
                }
            }

            if (count == original.Length)
                return;

            limpiando = true;
            try
            {
                textBox.Text = new string(chars, 0, count);
                textBox.SelectionStart = Math.Min(nuevoPos, textBox.TextLength);
            }
            finally
            {
                limpiando = false;
            }
        };
    }

    /// <summary>
    /// Impide caracteres no enteros (como '-' o '.') en controles NumericUpDown sin decimales.
    /// </summary>
    public static void ConfigurarSoloEnteros(NumericUpDown nud)
    {
        nud.KeyPress += (s, e) =>
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        };
    }
}
