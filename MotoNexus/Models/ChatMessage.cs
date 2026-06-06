namespace MotoNexus.Models
{
    public class ChatMessage
    {
        public int Id { get; set; }
        public int ConversationId { get; set; }
        public string SenderId { get; set; } // ApplicationUserId
        public string? ReceiverId { get; set; }
        public string? SessionId { get; set; }
        public string Content { get; set; } // Text or File Path
        public MessageType Type { get; set; } // Text, Image, Voice
        public DateTime SentAt { get; set; } = DateTime.Now;
        public string Role { get; set; }
        public bool IsRead { get; set; } = false;
        public bool IsDeletedForSender { get; set; } 
        public bool IsDeletedForReceiver { get; set; }
    }

    public enum MessageType { Text, Image, VoiceNote, Document }
}