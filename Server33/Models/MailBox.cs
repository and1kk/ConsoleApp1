namespace Server33.Models
{
    public class MailBox
    {
        public string Name { get; set; } = string.Empty;
        public List<string> Messages { get; set; } = new List<string>();
    }
}
