using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Tests.Support;

/// <summary>
/// A small SolusVM 2 panel written from its API documentation (<c>admin-docs.json</c>, server <c>/api/v1/</c>): servers,
/// plans, OS images and locations kept in memory, with the bearer token check. Every answer uses the member names of the
/// documented resources (<c>ComputeResourceVm</c>, <c>PlanResource</c>, <c>OsImageResource</c>, <c>LocationResource</c>,
/// <c>TaskResource</c>, the <c>data</c>, <c>links</c> and <c>meta</c> envelope). The documentation shows no error body,
/// so the fake answers errors with a small JSON object, which is all the plugin checks. It records every request, and a
/// test can force any answer through <see cref="Override"/> or make changes show late with <see cref="SlowReads"/>.
/// </summary>
internal sealed class FakeSolus : HttpMessageHandler
{
    /// <summary>
    /// The API token the fake accepts; synthetic.
    /// </summary>
    public const string Token = "token-SAMPLE-0123456789abcdefghij";

    /// <summary>
    /// The root password the fake generates on a reset; synthetic.
    /// </summary>
    public const string GeneratedPassword = "Generated-pass-7731";

    /// <summary>
    /// The id of the small plan.
    /// </summary>
    public const int SmallPlanId = 11;

    /// <summary>
    /// The id of the large plan.
    /// </summary>
    public const int LargePlanId = 12;

    /// <summary>
    /// The id of a plan the panel hides from users.
    /// </summary>
    public const int HiddenPlanId = 13;

    /// <summary>
    /// The id of the Ubuntu OS image version.
    /// </summary>
    public const int UbuntuVersionId = 152;

    /// <summary>
    /// The id of the Debian OS image version.
    /// </summary>
    public const int DebianVersionId = 153;

    /// <summary>
    /// The id of the location the settings name.
    /// </summary>
    public const int LocationId = 3;

    /// <summary>
    /// The path prefix of the API.
    /// </summary>
    private const string Prefix = "/api/v1/";

    /// <summary>
    /// How many items one page holds; small, so the paging is exercised.
    /// </summary>
    private const int PerPage = 2;

    /// <summary>
    /// The id the next server gets.
    /// </summary>
    private int _nextId = 401;

    /// <summary>
    /// The reads of a server that still show it processing after a change, counted down per server.
    /// </summary>
    private readonly Dictionary<int, int> _lateReads = new();

    /// <summary>
    /// Gets the servers the panel holds.
    /// </summary>
    public List<FakeServer> Servers { get; } = [];

    /// <summary>
    /// Gets every request the plugin sent, in order.
    /// </summary>
    public List<RecordedRequest> Requests { get; } = [];

    /// <summary>
    /// Gets or sets a hook that answers a request in place of the fake, or <see langword="null"/> to let it through.
    /// </summary>
    public Func<RecordedRequest, HttpResponseMessage?>? Override { get; set; }

    /// <summary>
    /// Gets or sets how many reads after a change still show the server processing; 0 shows every change at once.
    /// </summary>
    public int SlowReads { get; set; }

    /// <summary>
    /// Adds a server, as if it had been created earlier.
    /// </summary>
    /// <param name="name">The host name.</param>
    /// <param name="status">The status word.</param>
    /// <param name="serviceId">The service whose marker the description carries, or <see langword="null"/> for a stranger's server.</param>
    /// <returns>The server.</returns>
    public FakeServer AddServer(string name, string status = "started", int? serviceId = null)
    {
        var server = new FakeServer
        {
            Id = _nextId++,
            Name = name,
            Status = status,
            Description = serviceId is { } id ? "hostpanel-service-" + id : "made by hand",
        };
        Servers.Add(server);
        return server;
    }

    /// <summary>
    /// Finds a server by name.
    /// </summary>
    /// <param name="name">The host name.</param>
    /// <returns>The server, or <see langword="null"/>.</returns>
    public FakeServer? Find(string name)
    {
        return Servers.FirstOrDefault(server => server.Name == name);
    }

