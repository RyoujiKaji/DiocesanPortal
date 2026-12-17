namespace NotificationService.Services
{
    public static class EmailTemplates
    {
        public const string RegistrationCreated = "registration-created";
        public const string RegistrationStatus = "registration-status";
        public const string RewardCreated = "reward-created";
        public const string RewardStatus = "reward-status";
        public const string Reminder = "reminder";

        public static (string Subject, string Body) Render(string templateCode,
            string recipientName,
            string? eventTitle = null,
            DateTimeOffset? eventStartAt = null,
            string? status = null,
            string? rewardTitle = null,
            int? costPoints = null)
        {
            var startText = eventStartAt.HasValue ? eventStartAt.Value.ToString("dd.MM.yyyy HH:mm") : "—";

            return templateCode switch
            {
                RegistrationCreated => RegistrationCreatedEmail(recipientName!, eventTitle!, startText),
                RegistrationStatus => RegistrationStatusEmail(recipientName!, eventTitle!, status!),
                RewardCreated => RewardCreatedEmail(recipientName!, rewardTitle!, costPoints),
                RewardStatus => RewardStatusEmail(recipientName!, rewardTitle!, status!),
                Reminder => ReminderEmail(recipientName!, eventTitle!, startText),
                _ => ("Епархиальный портал", $"Здравствуйте, {recipientName}!")
            };
        }

        private static (string Subject, string Body) RegistrationCreatedEmail(string recipientName, string eventTitle, string startText)
        {
            var subject = $"Регистрация на событие «{eventTitle}»";
            var body = $$"""
                Здравствуйте, {{recipientName}}!

                Вы зарегистрированы на событие «{{eventTitle}}».
                Начало: {{startText}}.

                С уважением,
                Епархиальный портал
                """;
            return (subject, body);
        }

        private static (string Subject, string Body) RegistrationStatusEmail(string recipientName, string eventTitle, string status)
        {
            var subject = $"Изменение статуса заявки на событие «{eventTitle}»";
            var body = $$"""
                Здравствуйте, {{recipientName}}!

                Статус вашей заявки на событие «{{eventTitle}}» изменён на: {{status}}.

                С уважением,
                Епархиальный портал
                """;
            return (subject, body);
        }

        private static (string Subject, string Body) RewardCreatedEmail(string recipientName, string rewardTitle, int? costPoints)
        {
            var subject = $"Заявка на награду «{rewardTitle}»";
            var body = $$"""
                Здравствуйте, {{recipientName}}!

                Вы подали заявку на награду «{{rewardTitle}}» ({{costPoints}} баллов). Заявка принята в обработку.

                С уважением,
                Епархиальный портал
                """;
            return (subject, body);
        }

        private static (string Subject, string Body) RewardStatusEmail(string recipientName, string rewardTitle, string status)
        {
            var subject = $"Статус заявки на награду «{rewardTitle}»";
            var body = $$"""
                Здравствуйте, {{recipientName}}!

                Статус вашей заявки на награду «{{rewardTitle}}» изменён на: {{status}}.

                С уважением,
                Епархиальный портал
                """;
            return (subject, body);
        }

        private static (string Subject, string Body) ReminderEmail(string recipientName, string eventTitle, string startText)
        {
            var subject = $"Напоминание о событии «{eventTitle}»";
            var body = $$"""
                Здравствуйте, {{recipientName}}!

                Напоминаем, что через примерно 24 часа начинается событие «{{eventTitle}}»
                ({{startText}}).

                С уважением,
                Епархиальный портал
                """;
            return (subject, body);
        }
    }
}
