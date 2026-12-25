using System.Text.Json;
using System.Text.Json.Serialization;

namespace SceneLog.Core;

/// <summary>수집 프로그램과 화면이 같은 형식으로 읽고 쓰도록 직렬화 설정을 한곳에 둔다.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(VideoCatalog))]
public sealed partial class CatalogJsonContext : JsonSerializerContext;