    /// <summary>
    /// Lets every change that is still shown late show at once, as if the panel's tasks had ended.
    /// </summary>
    public void SettleAll()
    {
        _lateReads.Clear();
    }

    /// <summary>
    /// Counts the requests sent with a method to a path below the prefix.
    /// </summary>
    /// <param name="method">The method.</param>
    /// <param name="path">The path below <c>/api/v1/</c>.</param>
    /// <returns>The count.</returns>
    public int Count(HttpMethod method, string path)
    {
        return Requests.Count(request => request.Method == method && request.Path == Prefix + path);
    }

    /// <summary>
    /// Builds an error answer as the fake writes it: the status with a JSON object body.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <returns>The answer.</returns>
    public static HttpResponseMessage Error(HttpStatusCode status)
    {
        return Json(status, new JsonObject { ["message"] = "refused", ["errors"] = new JsonObject() });
    }

    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        var uri = request.RequestUri ?? throw new InvalidOperationException("A request without an address.");
        var query = uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(
                pair => Uri.UnescapeDataString(pair[0]),
                pair => pair.Length > 1 ? Uri.UnescapeDataString(pair[1]) : string.Empty);
        var recorded = new RecordedRequest(
            request.Method,
            uri.Scheme,
            uri.Host,
            uri.Port,
            uri.AbsolutePath,
            uri.Query,
            query,
            body,
            request.Headers.Authorization?.ToString() ?? string.Empty);
        Requests.Add(recorded);

        if (Override?.Invoke(recorded) is { } forced)
        {
            return Belonging(request, forced);
        }

        if (recorded.Authorization != "Bearer " + Token)
        {
            return Belonging(request, Error(HttpStatusCode.Unauthorized));
        }

