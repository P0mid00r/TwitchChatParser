using System.Threading.Tasks;

namespace TwitchChatParser
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            await using var stream = new StreamWriter("bd.txt");
            var names = new string[] { "T2x2", "enzzai", "ravshann", "ct0m", "StRoGo", "ya_keka", "leva2k" };

            Parallel.ForEach(names, async (name) => 
            {
                var twitchChatParser = new TwitchChatParser(name);
                await foreach (var user in twitchChatParser.GetUpdates())
                {
                    await stream.WriteLineAsync(user.NickName + ": " + user.MessageText);
                    Print(user);
                }
            });

            Console.ReadKey();
        }

        static void Print(ChatUser user)
        {
            var rand = new Random();
            Console.ForegroundColor = (ConsoleColor)rand.Next(1, 15);
            Console.Write(user.NickName + ": ");
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine(user.MessageText);
        }
    }
}
