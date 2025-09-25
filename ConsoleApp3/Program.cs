using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace MillionaireOnWindowsillBot
{
    public class Program
    {
        static ITelegramBotClient bot = new TelegramBotClient("8225593746:AAFFDs4OqTxaG8VI97FQAMjc5fZoT6t8mns");

        static List<Question> questions = new()
 {
 new Question(
 "Что нужно посадить, чтобы выросли деньги?",
 new[] { "Монетку", "Купюру", "Базилик", "Золотую карту банка" },
 2
 ),
 new Question(
 "Чем лучше поливать деньги?",
 new[] { "Водой", "Дождём из акций", "Слёзами налоговой", "Базиликовым соусом" },
 3
 ),
 new Question(
 "Что вы точно получите на подоконнике?",
 new[] { "Криптовалюту", "Миллионы долларов", "Собственный банк", "Базилик" },
 3
 )
 };

        static Dictionary<long, int> userProgress = new();

        public static async Task Main()
        {
            using var cts = new CancellationTokenSource();

            var receiverOptions = new ReceiverOptions
            {
                AllowedUpdates = Array.Empty<UpdateType>()
            };

            bot.StartReceiving(
            HandleUpdateAsync,
            HandleErrorAsync,
            receiverOptions,
            cancellationToken: cts.Token
            );

            try
            {
                var me = await bot.GetMe(cancellationToken: cts.Token);
                Console.WriteLine($"Бот @{me.Username} запущен! Нажмите Enter для выхода...");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Не удалось получить информацию о боте: {ex.Message}");
            }

            Console.ReadLine();
            cts.Cancel();
        }

        static async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            if (update.Message is { } message && message.Text is string text)
            {
                var chatId = message.Chat.Id;

                if (text.Equals("/start", StringComparison.OrdinalIgnoreCase))
                {
                    userProgress[chatId] = 0;

                    await botClient.SendMessage(
                    chatId: chatId,
                    text: "Добро пожаловать в «Кто хочет стать миллионером на подоконнике?» \n" +
                    "Тут мы пытаемся выращивать деньги, но всё равно выходит базилик ",
                    cancellationToken: cancellationToken
                    );

                    await AskQuestion(chatId, cancellationToken);
                }
            }
            else if (update.CallbackQuery is { } callback)
            {
                var chatId = callback.Message!.Chat.Id;
                var data = callback.Data ?? "";

                if (userProgress.ContainsKey(chatId))
                {
                    int progress = userProgress[chatId];
                    var question = questions[progress];

                    if (int.TryParse(data, out int choice))
                    {
                        if (choice == question.CorrectIndex)
                        {
                            userProgress[chatId]++;

                            if (userProgress[chatId] < questions.Count)
                            {
                                await botClient.EditMessageText(
                                chatId: chatId,
                                messageId: callback.Message.Id,
                                text: $"Правильно! Но вырос базилик \n\nСледующий вопрос:",
                                cancellationToken: cancellationToken
                                );

                                await AskQuestion(chatId, cancellationToken);
                            }
                            else
                            {
                                await botClient.EditMessageText(
                                chatId: chatId,
                                messageId: callback.Message.Id,
                                text: "Поздравляем! Вы прошли все вопросы!\n\n" +
                                "И стали миллионером... базилика!:)🌱",
                                cancellationToken: cancellationToken
                                );
                                userProgress[chatId] = 0;
                            }
                        }
                        else
                        {
                            await botClient.EditMessageText(
                            chatId: chatId,
                            messageId: callback.Message.Id,
                            text: "Увы, неверно Но на подоконнике всё равно вырос базилик \n\nПопробуем снова? /start",
                            cancellationToken: cancellationToken
                            );
                            userProgress[chatId] = 0;
                        }
                    }
                }

                
                await botClient.AnswerCallbackQuery(callback.Id, cancellationToken: cancellationToken);
            }
        }

        static async Task AskQuestion(long chatId, CancellationToken cancellationToken)
        {
            int progress = userProgress[chatId];
            var q = questions[progress];

            var buttons = new List<InlineKeyboardButton[]>();
            for (int i = 0; i < q.Options.Length; i++)
            {
                buttons.Add(new[]
                {
 InlineKeyboardButton.WithCallbackData(q.Options[i], i.ToString())
 });
            }

            var keyboard = new InlineKeyboardMarkup(buttons);

            await bot.SendMessage(
            chatId: chatId,
            text: $"Вопрос №{progress + 1}:\n{q.Text}",
            replyMarkup: keyboard,
            cancellationToken: cancellationToken
            );
        }

        static Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
        {
            Console.WriteLine($"Ошибка: {exception.Message}");
            return Task.CompletedTask;
        }
    }

    public record Question(string Text, string[] Options, int CorrectIndex);
}