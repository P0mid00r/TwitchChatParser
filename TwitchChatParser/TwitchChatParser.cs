using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TwitchChatParser
{
    public class TwitchChatParser(string Name)
    {
        public string Url => $"https://www.twitch.tv/{Name.ToLower()}";

        //public async IAsyncEnumerable<User> GetUpdates()
        //{
        //    using var driver = new ChromeDriver();
        //    driver.Url = Url;
        //    await Task.Delay(10000);

        //    while (true)
        //    {
        //        var messages = driver.FindElements(
        //            By.CssSelector("div.chat-line__message[data-a-target='chat-line-message']")
        //        );

        //        foreach (var message in messages)
        //        {
        //            var userName = message
        //                .FindElement(By.CssSelector("span.chat-author__display-name"))
        //                .Text;

        //            var textFragments = message.FindElements(
        //                By.CssSelector("span.text-fragment[data-a-target='chat-message-text']")
        //            );

        //            var text = string.Join("", textFragments.Select(f => f.Text));
        //            var user = new User(userName, text);

        //            yield return user;
        //        }

        //        await Task.Delay(1000);
        //    }
        //}

        public async IAsyncEnumerable<ChatUser> GetUpdates(CancellationToken ctk = default)
        {
            var options = new ChromeOptions();
            options.AddArgument("--headless");

            using var driver = new ChromeDriver(options);
            driver.Url = Url;
            await Task.Delay(10000, ctk);

            var processedMessages = new HashSet<string>();

            while (!ctk.IsCancellationRequested)
            {
                IReadOnlyCollection<IWebElement> messageElements;
                IWebElement container;

                try
                {
                    container = driver.FindElement(
                        By.CssSelector("div[data-test-selector='chat-scrollable-area__message-container']")
                    );

                    messageElements = container.FindElements(
                        By.CssSelector("div.chat-line__message[data-a-target='chat-line-message']")
                    );
                }
                catch (Exception ex) when (ex is NoSuchElementException or StaleElementReferenceException)
                {
                    // Пересоздаем контейнер при следующей итерации
                    await Task.Delay(2000, ctk);
                    continue;
                }

                // Обрабатываем в обратном порядке (новые сообщения в конце)
                foreach (var message in messageElements.Reverse())
                {
                    string userName = "";
                    string messageText = "";
                    bool isStale = false;

                    try
                    {
                        // Извлекаем данные через JavaScript
                        userName = (string)((IJavaScriptExecutor)driver).ExecuteScript(
                            "return arguments[0].querySelector('.chat-author__display-name')?.innerText;",
                            message
                        )!;

                        messageText = (string)((IJavaScriptExecutor)driver).ExecuteScript(
                            @"const fragments = arguments[0].querySelectorAll('[data-a-target=""chat-message-text""]');
                      return Array.from(fragments).map(f => f.innerText).join('');",
                            message
                        )!;
                    }
                    catch (StaleElementReferenceException)
                    {
                        isStale = true;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Ошибка при извлечении данных: {ex.Message}");
                    }

                    if (isStale) continue;

                    // Используем уникальный ключ
                    var messageKey = $"{userName}|{messageText}";

                    if (!string.IsNullOrEmpty(userName) &&
                        !processedMessages.Contains(messageKey))
                    {
                        processedMessages.Add(messageKey);
                        yield return new ChatUser(userName, messageText);
                    }
                }

                await Task.Delay(500, ctk);
            }
        }
    }
}
