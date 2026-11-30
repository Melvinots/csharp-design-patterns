
namespace Builder.Models
{
    public class EmailAttachment
    {
        public string FileName { get; }
        public long SizeBytes { get; }

        public EmailAttachment(string fileName, long sizeBytes)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                throw new ArgumentException("File name cannot be empty.", nameof(fileName));

            if (sizeBytes < 0)
                throw new ArgumentOutOfRangeException(nameof(sizeBytes), "File size cannot be negative.");

            FileName = fileName;
            SizeBytes = sizeBytes;
        }
    }
}
