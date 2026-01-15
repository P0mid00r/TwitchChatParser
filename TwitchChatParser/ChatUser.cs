using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TwitchChatParser
{
    public record class ChatUser(
        string NickName, 
        string MessageText
    );
}
