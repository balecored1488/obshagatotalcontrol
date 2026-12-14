namespace TotalControl.DTOs.Common
{
    /// <summary>
    /// Универсальная обёртка ответа API.
    /// </summary>
    /// <typeparam name="T">Тип полезной нагрузки.</typeparam>
    public class ApiResponseDto<T>
    {
        /// <summary>Признак успешного выполнения операции.</summary>
        /// <example>true</example>
        public bool Success { get; set; }

        /// <summary>Сообщение для клиента.</summary>
        /// <example>Операция выполнена успешно.</example>
        public string? Message { get; set; }

        /// <summary>Данные ответа.</summary>
        public T? Data { get; set; }

        public static ApiResponseDto<T> Ok(T data, string? message = null) =>
            new() { Success = true, Message = message, Data = data };

        public static ApiResponseDto<T> Fail(string message) =>
            new() { Success = false, Message = message };
    }

    /// <summary>
    /// Ответ с постраничной выборкой.
    /// </summary>
    /// <typeparam name="T">Тип элемента страницы.</typeparam>
    public class PagedResponseDto<T>
    {
        /// <summary>Элементы текущей страницы.</summary>
        public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();

        /// <summary>Общее количество записей, удовлетворяющих фильтру.</summary>
        /// <example>128</example>
        public int TotalCount { get; set; }

        /// <summary>Номер страницы (нумерация с 1).</summary>
        /// <example>1</example>
        public int Page { get; set; }

        /// <summary>Размер страницы.</summary>
        /// <example>20</example>
        public int PageSize { get; set; }

        /// <summary>Общее количество страниц.</summary>
        /// <example>7</example>
        public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

        public bool HasPreviousPage => Page > 1;

        public bool HasNextPage => Page < TotalPages;

        public static PagedResponseDto<T> Create(IReadOnlyList<T> items, int totalCount, int page, int pageSize) =>
            new() { Items = items, TotalCount = totalCount, Page = page, PageSize = pageSize };
    }

    /// <summary>
    /// Ответ при ошибке. Не содержит трассировки стека и внутренних деталей.
    /// </summary>
    public class ErrorResponseDto
    {
        /// <summary>Всегда <c>false</c>.</summary>
        /// <example>false</example>
        public bool Success { get; set; } = false;

        /// <summary>HTTP-код ответа.</summary>
        /// <example>404</example>
        public int StatusCode { get; set; }

        /// <summary>Короткое машинно-читаемое описание ошибки.</summary>
        /// <example>not_found</example>
        public string Error { get; set; } = null!;

        /// <summary>Понятное человеку описание ошибки.</summary>
        /// <example>Студент с идентификатором 42 не найден.</example>
        public string Message { get; set; } = null!;

        /// <summary>Идентификатор запроса для сопоставления с журналом сервера.</summary>
        public string? TraceId { get; set; }

        /// <summary>Ошибки валидации по полям (только для 400).</summary>
        public IDictionary<string, string[]>? Errors { get; set; }
    }

    /// <summary>
    /// Параметры пагинации и сортировки, принимаемые из query string.
    /// </summary>
    public class PagedQueryDto
    {
        public const int MaxPageSize = 200;

        private int _page = 1;
        private int _pageSize = 20;

        /// <summary>Номер страницы, начиная с 1.</summary>
        /// <example>1</example>
        public int Page
        {
            get => _page;
            set => _page = value < 1 ? 1 : value;
        }

        /// <summary>Размер страницы (1..200).</summary>
        /// <example>20</example>
        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = value switch
            {
                < 1 => 20,
                > MaxPageSize => MaxPageSize,
                _ => value
            };
        }
    }
}
