namespace M2K.Application.Features.Attendance;

public static class HumanHandoffReasons
{
    public static string Label(int code) => code switch
    {
        1 => "Dúvida sobre pedido em andamento",
        2 => "Agendamento, confirmação ou remarcação",
        3 => "Dúvidas sobre procedimentos ou preparo de exames",
        4 => "Pagamento, troco ou comprovante Pix",
        5 => "Solicitação de cancelamento",
        6 => "Outro assunto",
        _ => "Outro assunto"
    };

    public static string DigitsOnly(string? phone)
    {
        var digits = new string((phone ?? "").Where(char.IsDigit).ToArray());
        if (digits.Length is 10 or 11) digits = "55" + digits;
        return digits;
    }
}