        return Belonging(request, Route(recorded));
    }

    /// <summary>
    /// Tells an answer which request it belongs to, as a real transport does, so the client can check where it came from.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="answer">The answer.</param>
    /// <returns>The same answer.</returns>
    private static HttpResponseMessage Belonging(HttpRequestMessage request, HttpResponseMessage answer)
    {
        answer.RequestMessage ??= request;
        return answer;
    }

    /// <summary>
    /// Writes a JSON answer.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="node">The body.</param>
    /// <returns>The answer.</returns>
    private static HttpResponseMessage Json(HttpStatusCode status, JsonNode node)
    {
        return new HttpResponseMessage(status)
        {
            Content = new StringContent(node.ToJsonString(), Encoding.UTF8, "application/json"),
        };
    }

    /// <summary>
    /// Writes one page of a collection in the documented envelope.
    /// </summary>
    /// <param name="items">Every item of the collection.</param>
    /// <param name="query">The query of the request, which may name a page.</param>
    /// <returns>The answer.</returns>
    private static HttpResponseMessage Page(IReadOnlyList<JsonNode> items, IReadOnlyDictionary<string, string> query)
    {
        var page = query.TryGetValue("page", out var text) ? int.Parse(text, System.Globalization.CultureInfo.InvariantCulture) : 1;
        var last = Math.Max(1, (items.Count + PerPage - 1) / PerPage);
        var data = new JsonArray(items.Skip((page - 1) * PerPage).Take(PerPage).Select(item => item.DeepClone()).ToArray());
        return Json(HttpStatusCode.OK, new JsonObject
        {
            ["data"] = data,
            ["links"] = new JsonObject
            {
                ["first"] = "https://panel.example.test/api/v1/x?page=1",
                ["last"] = $"https://panel.example.test/api/v1/x?page={last}",
                ["prev"] = page > 1 ? $"https://panel.example.test/api/v1/x?page={page - 1}" : null,
                ["next"] = page < last ? $"https://panel.example.test/api/v1/x?page={page + 1}" : null,
            },
            ["meta"] = new JsonObject
            {
                ["current_page"] = page,
                ["last_page"] = last,
                ["per_page"] = PerPage,
                ["total"] = last,
            },
        });
    }

    /// <summary>
    /// Writes a task resource, which the actions answer.
    /// </summary>
    /// <param name="server">The server the task is for.</param>
    /// <param name="action">The action name.</param>
    /// <returns>The answer.</returns>
    private static HttpResponseMessage TaskAnswer(FakeServer server, string action)
    {
        return Json(HttpStatusCode.OK, new JsonObject
        {
            ["data"] = new JsonObject
            {
                ["id"] = 9000 + server.Id,
                ["action"] = action,
                ["status"] = "pending",
                ["progress"] = 0,
                ["compute_resource_vm_id"] = server.Id,
            },
        });
    }

    /// <summary>
    /// Writes the plans <c>GET /plans</c> lists: two visible ones and a hidden one.
    /// </summary>
    /// <returns>The plan resources.</returns>
    private static List<JsonNode> PlanList()
    {
        return
        [
            Plan(SmallPlanId, "Small", 1, 1073741824L, 20, true),
            Plan(LargePlanId, "Large", 4, 8589934592L, 160, true),
            Plan(HiddenPlanId, "Hidden", 2, 2147483648L, 40, false),
        ];
    }

    /// <summary>
    /// Writes one plan resource.
    /// </summary>
    /// <param name="id">The id.</param>
    /// <param name="name">The name.</param>
    /// <param name="vcpu">The cores.</param>
    /// <param name="ram">The memory in bytes.</param>
    /// <param name="disk">The disk in GiB.</param>
    /// <param name="visible">Whether it is visible.</param>
    /// <returns>The resource.</returns>
    private static JsonNode Plan(int id, string name, int vcpu, long ram, int disk, bool visible)
    {
        return new JsonObject
        {
            ["id"] = id,
            ["name"] = name,
            ["params"] = new JsonObject { ["disk"] = disk, ["ram"] = ram, ["vcpu"] = vcpu },
            ["virtualization_type"] = "kvm",
            ["is_visible"] = visible,
            ["available_locations"] = new JsonArray(new JsonObject { ["id"] = LocationId, ["name"] = "Sample City" }),
        };
    }

    /// <summary>
    /// Writes the OS images <c>GET /os_images</c> lists, each with its versions.
    /// </summary>
    /// <returns>The image resources.</returns>
    private static List<JsonNode> ImageList()
    {
        return
        [
            new JsonObject
            {
                ["id"] = 7,
                ["name"] = "Ubuntu",
                ["is_visible"] = true,
                ["versions"] = new JsonArray(
                    new JsonObject { ["id"] = UbuntuVersionId, ["version"] = "24.04", ["is_visible"] = true, ["virtualization_type"] = "kvm" },
                    new JsonObject { ["id"] = 999, ["version"] = "16.04", ["is_visible"] = false, ["virtualization_type"] = "kvm" }),
            },
            new JsonObject
            {
                ["id"] = 8,
                ["name"] = "Debian",
                ["is_visible"] = true,
                ["versions"] = new JsonArray(
                    new JsonObject { ["id"] = DebianVersionId, ["version"] = "12", ["is_visible"] = true, ["virtualization_type"] = "kvm" }),
            },
        ];
    }

    /// <summary>
    /// Writes the locations <c>GET /locations</c> lists.
    /// </summary>
    /// <returns>The location resources.</returns>
    private static List<JsonNode> LocationList()
    {
        return
        [
            new JsonObject
            {
                ["id"] = LocationId,
                ["name"] = "Sample City",
                ["is_visible"] = true,
                ["is_default"] = true,
                ["available_plans"] = new JsonArray(
                    new JsonObject { ["id"] = SmallPlanId, ["name"] = "Small" },
                    new JsonObject { ["id"] = LargePlanId, ["name"] = "Large" }),
            },
            new JsonObject
            {
                ["id"] = 4,
                ["name"] = "Second City",
                ["is_visible"] = true,
                ["is_default"] = false,
                ["available_plans"] = new JsonArray(new JsonObject { ["id"] = SmallPlanId, ["name"] = "Small" }),
            },
        ];
    }

    /// <summary>
    /// Routes a request to the collection or the server it names.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage Route(RecordedRequest request)
    {
        if (!request.Path.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("<html>not here</html>") };
        }

        var parts = request.Path[Prefix.Length..].Split('/');
        return (request.Method.Method, parts) switch
        {
            ("GET", ["plans"]) => Page(PlanList(), request.Query),
            ("GET", ["os_images"]) => Page(ImageList(), request.Query),
            ("GET", ["locations"]) => Page(LocationList(), request.Query),
            ("GET", ["servers"]) => Page(Listed(request.Query).Select(Resource).ToList(), request.Query),
            ("POST", ["servers"]) => Create(request.Body),
            (_, ["servers", var id, ..]) => OnServer(request, id, parts.Length > 2 ? parts[2] : null),
            _ => Error(HttpStatusCode.NotFound),
        };
    }

    /// <summary>
    /// Lists the servers a search finds: the fake matches the search text anywhere in the name, as a loose search
    /// would, so the plugin's own exact match is exercised.
    /// </summary>
    /// <param name="query">The query of the request.</param>
    /// <returns>The servers.</returns>
    private IEnumerable<FakeServer> Listed(IReadOnlyDictionary<string, string> query)
    {
        return query.TryGetValue("filter[search]", out var search)
            ? Servers.Where(server => server.Name.Contains(search, StringComparison.Ordinal))
            : Servers;
    }

    /// <summary>
    /// Answers a create.
    /// </summary>
    /// <param name="body">The JSON body.</param>
    /// <returns>The created server in <c>data</c>, with HTTP 201.</returns>
    private HttpResponseMessage Create(string body)
    {
        var json = JsonNode.Parse(body)?.AsObject() ?? throw new InvalidOperationException("A create without a body.");
        var plan = json["plan"]?.GetValue<int>() ?? 0;
        var os = json["os"]?.GetValue<int>() ?? 0;
        if (plan is not (SmallPlanId or LargePlanId) || os is not (UbuntuVersionId or DebianVersionId))
        {
            return Error(HttpStatusCode.UnprocessableEntity);
        }

        var server = new FakeServer
        {
            Id = _nextId++,
            Name = json["name"]?.GetValue<string>() ?? string.Empty,
            Description = json["description"]?.GetValue<string>() ?? string.Empty,
            Password = json["password"]?.GetValue<string>() ?? string.Empty,
            PlanId = plan,
            OsVersionId = os,
            UserData = json["user_data"]?.GetValue<string>(),
            Status = "started",
        };
        Servers.Add(server);
        return Json(HttpStatusCode.Created, new JsonObject { ["data"] = Resource(server) });
    }

    /// <summary>
    /// Answers a request on one server.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="idText">The id in the path.</param>
    /// <param name="action">The action in the path, or <see langword="null"/>.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage OnServer(RecordedRequest request, string idText, string? action)
    {
        var server = Servers.FirstOrDefault(candidate => candidate.Id.ToString(System.Globalization.CultureInfo.InvariantCulture) == idText);
        if (server is null)
        {
            return Error(HttpStatusCode.NotFound);
        }

        var body = string.IsNullOrEmpty(request.Body) ? new JsonObject() : JsonNode.Parse(request.Body)?.AsObject() ?? new JsonObject();
        switch (request.Method.Method, action)
        {
            case ("GET", null):
                return Read(server);
            case ("DELETE", null):
                Servers.Remove(server);
                return TaskAnswer(server, "vm-delete");
            case ("POST", "start"):
                Change(server, "started");
                return TaskAnswer(server, "vm-start");
            case ("POST", "stop"):
                Change(server, "stopped");
                return TaskAnswer(server, body["force"]?.GetValue<bool>() == true ? "vm-power-off" : "vm-stop");
            case ("POST", "restart"):
                return TaskAnswer(server, "vm-restart");
            case ("POST", "resize"):
                server.PlanId = body["plan_id"]?.GetValue<int>() ?? server.PlanId;
                Change(server, server.Status);
                return TaskAnswer(server, "vm-resize");
            case ("POST", "reinstall"):
                server.OsVersionId = body["os"]?.GetValue<int>() ?? server.OsVersionId;
                server.UserData = body["user_data"]?.GetValue<string>();
                Change(server, "started");
                return Json(HttpStatusCode.OK, new JsonObject { ["data"] = Resource(server) });
            case ("POST", "reset_password"):
                server.Password = GeneratedPassword;
                return Json(HttpStatusCode.OK, new JsonObject { ["data"] = new JsonObject { ["password"] = GeneratedPassword } });
            default:
                return Error(HttpStatusCode.NotFound);
        }
    }

    /// <summary>
    /// Applies a change, shown late when <see cref="SlowReads"/> asks for it.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="status">The status after the change.</param>
    private void Change(FakeServer server, string status)
    {
        server.Status = status;
        if (SlowReads > 0)
        {
            _lateReads[server.Id] = SlowReads;
        }
    }

    /// <summary>
    /// Answers a read of a server, showing it processing while late reads are left.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <returns>The server in <c>data</c>.</returns>
    private HttpResponseMessage Read(FakeServer server)
    {
        var resource = Resource(server);
        if (_lateReads.TryGetValue(server.Id, out var left) && left > 0)
        {
            _lateReads[server.Id] = left - 1;
            resource["status"] = "processing";
            resource["is_processing"] = true;
        }

        return Json(HttpStatusCode.OK, new JsonObject { ["data"] = resource });
    }

    /// <summary>
    /// Writes a server resource with the documented member names.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <returns>The resource.</returns>
    private static JsonObject Resource(FakeServer server)
    {
        return new JsonObject
        {
            ["id"] = server.Id,
            ["name"] = server.Name,
            ["description"] = server.Description,
            ["uuid"] = "00000000-0000-4000-8000-" + server.Id.ToString("D12", System.Globalization.CultureInfo.InvariantCulture),
            ["os_type"] = "Linux",
            ["specifications"] = new JsonObject
            {
                ["disk"] = server.PlanId == LargePlanId ? 160 : 20,
                ["ram"] = server.PlanId == LargePlanId ? 8589934592L : 1073741824L,
                ["vcpu"] = server.PlanId == LargePlanId ? 4 : 1,
            },
            ["status"] = server.Status,
            ["real_status"] = server.Status,
            ["virtualization_type"] = "kvm",
            ["ip_addresses"] = new JsonObject
            {
                ["ipv4"] = new JsonArray(new JsonObject { ["id"] = 1, ["ip"] = server.Ipv4, ["is_primary"] = true }),
                ["ipv6"] = new JsonArray(new JsonObject { ["id"] = 2, ["primary_ip"] = server.Ipv6, ["range"] = "2001:db8::/64", ["is_primary"] = true }),
            },
            ["location"] = new JsonObject { ["id"] = LocationId, ["name"] = "Sample City" },
            ["plan"] = new JsonObject { ["id"] = server.PlanId, ["name"] = server.PlanId == LargePlanId ? "Large" : "Small" },
            ["is_suspended"] = false,
            ["is_processing"] = server.IsProcessing,
            ["progress"] = 0,
            ["usage"] = new JsonObject
            {
                ["cpu"] = 12,
                ["network"] = new JsonObject { ["incoming"] = 1000, ["outgoing"] = 2000 },
                ["disk"] = new JsonObject { ["actual_size"] = 5368709120L },
            },
        };
    }
}
