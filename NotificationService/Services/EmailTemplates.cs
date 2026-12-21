namespace NotificationService.Services
{
    public static class EmailTemplates
    {
        public const string RegistrationCreated = "registration-created";
        public const string RegistrationStatus = "registration-status";
        public const string RewardCreated = "reward-created";
        public const string RewardStatus = "reward-status";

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
                RegistrationCreated => RegistrationCreatedEmail(recipientName!, eventTitle!, startText, status),
                RegistrationStatus => RegistrationStatusEmail(recipientName!, eventTitle!, status!),
                RewardCreated => RewardCreatedEmail(recipientName!, rewardTitle!, costPoints),
                RewardStatus => RewardStatusEmail(recipientName!, rewardTitle!, status!),
                _ => ("Епархиальный портал", $"Здравствуйте, {recipientName}!")
            };
        }

        public static string StatusToRussian(string status) => status switch
        {
            "pending" => "Ожидает подтверждения",
            "approved" => "Одобрена",
            "rejected" => "Отклонена",
            "fulfilled" => "Выдан",
            "attended" => "Посетила",
            "cancelled" => "Отменена",
            _ => status
        };

        private static (string Subject, string Body) RegistrationCreatedEmail(string recipientName, string eventTitle, string startText, string? status)
        {
            var subject = $"Регистрация на событие «{eventTitle}»";
            var russianStatus = status is not null ? StatusToRussian(status) : null;
            var statusText = russianStatus switch
            {
                "Ожидает подтверждения" => "Ожидайте подтверждения.",
                "Одобрена" => $"Статус вашей заявки: «{russianStatus}».",
                _ => russianStatus is not null ? $"Статус вашей заявки: «{russianStatus}»." : string.Empty
            };
            var body = $$"""
                Здравствуйте, {{recipientName}}!

                Вы подали заявку на мероприятие «{{eventTitle}}».
                Начало: {{startText}}.
                {{statusText}}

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

                Статус вашей заявки на событие «{{eventTitle}}» изменён на: «{{status}}».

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

                Статус вашей заявки на награду «{{rewardTitle}}» изменён на: «{{status}}».

                С уважением,
                Епархиальный портал
                """;
            return (subject, body);
        }
    }
}
