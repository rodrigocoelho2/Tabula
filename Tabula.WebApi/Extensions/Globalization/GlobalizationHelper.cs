using System.Globalization;
using Tabula.Library.Enums;
using Tabula.Library.Validation;

namespace Tabula.WebApi.Extensions.Globalization;

/// <summary>
/// Translates message keys and field identifiers into user-facing text.
/// </summary>
internal interface IGlobalizationHelper
{
    /// <summary>
    /// Translates a key.
    /// </summary>
    /// <param name="key">A <see cref="TranslationKeys"/> name or a field identifier.</param>
    /// <param name="arguments">Values for the message placeholders.</param>
    /// <returns>The translated text, or the key itself when there is no translation.</returns>
    Task<string> TranslateAsync(string key, params object[] arguments);

    /// <summary>
    /// Builds a validation error "{field label} {message}".
    /// </summary>
    /// <param name="field">The field identifier.</param>
    /// <param name="messageKey">The message key.</param>
    /// <param name="arguments">Values for the message placeholders.</param>
    /// <returns>The validation error.</returns>
    Task<ApiValidationError> ValidationErrorAsync(string field, string messageKey, params object[] arguments);
}

/// <summary>
/// The user-facing messages (European Portuguese). The app has one language, so the texts live in code rather than in a
/// translation table.
/// </summary>
internal sealed class GlobalizationHelper : IGlobalizationHelper
{
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-PT");

