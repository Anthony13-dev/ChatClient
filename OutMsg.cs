namespace ChatClient;

public record OutMsg(int Id, int FromUserId, int ToUserId, string Body, DateTimeOffset SentAt, string? StreamId);