    private static readonly Dictionary<string, string> Translations = new(StringComparer.OrdinalIgnoreCase)
    {
        [nameof(TranslationKeys.ValidationProblems)] = "Alguns dos dados não são válidos.",
        [nameof(TranslationKeys.RequiredField)] = "é obrigatório.",
        [nameof(TranslationKeys.AlreadyExists)] = "'{0}' já existe.",
        [nameof(TranslationKeys.NoRecordsFound)] = "'{0}' não existe.",
        [nameof(TranslationKeys.UserNameInvalid)] = "tem de ter 3 a 32 letras, números, pontos, hífenes ou underscores.",
        [nameof(TranslationKeys.PasswordTooShort)] = "tem de ter pelo menos {0} caracteres.",
        [nameof(TranslationKeys.PasswordTooLong)] = "é demasiado longa.",
        [nameof(TranslationKeys.WrongCredentials)] = "Nome de utilizador ou palavra-passe errados.",
        [nameof(TranslationKeys.WrongCurrentPassword)] = "está errada.",
        [nameof(TranslationKeys.LastAdmin)] = "Não é possível apagar o último administrador.",
        [nameof(TranslationKeys.OutOfRange)] = "tem de estar entre {0} e {1}.",
        [nameof(TranslationKeys.TooLong)] = "pode ter no máximo {0} caracteres.",
        [nameof(TranslationKeys.AccentUnknown)] = "não é uma das cores.",
        [nameof(TranslationKeys.DiscordNotLinked)] = "Nenhuma conta aqui está ligada a essa conta do Discord. Entra com a palavra-passe e liga o Discord nas Definições.",
        [nameof(TranslationKeys.DiscordTaken)] = "Essa conta do Discord já está ligada a outra conta.",
        [nameof(TranslationKeys.DiscordInvalid)] = "não é uma conta do Discord.",
        [nameof(TranslationKeys.DiscordNeedsPassword)] = "O Discord é a única forma de entrar nesta conta. Define uma palavra-passe antes de o desligar.",
        [nameof(TranslationKeys.GameNotFound)] = "Esse jogo já não está na tua coleção.",
        [nameof(TranslationKeys.PlayerNotFound)] = "Esse jogador já não existe.",
        [nameof(TranslationKeys.PlayNotFound)] = "Essa partida já não existe.",
        [nameof(TranslationKeys.PlayNeedsPlayers)] = "Uma partida precisa de pelo menos um jogador.",
        [nameof(TranslationKeys.PlayerTwice)] = "O mesmo jogador aparece duas vezes.",
        [nameof(TranslationKeys.DayInFuture)] = "não pode ser um dia que ainda não chegou.",
        [nameof(TranslationKeys.SleeveSizeUnknown)] = "não é um dos tamanhos de carta.",
        [nameof(TranslationKeys.ScoreSheetUnknown)] = "não é uma das folhas de pontuação.",
        [nameof(TranslationKeys.ColorInvalid)] = "tem de ser uma cor #RRGGBB.",
        [nameof(TranslationKeys.RulebookInvalid)] = "O livro de regras tem de ser um PDF até {0} MB.",
        [nameof(TranslationKeys.RulebookMissing)] = "Este jogo ainda não tem livro de regras. Carrega o PDF primeiro.",
        [nameof(TranslationKeys.AiOff)] = "O assistente de regras está desligado: põe a chave do Gemini em TABULA_AI_API_KEY no .env.",
        [nameof(TranslationKeys.AiUnreachable)] = "O Gemini não respondeu ({0}). Tenta outra vez daqui a pouco.",
        [nameof(TranslationKeys.BggOff)] = "O BoardGameGeek está desligado: põe um token em BGG_TOKEN no .env.",
        [nameof(TranslationKeys.BggUnreachable)] = "O BoardGameGeek não respondeu ({0}). Tenta outra vez daqui a pouco, ou adiciona o jogo à mão.",
        [nameof(TranslationKeys.PlayerInUse)] = "Este jogador tem partidas registadas, por isso fica. Podes mudar-lhe o nome.",

        ["UserName"] = "Nome de utilizador",
        ["Password"] = "Palavra-passe",
        ["CurrentPassword"] = "Palavra-passe atual",
        ["NewPassword"] = "Nova palavra-passe",
        ["Identifier"] = "Conta",
        ["DiscordId"] = "Conta do Discord",
        ["Accent"] = "Cor",
        ["Query"] = "Pesquisa",
        ["Name"] = "Nome",
        ["Status"] = "Estado",
        ["Kind"] = "Tipo",
        ["Weight"] = "Peso",
        ["MinPlayers"] = "Mínimo de jogadores",
        ["MaxPlayers"] = "Máximo de jogadores",
        ["MinMinutes"] = "Duração mínima",
        ["MaxMinutes"] = "Duração máxima",
        ["Year"] = "Ano",
        ["Designer"] = "Autor",
        ["ScoreSheet"] = "Folha de pontuação",
        ["Color"] = "Cor",
        ["Notes"] = "Notas",
        ["ImageUrl"] = "Imagem",
        ["GameId"] = "Jogo",
        ["PlayerId"] = "Jogador",
        ["PlayId"] = "Partida",
        ["PlayedOn"] = "Dia",
        ["Minutes"] = "Duração",
        ["Metric"] = "Resultado",
        ["Seats"] = "Jogadores",
        ["Label"] = "Cartas",
        ["SizeKey"] = "Tamanho",
        ["Count"] = "Número de cartas",
        ["Sleeved"] = "Com sleeve",
        ["OnHand"] = "Sleeves na gaveta",
        ["PackSize"] = "Sleeves por pacote",
        ["Question"] = "Pergunta",
        ["Rulebook"] = "Livro de regras",
    };

    /// <inheritdoc />
    public Task<string> TranslateAsync(string key, params object[] arguments)
    {
        var text = Translations.TryGetValue(key, out var value) ? value : key;
        return Task.FromResult(arguments.Length == 0 ? text : string.Format(Portuguese, text, arguments));
    }

    /// <inheritdoc />
    public async Task<ApiValidationError> ValidationErrorAsync(string field, string messageKey, params object[] arguments)
    {
        var label = await TranslateAsync(field);
        var message = await TranslateAsync(messageKey, arguments);
        return new ApiValidationError(field, $"{label} {message}");
    }
}
